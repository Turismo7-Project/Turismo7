#include "prx/libScePad/include/FanatecVibration.hpp"
#include <cmath>
#include <cstdio>
#include <initializer_list>
#include <stdexcept>
#include <vector>
static void check(bool condition) {
    if (!condition)
        throw std::runtime_error("Fanatec vibration regression");
}
int main() {
    using Result = FanatecVibration::Result;
    // 100 samples as the game sends them: windows of 12 that move on by 4.
    std::vector<int> wave;
    for (int i = 0; i < 100; ++i) wave.push_back(static_cast<int>(std::lround(std::sin(i * 0.3) * 20000)));
    const auto report = [&](int first, int level = 0x64) {
        std::vector<unsigned char> r{0x34, 0x09, 0x04, static_cast<unsigned char>(level), 0x18, static_cast<unsigned char>(first / 4), 0, 0, 0, 0};
        for (int i = 0; i < 12; ++i) {
            const int value = wave[first + i] + 0x8000;
            r.push_back(value & 0xff);
            r.push_back(value >> 8);
        }
        return r;
    };
    // Plays the reports with these numbers (first sample / 4) and gives back all chunks.
    const auto play = [&](std::initializer_list<int> numbers) {
        FanatecVibration v;
        std::vector<float> out;
        for (const int n : numbers) {
            const auto r = report(n * 4);
            if (v.Report(r.data(), r.size()) == Result::Full) out.insert(out.end(), v.Samples(), v.Samples() + FanatecVibration::Chunk);
        }
        return out;
    };
    const auto good = [&](const std::vector<float>& out, std::size_t length) {
        check(out.size() == length);
        for (std::size_t i = 0; i < out.size(); ++i) check(std::fabs(out[i] - wave[i] / 32768.0f) < 1e-6f); // each once, in order
    };
    good(play({0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19}), 80);
    good(play({0, 0, 0, 1, 1, 2, 3, 3, 3, 4, 5, 6, 6, 7}), 40);  // sent again
    good(play({0, 1, 3, 4, 7, 9, 10, 13, 15, 18, 19}), 80);      // one or two lost
    FanatecVibration v;
    auto r = report(0);
    check(v.Report(r.data(), r.size()) == Result::More);
    r = report(0, 0);
    check(v.Report(r.data(), r.size()) == Result::Clear);
    r = report(0);
    for (int i = 0; i < 40; ++i) check(v.Report(r.data(), r.size()) == Result::More); // the same one never fills a chunk
    // The counter goes round after 255.
    FanatecVibration w;
    int full = 0;
    for (int i = 0; i < 600; ++i) {
        r = report(0);
        r[5] = static_cast<unsigned char>(i);
        full += w.Report(r.data(), r.size()) == Result::Full;
    }
    check(full == (12 + 599 * 4) / 40);
    check(v.Report(report(0).data(), 33) == Result::Other);                                                    // cut short
    const unsigned char force[34] = {0x30, 0x01, 0x08, 0x00, 0x80, 0, 0, 1};
    check(v.Report(force, sizeof(force)) == Result::Other);
    check(v.Report(nullptr, 34) == Result::Other);
    // One a millisecond, also when the game comes only every now and then, and no flood after a hold-up.
    for (const double step : {0.00005, 0.0005, 0.0015, 0.003}) {
        FanatecVibrationPace pace;
        int sent = 0;
        for (double now = 100.0; now < 102.0; now += step)
            while (pace.Turn(now)) ++sent;
        check(sent >= 1990 && sent <= 2010);
        int after = 0;
        while (pace.Turn(110.0)) ++after;
        check(after >= 5 && after <= 7);
    }
    std::puts("Fanatec vibration OK");
}
