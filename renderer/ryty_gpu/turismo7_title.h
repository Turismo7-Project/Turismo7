#pragma once
#include <initializer_list>
// Recognition is deliberately limited to the GT7 title artwork, not other menus.
// All sample coordinates are fractions of the client area, using a 2560 x 1080 grid.
namespace Turismo7Title {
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
