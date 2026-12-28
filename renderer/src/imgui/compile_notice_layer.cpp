// SPDX-FileCopyrightText: Copyright 2026 shadPS4 Emulator Project
// SPDX-License-Identifier: GPL-2.0-or-later

#include <algorithm>
#include <atomic>
#include <chrono>
#include <cmath>
#include <cstdio>
#include <cstdlib>

#include <imgui.h>
#include "imgui/imgui_texture.h"
#include "ryty_gpu/turismo7_shader_progress.h"

#include "common/perf_monitor.h"
#include "common/types.h"
#include "imgui/compile_notice_layer.h"
#include "imgui/imgui_layer.h"
#include "video_core/renderer_vulkan/build_queue.h"
#include "video_core/renderer_vulkan/compile_pack.h"

namespace ImGui::CompileNotice {

// Same transparent artwork as the launcher. Decode once on the existing ImGui
// worker, and never hold a logo reference past renderer shutdown.
static RefCountedTexture wordmark;
static bool requested = false;
void DrawWordmark(ImDrawList* draw, float x, float y, float height, int opacity) {
    if (!requested) {
        requested = true;
#if defined(__clang__) && __clang_major__ >= 19
        static constexpr unsigned char png[] = {
#embed "../../../assets/turismo7/wordmark.png"
        };
        wordmark = RefCountedTexture::DecodePngTexture(std::vector<u8>(png, png + sizeof(png)));
#else
        wordmark = RefCountedTexture::DecodePngFile("launcher/turismo7-shaders.png");
#endif
    }
    const auto art = wordmark.GetTexture();
    if (art.im_id && art.height) {
        draw->AddImage(art.im_id, {x, y}, {x + height * art.width / art.height, y + height},
                       {0, 0}, {1, 1}, IM_COL32(255, 255, 255, opacity));
    } else {
        draw->AddText(ImGui::GetFont(), height * 0.56f, {x, y + 0.2f * height},
                      IM_COL32(245, 245, 250, opacity), "Turismo7");
    }
}

namespace {

using Clock = std::chrono::steady_clock;

// FIX-GT7-100: a first GT7 race load (every shader new) showed one frame for 185 s while the
// draws into one-off targets waited for their pipelines: players took it for a crash. The present
// thread shows the last frame again while a layer asks for it (ShouldKeepDrawing), so the notice
// moves even when the game's own loading screen can't. FIX-SGT-480: this gates only showing the
// last frame again; the notice itself no longer waits for a stall.
constexpr auto ShowAfter = std::chrono::milliseconds{500};

bool Enabled() {
    static const bool on = [] {
        const char* env = std::getenv("SHADGT_COMPILE_NOTICE");
        return !(env && env[0] == '0');
    }();
    return on;
}

class CompileNoticeUI final : public ImGui::Layer {
public:
    void Draw() override;
    bool ShouldKeepDrawing() override {
        // FIX-SGT-480: only in a stall. While the game shows frames of its own, the notice is
        // drawn over those, and the last frame must not be shown again between them.
        const auto now = Clock::now();
        const bool stalled = Stalled(now); // always: it keeps the frame count current
        // One redraw more once the work is over, or the last frame would keep the notice, frozen,
        // for as long as the game shows no new one (a load right after a compile).
        return stalled && (Showing(now) || on_last_frame.load(std::memory_order_relaxed));
    }

private:
    /// FIX-SGT-411: shaders new to this session are translated or their pipelines built, or were
    /// within the last second (so short jobs in a row don't make the notice flicker). Cache hits
    /// (shader store, pipeline or driver cache, stored and precompiled pipelines) show nothing.
    /// FIX-SGT-480: whether or not the game is stalled; it had to be before, so the builds made
    /// in the background while the game ran on were never told. Not before the game's first
    /// frame: the splash screen and its progress bar show then.
    static bool Showing(Clock::time_point now) {
        return Enabled() && Common::GetGameFrameTotals().frames != 0 &&
               Vulkan::NewShaderWorkRecent(now);
    }

    /// True while the game has shown no new frame for ShowAfter (after its first one).
    bool Stalled(Clock::time_point now) {
        if (!Enabled()) {
            return false;
        }
        const u64 frames = Common::GetGameFrameTotals().frames;
        const u64 seen = last_frames.load(std::memory_order_relaxed);
        if (frames != seen) {
            last_frames.store(frames, std::memory_order_relaxed);
            changed_ns.store(now.time_since_epoch().count(), std::memory_order_relaxed);
            return false;
        }
        const s64 since = changed_ns.load(std::memory_order_relaxed);
        return frames != 0 && since != 0 &&
               now.time_since_epoch().count() - since >
                   std::chrono::nanoseconds{ShowAfter}.count();
    }

