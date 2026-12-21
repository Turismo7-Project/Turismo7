// SPDX-License-Identifier: GPL-2.0-or-later
// FIX-GT7-279: adjust only filtered surface textures before both sampler caches.
#pragma once
#include <cmath>
#include <cstdlib>
#include <algorithm>
#include "video_core/amdgpu/resource.h"
namespace Vulkan {
inline void ApplyGt7Sharpness(AmdGpu::Sampler& s, bool fragment, bool depth, bool explicit_lod,
                              float delta, float limit) {
    if (!fragment || depth || explicit_lod || delta == 0.f || !std::isfinite(delta) ||
        !(limit > 0.f) || !s.Valid() || s.HasReservedBits() || s.force_unnormalized.Value() ||
        s.mip_filter == AmdGpu::MipFilter::None || s.MaxLod() <= s.MinLod() ||
        s.filter_mode != AmdGpu::FilterMode::Blend) return;
    const auto linear = [](AmdGpu::Filter f) {
        return f == AmdGpu::Filter::Bilinear || f == AmdGpu::Filter::AnisoLinear;
    };
    if (!linear(s.xy_min_filter) || !linear(s.xy_mag_filter)) return;
    const float value = std::clamp(s.LodBias() + delta, -std::min(limit,32.f),
                                  std::min(limit,8191.f/256.f));
    s.lod_bias.Assign(u64(s64(std::round(value * 256.f))) & 0x3fff);
}
inline float Gt7SharpnessOffset() {
    static const float delta = [] {
        const char* env = std::getenv("SHADGT_TEXTURE_LOD_BIAS");
        return env && *env ? std::strtof(env,nullptr) : 0.f;
    }();
    return delta;
}
}
