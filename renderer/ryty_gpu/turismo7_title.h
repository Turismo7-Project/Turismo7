#pragma once
#include <initializer_list>
// Recognition is deliberately limited to the GT7 title artwork, not other menus.
// All sample coordinates are fractions of the client area, using a 2560 x 1080 grid.
namespace Turismo7Title {
enum class Link { None, Repository, Support };
inline constexpr char support_url[] = "https://livepix.gg/turismo7project";
inline constexpr float support_top = 209.f, support_bottom = 273.f;
constexpr Link LinkAt(float x, float y) {
    if (x < -267.f || x > 267.f) return Link::None;
    if (y >= -60.f && y <= 187.f) return Link::Repository;
    if (y >= support_top && y <= support_bottom) return Link::Support;
    return Link::None;
}
static_assert(LinkAt(0, 142) == Link::Repository && LinkAt(0, 198) == Link::None);
static_assert(LinkAt(0, 241) == Link::Support && LinkAt(268, 241) == Link::None);

template<class Sample>
bool Matches(Sample pixel) {
    for (int x : {1720, 1775, 2490}) {
        auto c = pixel(x);
        if ((c & 255) > 15 || ((c >> 8) & 255) > 15 || ((c >> 16) & 255) > 15) return false;
    }
    for (int x : {537, 568, 610}) {
        auto c = pixel(x);
        int r = c & 255, g = (c >> 8) & 255, b = (c >> 16) & 255;
        if (b < 85 || b < g + 24 || g < r + 12) return false;
    }
    for (int x : {860, 913, 976, 1024}) {
        auto c = pixel(x);
        int r = c & 255, g = (c >> 8) & 255, b = (c >> 16) & 255;
        if (r < 105 || r < g + 55 || r < b + 55) return false;
    }
    return true;
}
}