    std::atomic<u64> last_frames{~u64{0}};
    std::atomic<s64> changed_ns{0};
    std::atomic<bool> on_last_frame{false}; ///< FIX-SGT-480: the frame drawn last has the notice
};

CompileNoticeUI g_layer;

void CompileNoticeUI::Draw() {
    const auto now = Clock::now();
    // PERF-GT7-108: the compile pack's start-up compile shows its progress while it runs.
    const bool pack = Enabled() && Vulkan::CompilePack::g_running.load(std::memory_order_acquire);
    const bool stalled = Stalled(now); // always: it keeps the frame count current
    const bool compiling = Showing(now); // FIX-SGT-411
    on_last_frame.store(compiling, std::memory_order_relaxed);
    if (!compiling && !pack) {
        return;
    }
    const double stalled_s =
        std::chrono::duration<double>(now.time_since_epoch() -
                                      Clock::duration{changed_ns.load(std::memory_order_relaxed)})
            .count();
    // FIX-SGT-411: the new-shader work, not every pipeline build (Vulkan::g_build_jobs).
    const u32 jobs = Vulkan::g_new_shader_work.load(std::memory_order_relaxed);
    // FIX-SGT-480: the seconds count how long the game has stood still, so only in a stall.
    char seconds[24]{};
    if (stalled) {
        std::snprintf(seconds, sizeof(seconds), "  %.0f s", stalled_s);
    }
    char text[96];
    if (!compiling) {
        std::snprintf(text, sizeof(text), T7Progress::Text("Compilando pacote de shaders  %u / %u", "Compiling shader pack  %u / %u"),
                      Vulkan::CompilePack::g_done.load(std::memory_order_relaxed),
                      Vulkan::CompilePack::g_total.load(std::memory_order_relaxed));
    } else if (jobs != 0) {
        std::snprintf(text, sizeof(text), T7Progress::Text("Compilando shaders (%u)%s", "Compiling shaders (%u)%s"), jobs, seconds);
    } else {
        // Between a translation and its pipeline build (NewShaderWorkRecent's last second).
        std::snprintf(text, sizeof(text), T7Progress::Text("Compilando shaders%s", "Compiling shaders%s"), seconds);
    }

    const auto& io = ImGui::GetIO();
    const float scale = std::max(1.0f, io.DisplaySize.y / 1080.0f);
    const float margin = 24.0f * scale;
    ImGui::SetNextWindowPos(ImVec2(io.DisplaySize.x - margin, margin),
                            ImGuiCond_Always, ImVec2(1.0f, 0.0f));
    ImGui::SetNextWindowBgAlpha(0.6f);
    const ImGuiWindowFlags flags = ImGuiWindowFlags_NoDecoration | ImGuiWindowFlags_NoInputs |
                                   ImGuiWindowFlags_NoNav | ImGuiWindowFlags_NoFocusOnAppearing |
                                   ImGuiWindowFlags_NoSavedSettings | ImGuiWindowFlags_NoMove |
                                   ImGuiWindowFlags_AlwaysAutoResize;
    if (ImGui::Begin("##compile_notice", nullptr, flags)) {
        ImGui::SetWindowFontScale(scale);
        const auto mark = ImGui::GetCursorScreenPos();
        const float mark_h = ImGui::GetTextLineHeight() * 1.65f;
        DrawWordmark(ImGui::GetWindowDrawList(), mark.x, mark.y, mark_h, 255);
        ImGui::Dummy({mark_h * 3.0f, mark_h});
        // A spinner: a quarter circle turning once a second.
        const float radius = ImGui::GetTextLineHeight() * 0.45f;
        const ImVec2 pos = ImGui::GetCursorScreenPos();
        const ImVec2 center(pos.x + radius, pos.y + ImGui::GetTextLineHeight() * 0.5f);
        const float turn = static_cast<float>(std::fmod(ImGui::GetTime(), 1.0)) * 6.2831853f;
        auto* draw_list = ImGui::GetWindowDrawList();
        draw_list->PathArcTo(center, radius, turn, turn + 4.7f, 16);
        draw_list->PathStroke(IM_COL32(255, 255, 255, 230), 0, radius * 0.35f);
        ImGui::Dummy(ImVec2(radius * 2.0f, ImGui::GetTextLineHeight()));
        ImGui::SameLine(0.0f, radius);
        ImGui::TextUnformatted(text);
    }
    ImGui::End();
}

} // namespace

void Register() {
    ImGui::Layer::AddLayer(&g_layer);
}

void Unregister() {
    ImGui::Layer::RemoveLayer(&g_layer);
    wordmark = RefCountedTexture{};
    requested = false;
}

} // namespace ImGui::CompileNotice
