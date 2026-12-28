#pragma once
#include <algorithm>
#include <atomic>
#include <chrono>
#include <cmath>
#include <cstdint>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <deque>
#include <optional>
#include <string>

namespace T7Progress {
using Clock = std::chrono::steady_clock;
using Count = std::uint64_t;
inline bool Portuguese() {
    static const bool pt = [] {
        const auto* lang = std::getenv("TURISMO7_LANGUAGE");
        return lang && std::strncmp(lang, "pt", 2) == 0;
    }();
    return pt;
}
inline const char* Text(const char* pt, const char* en) { return Portuguese() ? pt : en; }
inline const char* Calculating() {
    return Text("Calculando tempo restante...", "Estimating time remaining...");
}
inline std::string Percent(double fraction) {
    if (fraction <= 0) return "0%";
    if (fraction >= 1) return "100%";
    if (fraction < 0.001) return Text("<0,1%", "<0.1%");
    if (fraction < 0.01)
        return std::string(Text("0,", "0.")) + std::to_string(int(fraction * 1000)) + "%";
    return std::to_string(int(fraction * 100)) + "%";
}
struct Pace {
    struct Sample { Clock::time_point at; Count done; };
    std::deque<Sample> history;
    Count total{};
    std::optional<double> estimate;
    std::optional<double> Update(Count done, Count target, bool running,
                                 Clock::time_point now = Clock::now()) {
        using namespace std::chrono;
        if (!running || done >= target || target != total ||
            (!history.empty() && (done < history.back().done || now - history.back().at > seconds(5)))) {
            history.clear();
            estimate.reset();
            total = target;
        }
        if (!running || done >= target) return {};
        if (!history.empty() && now - history.back().at < seconds(1)) return estimate;
        history.push_back({now, done});
        while (now - history.front().at > seconds(45)) history.pop_front();
        const auto& a = history.front();
        const auto& b = history[history.size()/2];
        const double elapsed = duration<double>(now-a.at).count();
        estimate.reset();
        if (elapsed < 30 || done-a.done < 30 || b.done == a.done || done == b.done) return {};
        const double ratio = double(b.done-a.done) / double(done-b.done);
        if (ratio < 0.5 || ratio > 2.0) return {};
        estimate = elapsed * double(target-done) / double(done-a.done);
        return estimate;
    }
};
struct Watch {
    Clock::time_point changed{};
    Count completed{}, total{}, auxiliary{};
    bool started{}, reported{};
    bool Check(Count done, Count target, Count aux, Clock::time_point now = Clock::now()) {
        if (!started || done != completed || total != target || auxiliary != aux) {
            started = true; reported = false; changed = now;
            completed = done; total = target; auxiliary = aux;
        }
        if (!reported && now - changed >= std::chrono::seconds(60)) {
            reported = true;
            return true;
        }
        return false;
    }
};
inline std::atomic<Count> taken{};
inline std::atomic<unsigned> phase{}; // 1 reading, 2 translating, 3 storing, 4 compute, 5 finalizing
}
