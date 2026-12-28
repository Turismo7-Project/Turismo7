#include "../turismo7_shader_progress.h"
#include <cassert>
using namespace T7Progress;
using namespace std::chrono;
int main() {
    auto at = [](int s) { return Clock::time_point{} + seconds{s}; };
    assert(Percent(0) == "0%");
    assert(Percent(0.0001) == Text("<0,1%", "<0.1%"));
    assert(Percent(0.005) == Text("0,5%", "0.5%"));
    assert(Percent(660.0/661) == "99%");
    assert(Percent(1) == "100%");
    Pace pace;
    for (int i=0; i<30; ++i) assert(!pace.Update(i,661,true,at(i)));
    assert(pace.Update(30,661,true,at(30)).value()==631);
    assert(!pace.Update(30,661,false,at(31)));
    assert(!pace.Update(31,661,true,at(500)));
    for (int i=1; i<=30; ++i) {
        assert(!pace.Update(31+(i<15 ? i*10 : 150),661,true,at(500+i)));
    }
    assert(!pace.Update(661,661,true,at(531)));
    assert(!pace.Update(0,103969,true,at(532)));
    Watch watch;
    assert(!watch.Check(660,661,2,at(0)));
    assert(!watch.Check(660,661,2,at(59)));
    assert(watch.Check(660,661,2,at(60)));
    assert(!watch.Check(660,661,2,at(301)));
    assert(at(301)-watch.changed>seconds(300));
    assert(!watch.Check(661,661,2,at(302)));
    assert(!watch.Check(661,661,3,at(361)));
    assert(!watch.reported && watch.changed==at(361));
    for (int i=1;i<=600;++i) assert(!watch.Check(i,103969,0,at(361+i)));
    assert(!watch.reported);
    std::puts(Calculating());
}
