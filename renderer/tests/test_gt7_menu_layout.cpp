// SPDX-License-Identifier: GPL-2.0-or-later
// The 16:9 panel of GT7's menus inside a wider or a taller display (FEAT-SGT-243).
#include <utility>
#include <gtest/gtest.h>
#include "ryty_gpu/gt7_menu_layout.h"

using Gt7MenuLayout::Panel;
using Gt7MenuLayout::Shaped;

namespace {
void ExpectPanel(unsigned display_w, unsigned display_h, unsigned w, unsigned h) {
    const auto panel = Panel(display_w, display_h);
    EXPECT_EQ(panel.width, w) << display_w << "x" << display_h;
    EXPECT_EQ(panel.height, h) << display_w << "x" << display_h;
}
} // namespace

// FIX-GT7-278
TEST(Gt7MenuLayout, NativeTallMenuDefaultAndOverrides) {
    using Gt7MenuLayout::NativeTallMenus;
    EXPECT_FALSE(NativeTallMenus(16.f / 10.f, nullptr));
    EXPECT_FALSE(NativeTallMenus(2560.f / 1600.f, ""));
    EXPECT_TRUE(NativeTallMenus(16.f / 10.f, "1"));
    EXPECT_FALSE(NativeTallMenus(16.f / 10.f, "0"));
    EXPECT_TRUE(NativeTallMenus(4.f / 3.f, nullptr));
    EXPECT_TRUE(NativeTallMenus(3.f / 2.f, nullptr));
    EXPECT_FALSE(NativeTallMenus(4.f / 3.f, "0"));
}

TEST(Gt7MenuLayout, WiderDisplaysKeepTheirHeight) {
    ExpectPanel(3440, 1440, 2560, 1440);
    ExpectPanel(2560, 1080, 1920, 1080);
    ExpectPanel(5120, 1440, 2560, 1440);
    ExpectPanel(3840, 1080, 1920, 1080);
    ExpectPanel(2576, 1080, 1920, 1080);
    EXPECT_TRUE(Shaped(3440, 1440));
}

TEST(Gt7MenuLayout, TallerDisplaysKeepTheirWidth) {
    ExpectPanel(1920, 1200, 1920, 1080); // 16:10
    ExpectPanel(1920, 1440, 1920, 1080); // 4:3
    ExpectPanel(2560, 1600, 2560, 1440);
    ExpectPanel(3456, 2160, 3456, 1944);
    EXPECT_TRUE(Shaped(1920, 1200));
    EXPECT_TRUE(Shaped(1920, 1440));
}

TEST(Gt7MenuLayout, SixteenByNineDisplaysAreTheirOwnPanel) {
    for (const auto [w, h] : {std::pair{1280u, 720u}, {1600u, 900u}, {1920u, 1080u},
                              {2560u, 1440u}, {3200u, 1800u}, {3840u, 2160u}}) {
        ExpectPanel(w, h, w, h);
        EXPECT_FALSE(Shaped(w, h)) << w << "x" << h;
    }
}

TEST(Gt7MenuLayout, FullWidthIncludesRealTwentyOneByNineDisplays) {
    using Gt7MenuLayout::Is21By9;
    EXPECT_TRUE(Is21By9(21.0f / 9.0f));
    EXPECT_TRUE(Is21By9(2560.0f / 1080.0f));
    EXPECT_TRUE(Is21By9(3440.0f / 1440.0f));
    EXPECT_TRUE(Is21By9(3840.0f / 1600.0f));
    EXPECT_FALSE(Is21By9(16.0f / 9.0f));
    EXPECT_FALSE(Is21By9(16.0f / 10.0f));
    EXPECT_FALSE(Is21By9(32.0f / 9.0f));
    EXPECT_FALSE(Is21By9(0.0f));
}

TEST(Gt7MenuLayout, StretchRequiresGt7AndTwentyOneByNineProfileAndOutput) {
    using Gt7MenuLayout::StretchPresentation;
    constexpr float output = 2560.0f / 1080.0f;
    EXPECT_TRUE(StretchPresentation(true, 21.0f / 9.0f, output));
    EXPECT_TRUE(StretchPresentation(true, output, output));
    EXPECT_FALSE(StretchPresentation(false, output, output));
    EXPECT_FALSE(StretchPresentation(true, 0.0f, output));
    EXPECT_FALSE(StretchPresentation(true, output, 16.0f / 9.0f));
    EXPECT_FALSE(StretchPresentation(true, output, 32.0f / 9.0f));
}

TEST(Gt7MenuLayout, NativeTwentyOneByNineKeepsTheFlipSizeAcrossTransitions) {
    using Gt7MenuLayout::Extent;
    using Gt7MenuLayout::FlipExtent;
    const Extent output{2560, 1080};
    const auto menu = Panel(output.width, output.height);
    for (bool track : {false, true, false}) {
        const auto flip = FlipExtent(output, menu, track, false);
        EXPECT_EQ(flip.width, 2560u);
        EXPECT_EQ(flip.height, 1080u);
    }
    EXPECT_EQ(FlipExtent(output, menu, false, true).width, 1920u);
    EXPECT_EQ(FlipExtent({3840, 1080}, menu, false, false).width, 1920u);
}

TEST(Gt7MenuLayout, TwentyOneByNineHudUsesTheWholeOutput) {
    const auto full = Gt7MenuLayout::HudSpan(2560.0f, 1080.0f, true);
    const auto fitted = Gt7MenuLayout::HudSpan(2560.0f, 1080.0f, false);
    EXPECT_EQ(full, (std::array{0.0f, 1.0f, 0.0f, 1.0f}));
    EXPECT_FLOAT_EQ(fitted[0], 0.125f);
    EXPECT_FLOAT_EQ(fitted[1], 0.875f);
}
