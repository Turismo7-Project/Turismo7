// SPDX-License-Identifier: GPL-2.0-or-later

#pragma once

#include <algorithm>
#include <array>
#include <atomic>
#include <cstdio>
#include <optional>

#include "common/types.h"

/// DIAG-SGT-596: what the memory log keeps of the last minute, and how it is written.
namespace Vulkan::MemoryLog {

struct Sample {
    u64 at_ms{}; ///< 0: none
    u32 game_mb{};
    u32 ram_free_mb{};
    u32 commit_left_mb{};
    u32 video_used_mb{};
    u32 video_budget_mb{}; ///< 0: the driver does not say, or not yet
    u32 video_age_ms{};
    u32 building{};
    u32 waiting{};
    u32 skipped{}; ///< compute jobs left out since the start (DIAG-SGT-601)
};

/// One thread notes; any other may look, also while it crashes: no lock and no memory of its own.
class History {
public:
    static constexpr u64 PeriodMs = 250;
    static constexpr u32 Slots = 256; // a minute and a little more

    void Note(const Sample& sample) {
        Slot& slot = slots[next++ % Slots];
        slot.at_ms.store(0, std::memory_order_relaxed);
        std::atomic_thread_fence(std::memory_order_release);
        const auto values = Values(sample);
        for (size_t i = 0; i < values.size(); ++i) slot.values[i].store(values[i], std::memory_order_relaxed);
        slot.at_ms.store(sample.at_ms, std::memory_order_release);
    }

    /// The newest sample that was at least `age_ms` old at `now_ms`.
    std::optional<Sample> Before(u64 now_ms, u64 age_ms) const {
        std::optional<Sample> best;
        for (const Slot& slot : slots) {
            const auto sample = Read(slot);
            if (sample && sample->at_ms + age_ms <= now_ms && (!best || sample->at_ms > best->at_ms)) best = sample;
        }
        return best;
    }

    /// The oldest sample it holds.
    std::optional<Sample> Oldest() const {
        std::optional<Sample> oldest;
        for (const Slot& slot : slots) {
            const auto sample = Read(slot);
            if (sample && (!oldest || sample->at_ms < oldest->at_ms)) oldest = sample;
        }
        return oldest;
    }

    /// The least RAM free and the most builds waiting in all it holds; at_ms 0: nothing noted.
    Sample Worst() const {
        Sample worst{};
        for (const Slot& slot : slots) {
            const auto sample = Read(slot);
            if (!sample) continue;
            worst.ram_free_mb = worst.at_ms == 0 ? sample->ram_free_mb : std::min(worst.ram_free_mb, sample->ram_free_mb);
            worst.waiting = std::max(worst.waiting, sample->waiting);
            worst.at_ms = std::max(worst.at_ms, sample->at_ms);
        }
        return worst;
    }

private:
    struct Slot {
        std::atomic<u64> at_ms{};
        std::array<std::atomic<u32>, 9> values{};
    };
    static std::array<u32, 9> Values(const Sample& s) {
        return {s.game_mb, s.ram_free_mb, s.commit_left_mb, s.video_used_mb, s.video_budget_mb, s.video_age_ms, s.building, s.waiting, s.skipped};
    }
    static std::optional<Sample> Read(const Slot& slot) {
        const u64 at = slot.at_ms.load(std::memory_order_acquire);
        if (at == 0) return std::nullopt;
        std::array<u32, 9> v;
        for (size_t i = 0; i < v.size(); ++i) v[i] = slot.values[i].load(std::memory_order_relaxed);
        std::atomic_thread_fence(std::memory_order_acquire);
        if (slot.at_ms.load(std::memory_order_relaxed) != at) return std::nullopt; // being written
        return Sample{at, v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8]};
    }

    std::array<Slot, Slots> slots{};
    u32 next{}; ///< the noting thread's
};

/// Windows is about to page or to refuse memory.
inline bool Low(const Sample& sample) {
    return sample.at_ms != 0 && (sample.ram_free_mb < 1024 || sample.commit_left_mb < 2048);
}

/// DIAG-SGT-601: the compute jobs left out because their shader was not built yet (PERF-GTS-493), as text, without
/// allocating. `last_minute`: how many of `total`; `last`: the last ones (SkippedJobs::Describe).
inline void DescribeSkipped(u32 total, u32 last_minute, const char* last, char* out, size_t size) {
    if (total == 0) {
        std::snprintf(out, size, "no compute job was skipped");
        return;
    }
    std::snprintf(out, size, "%u compute jobs skipped in this session, %u of them in the last minute; the last ones, and how long before: %s",
                  total, last_minute, last);
}

/// DIAG-SGT-601: the last jobs left out, newest first. Any thread may note or look.
class SkippedJobs {
public:
    static constexpr u32 Kept = 8;

    void Note(u64 program, u64 at_ms) {
        const u32 n = total.fetch_add(1, std::memory_order_relaxed);
        jobs[n % Kept].program.store(program, std::memory_order_relaxed);
        jobs[n % Kept].at_ms.store(at_ms, std::memory_order_relaxed);
    }
    u32 Total() const {
        return total.load(std::memory_order_relaxed);
    }
    /// "0xfdacbd36 0.8 s, 0xa82d2fe 1.4 s": each one's program and how long before `now_ms` it was.
    void Describe(u64 now_ms, char* out, size_t size) const {
        if (size == 0) return;
        out[0] = 0;
        const u32 n = Total();
        size_t used = 0;
        for (u32 i = 0; i < std::min(n, Kept) && used + 1 < size; ++i) {
            const Job& job = jobs[(n - 1 - i) % Kept];
            const u64 at = job.at_ms.load(std::memory_order_relaxed);
            const int wrote = std::snprintf(out + used, size - used, "%s0x%llx %.1f s", i ? ", " : "",
                                            static_cast<unsigned long long>(job.program.load(std::memory_order_relaxed)),
                                            (now_ms > at ? now_ms - at : 0) / 1000.0);
            if (wrote < 0) return;
            used += size_t(wrote);
        }
    }

private:
    struct Job {
        std::atomic<u64> program{}, at_ms{};
    };
    std::array<Job, Kept> jobs{};
    std::atomic<u32> total{};
};

/// One sample as text, without allocating.
inline void Describe(const Sample& s, char* out, size_t size) {
    char video[96];
    if (s.video_budget_mb != 0) {
        std::snprintf(video, sizeof(video), "video %u of %u MB (%.1f s old)", s.video_used_mb, s.video_budget_mb, s.video_age_ms / 1000.0);
    } else {
        std::snprintf(video, sizeof(video), "video not known");
    }
    std::snprintf(out, size, "game and driver %u MB, RAM free %u MB, commit left %u MB, %s, builds %u running, %u waiting, jobs skipped so far %u",
                  s.game_mb, s.ram_free_mb, s.commit_left_mb, video, s.building, s.waiting, s.skipped);
}

} // namespace Vulkan::MemoryLog
