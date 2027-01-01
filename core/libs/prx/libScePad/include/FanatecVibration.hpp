// FEAT-RT-187: the vibration GT7 makes of the car's sounds, as its Fanatec SDK sends it to a base that takes it ("FullForce": a
// GT DD Pro, Present = 0eb7:0e07). Read from GT7 1.71 and 1.73:
//   report 0x34 | 09 04 | level (0x64 plays, 0 clears) | 0x18 = 24 bytes of samples | counter | 4 x 0 | 12 samples, 16 bits, centre 0x8000
// at 4000 samples a second. Each report repeats the last 8 samples of the one before and brings 4 new ones: up to 2 lost reports do no
// harm. While the game has nothing new it sends the last report again, with the same counter: those are passed over.
//
// The base sets the pace: USB takes one report a millisecond, scePadOutputReport says "busy" until then, and the game tries again and makes
// new samples only as they go out. Taken at once, it made three times as many as are played.
#pragma once

#include <algorithm>
#include <array>
#include <cstddef>
#include <cstdint>

class FanatecVibrationPace {
public:
    // Is there room for a report at this time (seconds)? One a millisecond; after a hold-up it catches up at most 5.
    bool Turn(double now) {
        if (now < next) return false;
        next = std::max(next, now - 0.005) + 0.001;
        return true;
    }

private:
    double next = 0.0;
};

class FanatecVibration {
public:
    static constexpr int Frequency = 4000, New = 4, Window = 12, Chunk = 40; // a chunk is a hundredth of a second
    static constexpr std::size_t Header = 10, Length = Header + Window * 2;

    enum class Result { Other, More, Full, Clear };

    static bool Is(const std::uint8_t* r, std::size_t length) {
        return r != nullptr && length >= Length && r[0] == 0x34 && r[1] == 0x09 && r[2] == 0x04 && r[4] == 0x18;
    }

    // Other: not such a report. More: taken. Full: the first Chunk of Samples() are to be played. Clear: the game empties the base.
    Result Report(const std::uint8_t* r, std::size_t length) {
        if (!Is(r, length)) return Result::Other;
        if (r[3] == 0) {
            count = 0;
            last = -1;
            return Result::Clear;
        }
        const int steps = last < 0 ? Window / New : static_cast<std::uint8_t>(r[5] - last);
        if (steps == 0) return Result::More;
        last = r[5];
        // What was over from the last full chunk begins the next one.
        if (count >= Chunk) {
            for (int i = Chunk; i < count; ++i) samples[i - Chunk] = samples[i];
            count -= Chunk;
        }
        for (int i = Window - std::min(steps * New, Window); i < Window; ++i) {
            const std::uint8_t* s = r + Header + i * 2;
            samples[count++] = static_cast<float>((s[0] | s[1] << 8) - 0x8000) / 32768.0f;
        }
        return count >= Chunk ? Result::Full : Result::More;
    }
    float* Samples() { return samples.data(); }

private:
    std::array<float, Chunk + Window> samples{};
    int count = 0, last = -1;
};
