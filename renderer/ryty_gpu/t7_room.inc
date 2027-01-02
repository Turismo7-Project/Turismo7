// SPDX-License-Identifier: GPL-2.0-or-later
// FEAT-RT-358. Shared between monitor and OpenXR builds.
bool Overwrite(u8* at, std::span<const u8> bytes) {
    DWORD old = 0;
    if (!VirtualProtect(at, bytes.size(), PAGE_EXECUTE_READWRITE, &old)) return false;
    std::memcpy(at, bytes.data(), bytes.size());
    VirtualProtect(at, bytes.size(), old, &old);
    FlushInstructionCache(GetCurrentProcess(), at, bytes.size());
    return true;
}

/// GFX-GT7-733: more room in the block all of a race's pictures lie in (see SetEyeSize, which runs later and keeps what is added here).
bool MoreRaceRoom(u8* game, u32 mib, const char* what) {
    static constexpr std::array<u64, 2> places{0x27ba9f2, 0x27baa03}; // mov ecx (a Pro), mov eax
    static constexpr std::array<u8, 2> codes{0xb9, 0xb8};
    std::array<u32, 2> sizes{};
    for (size_t i = 0; i < places.size(); ++i) {
        std::memcpy(&sizes[i], game + At(places[i]) + 1, sizeof(u32));
        if (game[At(places[i])] != codes[i] || u64{sizes[i]} + (u64{mib} << 20) > 0x7fe00000) {
            Log("no more room for the race's pictures: %s stays as it was", what);
            return false;
        }
        sizes[i] += mib << 20;
    }
    for (size_t i = 0; i < places.size(); ++i) {
        std::array<u8, 4> bytes;
        std::memcpy(bytes.data(), &sizes[i], sizeof(u32));
        if (!Overwrite(game + At(places[i]) + 1, bytes)) return false;
    }
    Log("%u MiB more for the race's pictures (%s): %u, on a Pro %u", mib, what, sizes[1] >> 20, sizes[0] >> 20);
    return true;
}
