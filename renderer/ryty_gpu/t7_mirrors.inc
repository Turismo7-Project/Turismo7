// SPDX-License-Identifier: GPL-2.0-or-later
// FEAT-RT-358. Shared between monitor and OpenXR builds.
/// GFX-GT7-733 (SHADGT_VR_MIRROR_SCALE, 1.5 or 2): the size of the car's mirrors in stereo, times 1024x256 an eye. The
/// game has a factor for it, 1.0 at 0x5904e10, which only the mirrors read (0x25ac14d, 0x25af43c): pictures, view,
/// light grid and shader constants all go by it.
void LargerMirrors(u8* game, bool monitor = false) {
    const char* const env = std::getenv(monitor ? "T7_MONITOR_MIRROR" : "SHADGT_VR_MIRROR_SCALE");
    if (!env || !*env) return;
    const float scale = std::strtof(env, nullptr);
    if (scale == 1.0f) return;
    if (scale != 1.5f && scale != 2.0f) {
        Log("SHADGT_VR_MIRROR_SCALE takes 1, 1.5 or 2: the mirrors keep their size");
        return;
    }
    static constexpr std::array<u8, 4> one{0x00, 0x00, 0x80, 0x3f};
    static constexpr std::array<u8, 8> grid{0xc5, 0xfa, 0x10, 0x05, 0xbb, 0x8c, 0x35, 0x03};
    static constexpr std::array<u8, 9> pass{0xc4, 0xe2, 0x79, 0x18, 0x05, 0xcb, 0x59, 0x35, 0x03};
    if (!Matches(game, 0x5904e10, one, "the mirrors' scale") || !Matches(game, 0x25ac14d, grid, "the mirrors' light grid") ||
        !Matches(game, 0x25af43c, pass, "the mirrors' pictures") ||
        !MoreRaceRoom(game, scale == 2.0f ? 72 : 32, "larger mirrors")) {
        return;
    }
    if (!Overwrite(game + At(0x5904e10), std::bit_cast<std::array<u8, 4>>(scale))) return;
    mirror_width = static_cast<u32>(1024 * scale), mirror_height = static_cast<u32>(256 * scale);
    Log("car mirrors of %ux%u %s", mirror_width, mirror_height, monitor ? "monitor" : "per eye");
}
