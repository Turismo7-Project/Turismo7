#pragma once
// FIX-GT7-343: transmit only playback state between the two DLLs.
// FIX-GT7-344: request a seek in the reader thread, never stop the decoder from input.
#ifdef _WIN32
#ifndef NOMINMAX
#define NOMINMAX
#endif
#include <windows.h>
#include <cstdio>
#include <string>

namespace Turismo7Intro {
struct Signal {
    HANDLE event;
    explicit Signal(const char* suffix) {
        auto name = std::string("Local\\Turismo7.Intro.") + std::to_string(GetCurrentProcessId()) + suffix;
        event = CreateEventA(nullptr, TRUE, FALSE, name.c_str());
    }
    ~Signal() { if (event) CloseHandle(event); }
    bool On() const { return event && WaitForSingleObject(event, 0) == WAIT_OBJECT_0; }
};
inline Signal& Studio() { static Signal s(".Studio"); return s; }
inline Signal& Movie() { static Signal s(".Movie"); return s; }
inline Signal& Advance() { static Signal s(".Advance"); return s; }
struct Playback {
    bool Requested() const {
        if (!event || !Advance().On()) return false;
        ResetEvent(Advance().event);
        return true;
    }
    HANDLE event = nullptr;
    void Begin(const std::string& path) {
        End();
        if (path == "/movie/oped/psstudio.mp4") event = Studio().event;
        if (path == "/movie/oped/opening.mp4") event = Movie().event;
        if (event) { ResetEvent(Advance().event); SetEvent(event); }
    }
    void End() {
        if (event) ResetEvent(event);
        event = nullptr;
    }
    ~Playback() { End(); }
};

struct Controls {
    int last = 0;
    unsigned held = 0;
    ULONGLONG carryUntil = 0, ready = 0;
    static constexpr unsigned circle = 0x2000, buttons = circle | 0x4000 | 8;
    unsigned Map(unsigned raw, int phase, unsigned keys, bool focused, ULONGLONG now) {
        const unsigned down = (raw & buttons) | keys;
        const unsigned pressed = down & ~held;
        held = down;
        if (phase != last) {
            last = phase;
            ready = now + 650;
            if (phase == 1) carryUntil = 0;
        }
        if (!phase || !focused) return raw;
        const bool follow = phase == 2 && now >= ready && now < carryUntil;
        if (pressed || follow) {
            carryUntil = phase == 1 ? now + 15000 : 0;

            if (Advance().event) SetEvent(Advance().event);
            std::fprintf(stderr, "[T7] intro %d: advance%s\n", phase, follow ? " (continued)" : "");
        }
        return raw & ~buttons;
    }
};

// Called under the player-one input lock, after wheel input is merged.
inline unsigned Read(unsigned raw) {
    static Controls controls;
    const int phase = Movie().On() ? 2 : Studio().On() ? 1 : 0;
    if (!phase) return controls.Map(raw, 0, 0, false, 0);
    DWORD pid = 0;
    GetWindowThreadProcessId(GetForegroundWindow(), &pid);
    const unsigned keys = ((GetAsyncKeyState(VK_RETURN) & 0x8000) ? 1u : 0u) |
                          ((GetAsyncKeyState(VK_SPACE) & 0x8000) ? 2u : 0u);
    return controls.Map(raw, phase, keys, pid == GetCurrentProcessId(), GetTickCount64());
}
}
#endif
