#pragma once
#include <cstdint>
#include <cstddef>

namespace Vulkan {
struct TableWindowCursor {
    static constexpr std::uint32_t Capacity = 64 * 1024;
    std::uint8_t* data{};
    std::uint64_t tick{};
    std::uint32_t slot{};
    std::uint32_t used{};

    bool Fits(std::uint64_t list, std::uint32_t bytes) const {
        return data && slot && tick == list && bytes <= Capacity - used;
    }
    // Tables consist of 16-byte rows, and the shader indexes them in those units.
    std::uint32_t Take(std::uint32_t bytes) {
        const auto offset = used;
        used += (bytes + 15u) & ~15u;
        return offset;
    }
};

constexpr bool CanReserveTablePage(std::size_t free_slots, std::size_t next,
                                   std::size_t capacity, std::size_t count) {
    return next <= capacity && count <= free_slots + (capacity - next);
}
}
