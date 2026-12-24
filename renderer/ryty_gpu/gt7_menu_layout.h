// SPDX-License-Identifier: GPL-2.0-or-later
#pragma once

// The 16:9 panel GT7's menus are rendered at inside a display of another shape (Gt7NativeMenu),
// kept free of the game for the unit tests. FEAT-SGT-243: also a display taller than 16:9.

#include <algorithm>
#include <array>
#include <cstdint>

namespace Gt7MenuLayout {

struct Extent {
    std::uint32_t width = 0, height = 0;
};

// FIX-GT7-278: the requested aspect remains exact when the scene width is aligned.
constexpr bool Is16By10(float aspect) {
    return aspect > 1.5999f && aspect < 1.6001f;
}

// Keep one allocation size throughout the session on 16:10. An explicit setting
// still selects the native menu panel on any taller display.
constexpr bool NativeTallMenus(float aspect, const char* setting) {
    return setting && *setting ? *setting != '0' : !Is16By10(aspect);
}

/// The largest 16:9 extent inside the display: the display's height on one wider than 16:9
/// (2560x1440 in 3440x1440), its width on a taller one (1920x1080 in 1920x1200).
constexpr Extent Panel(std::uint32_t display_width, std::uint32_t display_height) {
    return {std::min(display_width, (display_height * 16 + 4) / 9),
            std::min(display_height, (display_width * 9 + 8) / 16)};
}

/// Whether the display is not 16:9, so that the menus and the track differ in size.
constexpr bool Shaped(std::uint32_t display_width, std::uint32_t display_height) {
    const Extent panel = Panel(display_width, display_height);
    return panel.width < display_width || panel.height < display_height;
}

// FEAT-GT7-263: include the actual panel ratios marketed as 21:9, such as 2560x1080.
constexpr bool Is21By9(float aspect) {
    constexpr float nominal = 21.0f / 9.0f;
    return aspect >= nominal * 0.965f && aspect <= nominal * 1.035f;
}

// Keep the guest's original menu layout and stretch the completed picture only on 21:9 output.
constexpr bool StretchPresentation(bool is_gt7, float requested_aspect, float output_aspect) {
    return is_gt7 && Is21By9(requested_aspect) && Is21By9(output_aspect);
}

// FEAT-GT7-263: retain the full-size flip buffer even when the guest draws a 16:9 menu into it.
constexpr Extent FlipExtent(Extent output, Extent menu, bool track, bool temporal_layout) {
    const bool fixed_wide = !temporal_layout && output.height &&
                            Is21By9(float(output.width) / output.height);
    return track || fixed_wide ? output : menu;
}

constexpr std::array<float, 4> HudSpan(float width, float height, bool full_width) {
    if (full_width || width <= 0.0f || height <= 0.0f) {
        return {0.0f, 1.0f, 0.0f, 1.0f};
    }
    const float across = std::min(1.0f, height * 16.0f / 9.0f / width);
    const float down = std::min(1.0f, width * 9.0f / 16.0f / height);
    return {0.5f - across / 2.0f, 0.5f + across / 2.0f, 0.5f - down / 2.0f, 0.5f + down / 2.0f};
}

} // namespace Gt7MenuLayout
