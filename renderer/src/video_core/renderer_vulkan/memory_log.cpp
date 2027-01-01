// SPDX-License-Identifier: GPL-2.0-or-later

#include "video_core/renderer_vulkan/memory_log.h"

#include <chrono>
#include <cstdlib>
#include <thread>

#include "common/logging/log.h"
#include "common/thread.h"
#include "video_core/renderer_vulkan/build_queue.h"
#include "video_core/renderer_vulkan/memory_history.h"

#ifdef _WIN32
#include <windows.h>
#include <psapi.h>
#endif

namespace Vulkan {
u32 PipelineBuildsRunning(); // vk_graphics_pipeline.cpp
}

namespace Vulkan::MemoryLog {
namespace {

History g_history;
std::atomic<bool> g_started{false};
std::atomic<bool> g_reported{false};
std::atomic<u32> g_video_used_mb{0}, g_video_budget_mb{0};
std::atomic<u64> g_video_at_ms{0};
SkippedJobs g_skipped;

u64 NowMs() {
    return u64(std::chrono::duration_cast<std::chrono::milliseconds>(std::chrono::steady_clock::now().time_since_epoch()).count());
}

Sample Take() {
    Sample sample{.at_ms = NowMs()};
#ifdef _WIN32
    MEMORYSTATUSEX memory{};
    memory.dwLength = sizeof(memory);
    if (GlobalMemoryStatusEx(&memory)) {
        sample.ram_free_mb = u32(memory.ullAvailPhys >> 20);
        sample.commit_left_mb = u32(memory.ullAvailPageFile >> 20); // commit left, despite the name
    }
    PROCESS_MEMORY_COUNTERS_EX counters{};
    if (K32GetProcessMemoryInfo(GetCurrentProcess(), reinterpret_cast<PROCESS_MEMORY_COUNTERS*>(&counters), sizeof(counters))) {
        sample.game_mb = u32(counters.PrivateUsage >> 20);
    }
#endif
    sample.video_budget_mb = g_video_budget_mb.load(std::memory_order_relaxed);
    sample.video_used_mb = g_video_used_mb.load(std::memory_order_relaxed);
    const u64 video_at = g_video_at_ms.load(std::memory_order_relaxed);
    sample.video_age_ms = sample.at_ms > video_at ? u32(sample.at_ms - video_at) : 0;
    sample.building = PipelineBuildsRunning();
    sample.waiting = g_waiting_builds.load(std::memory_order_relaxed);
    sample.skipped = g_skipped.Total();
    return sample;
}

bool Detailed() {
    return Common::Log::ShouldLog(Common::Log::Class::Render_Vulkan, Common::Log::Level::Info);
}

/// DIAG-SGT-601: the line on compute jobs left out.
void WriteSkipped(const Sample& now) {
    const auto oldest = g_history.Oldest();
    char last[256], text[448];
    g_skipped.Describe(now.at_ms, last, sizeof(last));
    DescribeSkipped(now.skipped, now.skipped - (oldest ? std::min(oldest->skipped, now.skipped) : 0), last, text, sizeof(text));
    std::fprintf(stderr, "[memory] DIAG-SGT-601: %s\n", text);
}

void Watch() {
    Common::SetCurrentThreadName("shadGT:MemoryLog");
    // One step below normal, not the lowest: with every core compiling, that one may not run for seconds.
    Common::SetCurrentThreadPriority(Common::ThreadPriority::Low);
    u64 low_logged = 0;
    for (;;) {
        const Sample sample = Take();
        g_history.Note(sample);
        if (Low(sample) && (low_logged == 0 || sample.at_ms - low_logged >= 10'000)) {
            low_logged = sample.at_ms;
            char text[320];
            Describe(sample, text, sizeof(text));
            LOG_INFO(Render_Vulkan, "DIAG-SGT-596: memory is low: {}", text);
        }
        std::this_thread::sleep_for(std::chrono::milliseconds{History::PeriodMs});
    }
}

} // namespace

void Start() {
    static const bool wanted = [] {
        const char* const env = std::getenv("SHADGT_MEMORY_LOG");
        return !(env && env[0] == '0');
    }();
    if (!wanted || g_started.exchange(true)) return;
    std::thread{Watch}.detach();
}

void NoteVideo(u64 used_bytes, u64 budget_bytes) {
    g_video_used_mb.store(u32(used_bytes >> 20), std::memory_order_relaxed);
    g_video_budget_mb.store(u32(budget_bytes >> 20), std::memory_order_relaxed);
    g_video_at_ms.store(NowMs(), std::memory_order_relaxed);
}

void NoteSkippedJob(u64 program) {
    g_skipped.Note(program, NowMs());
}

void ReportEnd() {
    if (g_started.load() && !g_reported.load() && Detailed()) WriteSkipped(Take());
}

void Report(const char* what) {
    if (!g_started.load() || g_reported.exchange(true)) return;
    const Sample now = Take();
    const Sample worst = g_history.Worst();
    char text[320];
    Describe(now, text, sizeof(text));
    std::fprintf(stderr, "[memory] DIAG-SGT-596: %s: %s; in the last minute at least %u MB RAM free, at most %u builds waiting\n",
                 what, text, worst.at_ms != 0 ? std::min(worst.ram_free_mb, now.ram_free_mb) : now.ram_free_mb,
                 std::max(worst.waiting, now.waiting));
    WriteSkipped(now);
    if (Detailed()) {
        u64 last = 0;
        for (const u64 age : {0, 1, 2, 3, 5, 10, 20, 30, 45, 60}) {
            const auto sample = g_history.Before(now.at_ms, age * 1000);
            if (!sample || sample->at_ms == last) continue;
            last = sample->at_ms;
            Describe(*sample, text, sizeof(text));
            std::fprintf(stderr, "[memory]   %5.1f s before: %s\n", (now.at_ms - sample->at_ms) / 1000.0, text);
        }
    }
    std::fflush(stderr);
}

} // namespace Vulkan::MemoryLog

#ifdef _WIN32
/// For the crash report (CrashReport.cpp in libc.prx), which is another library.
extern "C" __declspec(dllexport) void RytyGpuReportMemory(const char* what) {
    Vulkan::MemoryLog::Report(what);
}
#endif
