// SPDX-License-Identifier: GPL-2.0-or-later
// FEAT-RT-358. Shared between monitor and OpenXR builds.
/// Whether the game has the code this file knows at `address` of 1.71: `bytes` there, or in 1.73 what the table has.
bool Matches(const u8* game, u64 address, std::span<const u8> bytes, const char* name) {
    const std::span<const u8> expected = Places::Bytes(address, bytes);
    if (!expected.empty() && std::memcmp(game + At(address), expected.data(), expected.size()) == 0) {
        return true;
    }
    if (Places::Running() == Places::Update::V173) {
        Log("%s (%#llx in 1.71) is not known in 1.73: what needs it is off", name, static_cast<unsigned long long>(address));
    } else {
        Log("%s at %#llx is not GT7 1.71's: VR is off", name, static_cast<unsigned long long>(address));
    }
    return false;
}

/// Native::HookEntry and CountEntry at an address of 1.71. The moved instructions are the running update's own.
void* Hook(Native::NearCode& code, u8* exe_base, u64 address, std::span<const u8> prologue, void* hook, const char* name) {
    const std::span<const u8> expected = Places::Bytes(address, prologue);
    if (expected.empty()) {
        Log("%s (%#llx in 1.71) is not known in 1.73: not hooked", name, static_cast<unsigned long long>(address));
        return nullptr;
    }
    return Native::HookEntry(code, exe_base, At(address), expected, hook, name);
}
