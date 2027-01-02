// SPDX-License-Identifier: GPL-2.0-or-later
// FEAT-RT-356: GT7 single-row performance strip.
#pragma once
#include "ryty_vr_load.h"
#include "ryty_wheel.h"
#include <winternl.h>
#include <d3dkmthk.h>
#include <cmath>
#include <numeric>

namespace Vulkan {
u64 HudUsage();
u64 HudBudget();
u64 HudAdapter();
}

namespace T7Hud {
using Clock=std::chrono::steady_clock;
inline std::atomic<int> cpu{-1},gpu{-1},memory{-1},temp{-1};
inline std::atomic<bool> sampling{false};
// FEAT-RT-362. Only the launcher queries CPU sensors. Discard stale or invalid samples.
inline std::atomic<int> cpuTemp{-1};
inline std::atomic<int> cpuClock{-1},gpuClock{-1},gpuPower{-1};
inline int ProcessorTemperature() {
    char key[64];
    std::snprintf(key,sizeof(key),"Local\\Turismo7.Cpu.%lu",GetCurrentProcessId());
    HANDLE mapping=OpenFileMappingA(FILE_MAP_READ,FALSE,key);
    if (!mapping) {cpuClock=-1;gpuClock=-1;gpuPower=-1;return -1;}
    const auto view=static_cast<const volatile LONG64*>(MapViewOfFile(mapping,FILE_MAP_READ,0,0,32));
    int value=-1;
    if (view) {
        auto read=[&](int i,int limit){
            const auto raw=static_cast<u64>(view[i]);
            const auto n=static_cast<int>(raw & 0xffffffffu);
            return GetTickCount()-static_cast<DWORD>(raw>>32)<5000 && n>0 && n<limit?n:-1;
        };
        cpuClock=read(1,15000);gpuClock=read(2,15000);gpuPower=read(3,2000);
        const auto sample=static_cast<u64>(*view);
        const int degrees=static_cast<int>(sample & 0xffffffffu);
        if (GetTickCount()-static_cast<DWORD>(sample>>32)<5000 && degrees>0 && degrees<150) value=degrees;
        UnmapViewOfFile(const_cast<const LONG64*>(view));
    }
    CloseHandle(mapping);
    return value;
}

inline int Temperature() {
    const auto id=Vulkan::HudAdapter();
    if (!id) return -1;
    const auto dll=GetModuleHandleW(L"gdi32.dll");
    if (!dll) return -1;
    const auto open=reinterpret_cast<decltype(&D3DKMTOpenAdapterFromLuid)>(GetProcAddress(dll,"D3DKMTOpenAdapterFromLuid"));
    const auto close=reinterpret_cast<decltype(&D3DKMTCloseAdapter)>(GetProcAddress(dll,"D3DKMTCloseAdapter"));
    const auto query=reinterpret_cast<decltype(&D3DKMTQueryAdapterInfo)>(GetProcAddress(dll,"D3DKMTQueryAdapterInfo"));
    D3DKMT_OPENADAPTERFROMLUID a{};
    std::memcpy(&a.AdapterLuid,&id,sizeof(id));
    if (!open || !close || !query || open(&a)!=0) return -1;
    D3DKMT_ADAPTER_PERFDATA data{};
    D3DKMT_QUERYADAPTERINFO request{a.hAdapter,KMTQAITYPE_ADAPTERPERFDATA,&data,sizeof(data)};
    const auto status=query(&request);
    const D3DKMT_CLOSEADAPTER handle{a.hAdapter};
    close(&handle);
    return status==0 && data.Temperature>0 && data.Temperature<1500 ? int((data.Temperature+5)/10) : -1;
}

inline DWORD WINAPI Sample(void*) {
    // The render thread never waits for Windows performance counters.
    try {
        using namespace Vulkan::RytyVr::Load;
        static Shares engines;
        const auto busy=engines.Take(true);
        auto it=busy.find(GetCurrentProcessId());
        gpu=it==busy.end() ? -1 : int(std::clamp(it->second,0.,100.)+.5);
        temp=Temperature();
        cpuTemp=ProcessorTemperature();
        PROCESS_MEMORY_COUNTERS m{};
        memory=K32GetProcessMemoryInfo(GetCurrentProcess(),&m,sizeof(m)) ? int(m.WorkingSetSize>>20) : -1;
        FILETIME creation{},exit{},kernel{},user{};
        if (GetProcessTimes(GetCurrentProcess(),&creation,&exit,&kernel,&user)) {
            const auto now=Clock::now();
            const u64 ticks=Ticks(kernel)+Ticks(user);
            static auto last=now;
            static u64 prev=ticks;
            const double dt=std::chrono::duration<double>(now-last).count();
            if(dt>0) cpu=int(std::clamp((ticks-prev)*1.e-5/dt/std::max(1u,std::thread::hardware_concurrency()),0.,100.)+.5);
            prev=ticks;
            last=now;
        }
    } catch (...) { gpu=-1; }
    sampling=false;
    return 0;
}
inline void Poll() {
    static auto next=Clock::time_point{};
    const auto now=Clock::now();
    if (now<next || sampling.exchange(true)) return;
    next=now+std::chrono::seconds(1);
    if(!QueueUserWorkItem(Sample,nullptr,WT_EXECUTEDEFAULT)) sampling=false;
}

struct History {
    std::array<float,180> ms{};
    unsigned head=0,count=0;
    u32 previous=0;
    Clock::time_point last{};
    float low=0,mean=0;
    void Add(u32 frame,Clock::time_point now) {
        if (frame==previous) return;
        const auto delta=frame-previous;
        const float elapsed=std::chrono::duration<float,std::milli>(now-last).count();
        if (!previous || frame<previous || elapsed>2000) {
            count=head=0;
            low=mean=0;
        } else if(elapsed>0) {
            ms[head]=elapsed/delta;
            head=(head+1)%ms.size();
            count=std::min<unsigned>(count+1,ms.size());
        }
        last=now;
        previous=frame;
    }
    void Stats() {
        if(!count) return;
        // FEAT-RT-366: 180 samples need only the two longest frames for 1% low.
        static_assert(std::tuple_size_v<decltype(ms)> <= 200);
        float worst=0,second=0;
        double sum=0;
        for(unsigned i=0;i<count;++i) {
            const float value=ms[i];
            sum+=value;
            if(value>=worst){second=worst;worst=value;}
            else if(value>second)second=value;
        }
        mean=static_cast<float>(sum/count);
        low=count<100 ? 0 : count==100 ? 1000.f/worst : 2000.f/(worst+second);
    }
};

inline int Option(const char* key,int fallback,int maximum=2) {
    auto s=std::getenv(key);
    return s && s[0]>='0' && s[0]<='0'+maximum && !s[1] ? s[0]-'0' : fallback;
}

inline void Draw(u32 frame,double fps,double shown,unsigned building,bool onTrack) {
    // FEAT-RT-365: local visibility only, with no change to the benchmark stream.
    static bool hidden=false;
    if(ImGui::GetIO().KeyCtrl && ImGui::IsKeyPressed(ImGuiKey_F8,false)) hidden=!hidden;
    static const int mode=Option("TURISMO7_HUD",2,3),position=Option("TURISMO7_HUD_POSITION",0);
    static History history;
    static Clock::time_point next{};
    const auto now=Clock::now();
    history.Add(frame,now);
    static const bool raceOnly=Option("TURISMO7_HUD_RACE",0,1)==1;
    if(hidden || (raceOnly && !onTrack))return;
    if(now>=next) {
        history.Stats();
        next=now+std::chrono::milliseconds(250);
        if(mode>0) Poll();
    }
    static const auto fields=[] {
        std::array<bool,16> result{};
        const char* s=std::getenv("TURISMO7_HUD_FIELDS");
        result.fill(true);
        if(mode==3 && s && std::string_view(s).size()==result.size())
            for(size_t i=0;i<result.size();++i)result[i]=s[i]!='0';
        return result;
    }();
    const auto* v=ImGui::GetMainViewport();
    if(v->Size.x<100 || v->Size.y<50) return;
    auto* font=ImGui::GetFont();
    auto* dl=ImGui::GetForegroundDrawList();
    static const float scale=std::array<float,5>{.85f,1.f,1.15f,1.30f,1.5f}[Option("TURISMO7_HUD_SCALE",1,4)];
    const float u=std::clamp(v->Size.y/1080.f,.72f,2.5f)*scale;
    static const int alpha=std::array<int,5>{89,128,179,217,255}[Option("TURISMO7_HUD_OPACITY",4,4)];
    const auto tint=[](ImU32 color){return (color & ~IM_COL32_A_MASK) |
        ((((color & IM_COL32_A_MASK)>>IM_COL32_A_SHIFT)*alpha/255)<<IM_COL32_A_SHIFT);};
    const auto white=IM_COL32(246,248,252,255),grey=IM_COL32(176,187,204,255);
    const auto hot=IM_COL32(255,114,94,255),blue=IM_COL32(91,186,255,255);
    struct Cell {const char* name;char value[40];ImU32 color;float width;};
    std::array<Cell,16> cells{};
    int count=0;
    const bool branded=v->Size.x>=270*u;
    const float start=branded ? 96.f : 6.f;
    float width=start;
    auto add=[&](const char* name,ImU32 color,const char* fmt,auto... args){
        auto& c=cells[count];
        c.name=name;c.color=color;
        std::snprintf(c.value,sizeof(c.value),fmt,args...);
        c.width=font->CalcTextSizeA(15,FLT_MAX,0,name).x+font->CalcTextSizeA(19,FLT_MAX,0,c.value).x+27;
        if ((width+c.width+18)*u>v->Size.x) return;
        width+=c.width;
        ++count;
    };
    if(fields[0])add("FPS",blue,"%.0f",fps);
    if(fields[1] && shown>0) add("OUT",white,"%.0f",shown);
    if(fields[2])add("ms",history.mean>33.5f?hot:white,"%.1f",history.mean);
    if(mode>0) {
        const int g=gpu.load(),c=cpu.load();
        if(fields[3] && g>=0)add("GPU",white,g<0?"--":"%d%%",g);
        if(fields[4] && c>=0)add("CPU",white,c<0?"--":"%d%%",c);
        const auto used=Vulkan::HudUsage(),budget=Vulkan::HudBudget();
        if(budget && fields[5]) add("VRAM",used>budget*.9?hot:white,"%.1f/%.1f G",used/1073741824.,budget/1073741824.);
    }
    if(mode>=2) {
        const int ram=memory.load(),degrees=temp.load();
        if(fields[6] && ram>=0)add("RAM",white,ram<0?"--":"%.1f G",ram/1024.);
        if(fields[7])add("1% LOW",white,history.low>0?"%.0f":"--",history.low);
        const int processor=cpuTemp.load();
        if(fields[8] && processor>0)add("CPU",processor>=90?hot:white,processor>0?"%d C":"-- C",processor);
        if(fields[9] && degrees>0)add("GPU",degrees>=90?hot:white,"%d C",degrees);
        if(mode==3) {
            const int mhz=cpuClock.load(),core=gpuClock.load(),watts=gpuPower.load();
            if(fields[13] && mhz>0)add("CPU",white,"%d MHz",mhz);
            if(fields[14] && core>0)add("GPU",white,"%d MHz",core);
            if(fields[15] && watts>0)add("GPU",white,"%d W",watts);
        }
        if(fields[10] && RytyWheel::RecentlyClipped()) add("FFB",hot,"%s","CLIP");
        if(fields[11])add("PSO",building?blue:white,"%u",building);
    }
    const bool graph=mode>=2 && fields[12] && history.count>1 && (width+106)*u<v->Size.x;
    if(!count && !graph)return;
    if(graph)width+=88;
    const float left=position==1?(v->Size.x-width*u)/2:position==2?v->Size.x-(width+9)*u:9*u;
    auto p=[&](float x,float y){return ImVec2(v->Pos.x+left+x*u,v->Pos.y+(9+y)*u);};
    dl->AddRectFilled(p(0,0),p(width,34),tint(IM_COL32(7,10,17,222)),6*u);
    dl->AddRect(p(0,0),p(width,34),tint(IM_COL32(119,147,188,90)),6*u);
    if(branded) {
        ImGui::CompileNotice::DrawWordmark(dl,p(8,5).x,p(8,5).y,24*u,alpha);
        auto slash=[&](float x,ImU32 c){
            dl->AddQuadFilled(p(x,5),p(x+4,5),p(x-5,29),p(x-9,29),tint(c));
        };
        slash(89,IM_COL32(11,103,255,255));
        slash(95,IM_COL32(242,27,46,255));
    }
    float x=start;
    for(int i=0;i<count;++i){
        const auto& c=cells[i];
        if(i)dl->AddLine(p(x,9),p(x,25),tint(IM_COL32(83,94,110,180)),u);
        dl->AddText(font,15*u,p(x+10,9),tint(grey),c.name);
        dl->AddText(font,19*u,p(x+16+font->CalcTextSizeA(15,FLT_MAX,0,c.name).x,7),tint(c.color),c.value);
        x+=c.width;
    }
    if(graph){
        const unsigned n=std::min(history.count,60u);
        ImVec2 prev{};
        for(unsigned i=0;i<n;++i){
            const auto sample=history.ms[(history.head+history.ms.size()-n+i)%history.ms.size()];
            auto pt=p(x+72.f*i/(n-1),28-std::min(sample,50.f)*.44f);
            if(i)dl->AddLine(prev,pt,tint(sample>33.5f?hot:blue),1.5f*u);
            prev=pt;
        }
    }
}
} // namespace T7Hud
