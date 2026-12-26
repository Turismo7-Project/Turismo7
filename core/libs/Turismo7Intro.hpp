#pragma once
// FIX-GT7-342: the input and movie libraries live in separate DLLs.
#ifdef _WIN32
#ifndef NOMINMAX
#define NOMINMAX
#endif
#include <windows.h>
#include <cstdio>
#include <string>

namespace Turismo7Intro {
inline bool Focused() {
    DWORD pid = 0;
    GetWindowThreadProcessId(GetForegroundWindow(), &pid);
    return pid == GetCurrentProcessId();
}
inline const char* EventName() {
    static const auto name = std::string("Local\\Turismo7.Opening.") + std::to_string(GetCurrentProcessId());
    return name.c_str();
}
inline void PadEdge(int slot, unsigned previous, unsigned current) {
    constexpr unsigned skip = 0x4000u | 0x8u; // Cross, Options
    if (slot != 0 || !(current & ~previous & skip) || !Focused()) return;
    if (HANDLE event = OpenEventA(EVENT_MODIFY_STATE, FALSE, EventName())) {
        SetEvent(event);
        CloseHandle(event);
    }
}
class Input {
    HANDLE event = nullptr;
    bool active = false;
    unsigned held = 0;
    static unsigned Keys() {
        return ((GetAsyncKeyState(VK_RETURN) & 0x8000) ? 1u : 0u) |
               ((GetAsyncKeyState(VK_SPACE) & 0x8000) ? 2u : 0u);
    }
public:
    Input() = default;
    Input(const Input&) = delete;
    Input& operator=(const Input&) = delete;
    ~Input() { if (event) CloseHandle(event); }
    void Begin(const std::string& path) {
        if (event) CloseHandle(event);
        active = path == "/movie/oped/opening.mp4";
        event = active ? CreateEventA(nullptr, FALSE, FALSE, EventName()) : nullptr;
        held = active ? Keys() : 0;
    }
    bool Requested() {
        if (!active) return false;
        const unsigned keys = Keys();
        const bool pressed = (keys & ~held) != 0;
        held = keys;
        const bool pad = event && WaitForSingleObject(event, 0) == WAIT_OBJECT_0;
        if (!(pressed || pad) || !Focused()) return false;
        active = false;
        return true;
    }
};
}
#endif
