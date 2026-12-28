#include "../../src/video_core/renderer_vulkan/table_window_cursor.h"
#include <array>
#include <cassert>
#include <cstdio>
#include <cstring>
#include <random>
using namespace Vulkan;
int main() {
    constexpr auto cap = TableWindowCursor::Capacity;
    std::array<std::uint8_t,cap+16> mem{};
    TableWindowCursor w{};
    assert(!w.Fits(1,16));
    w = {mem.data(),1,1,0};
    assert(!w.Fits(2,16));
    assert(w.Take(cap/2)==0);
    assert(w.Fits(1,cap/2));
    assert(w.Take(cap/2)==cap/2);
    assert(!w.Fits(1,1));
    w = {};
    assert(!w.Fits(1,16));
    assert(!CanReserveTablePage(0,4065,4096,32));
    assert(CanReserveTablePage(0,4064,4096,32));
    assert(CanReserveTablePage(31,4095,4096,32));
    assert(!CanReserveTablePage(31,4096,4096,32));
    assert(CanReserveTablePage(32,4096,4096,32));
    for (unsigned left=0; left<=4095; ++left) {
        unsigned free = left/3;
        unsigned next = 4096-(left-free);
        assert(CanReserveTablePage(free,next,4096,32)==(left>=32));
    }
    // Simulate two table rows per draw interspersed with unrelated uploads.
    unsigned original=0, packed=0, previous=~0u, offset=0;
    for (unsigned draw=0;draw<12000;++draw) {
        offset+=16384;
        for(unsigned size:{256u,128u}) {
            unsigned window=offset/(cap/2);
            if(window!=previous) ++original;
            previous=window;
            offset+=size;
            if(!w.Fits(8,size)) w={mem.data(),8,++packed,0};
            auto at=w.Take(size);
            assert(at%16==0 && at+size<=cap);
        }
    }
    assert(original>4095 && packed<100);
    std::printf("Mixed uploads: %u original, %u packed\n",original,packed);
    std::mt19937 random{42};
    for(unsigned i=0; i<100000; ++i) {
        unsigned size=1+random()%(cap/2);
        unsigned tick=9+i/100;
        if(!w.Fits(tick,size)) w={mem.data(),tick,1,0};
        auto at=w.Take(size);
        assert(at%16==0 && at+size<=cap && w.used<=cap);
        std::memset(mem.data()+at,0x77,size);
        const auto address=(std::uint64_t(at)<<32)|w.slot;
        assert((address>>32)==at && std::uint32_t(address)==1);
    }
    for(unsigned i=cap;i<mem.size();++i) assert(!mem[i]);
    std::puts("PASS: bounds, offsets, retirement, atomic admission, pressure");
}
