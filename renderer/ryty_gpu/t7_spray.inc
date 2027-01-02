// SPDX-License-Identifier: GPL-2.0-or-later
// FEAT-RT-358. Shared between monitor and OpenXR builds.
/// GFX-GT7-801 (SHADGT_VR_SPRAY_SIZE): the game draws spray, smoke and dust into a small picture an eye and picks one of six sizes anew for each
/// frame (0x34ae50a), so that what the particles cover stays below half an eye's pixels. Near a limit it went back and forth, 129 times in
/// 2,800 frames: the spray jumped as if it had few pictures a second. Now a coarser size takes 6 frames in a row that ask for it, a finer
/// one 60 with some room to spare. The sum it goes by (+0x298, made in 0x34ac050) is set to one that gives the size held.
using SortParticles = u64(PS4_SYSV_ABI*)(u8*, void*, void*, void*);
SortParticles g_sort_particles{};
constexpr std::array<float, 6> kSprayAreas{0.1875f, 0.13020833f, 0.083333333f, 0.046875f, 0.032552083f, 0.020833333f}; // of the eye: 480x640 to 160x213 of 1280x1280
int SpraySizeHeld() {                                                                                                  // 0 to 5; -1: slowly
    static const int wanted = [] {
        const char* const env = std::getenv("SHADGT_VR_SPRAY_SIZE");
        return env && env[0] >= '0' && env[0] <= '5' ? env[0] - '0' : -1;
    }();
#ifdef RYGT_VR_DEV
    static constexpr std::array<const char*, 6> words{"size0", "size1", "size2", "size3", "size4", "size5"};
    for (int i = 0; i < 6; ++i) {
        if (Dev(words[i])) return i;
    }
#endif
    return wanted;
}
// FEAT-RT-358. Opt-in monitor path, separate from all headset settings.
static int monitor_spray = 0;
float SprayBudget() { // how much of an eye's pixels the particles may cover
    static const float wanted = [] {
        if (monitor_spray) return monitor_spray == 1 ? 0.25f : monitor_spray == 2 ? 0.5f : 1.0f;
        const char* const env = std::getenv("SHADGT_VR_SPRAY_BUDGET");
        return env && *env ? std::clamp(std::strtof(env, nullptr), 0.1f, 16.0f) : 4.0f;
    }();
#ifdef RYGT_VR_DEV
    if (Dev("budget05")) return 0.5f;
    if (Dev("budget2")) return 2.0f;
#endif
    return wanted;
}
u64 PS4_SYSV_ABI SortParticlesHook(u8* self, void* a, void* b, void* c) {
    const u64 result = g_sort_particles(self, a, b, c);
#ifdef RYGT_OPENXR
    if (!monitor_spray && (!g_game || g_game[kVrOn] != 1 || Dev("sizegame"))) return result;
#endif
    struct Held {
        u8* self = nullptr;
        int size = 0;
        u32 coarser = 0, finer = 0;
    };
    static std::array<Held, 4> all{};
    static std::mutex mutex;
    float covered, budget;
    std::memcpy(&covered, self + 0x298, 4);
    std::memcpy(&budget, self + 0x2c4, 4);
    if (!(budget > 0.0f) || !(covered >= 0.0f)) return result;
    std::scoped_lock lock{mutex};
    Held* held = nullptr;
    for (Held& one : all) {
        if (one.self == self || !one.self) {
            held = &one;
            break;
        }
    }
    if (!held) held = &all[0];
    if (held->self != self) *held = {.self = self};
    if (const int fixed = monitor_spray ? -1 : SpraySizeHeld(); fixed >= 0) {
        held->size = fixed;
    } else {
        const float room = SprayBudget();
        const bool coarser = held->size < 5 && covered * kSprayAreas[held->size] > room;
        const bool finer = held->size > 0 && covered * kSprayAreas[held->size - 1] <= 0.7f * room;
        held->coarser = coarser ? held->coarser + 1 : 0, held->finer = finer ? held->finer + 1 : 0;
        if (held->coarser >= 6) {
            ++held->size, held->coarser = 0;
        } else if (held->finer >= 60) {
            --held->size, held->finer = 0;
        }
    }
    const float says = 0.999f * budget / kSprayAreas[held->size];
    std::memcpy(self + 0x298, &says, 4);
#ifdef RYGT_VR_DEV
    if (static u32 calls = 0; ++calls % 90 == 0) Log("[spray] covered %.2f eyes, size %d, budget %.2f", covered, held->size, budget);
#endif
    return result;
}
void HoldSpraySize(Native::NearCode& code, u8* exe_base, u8* game) {
    const char* const env = std::getenv("SHADGT_VR_SPRAY_SIZE");
    if (!monitor_spray && env && env[0] == 'g') return; // game
    static constexpr std::array<u8, 13> entry{0x55, 0x48, 0x89, 0xe5, 0x41, 0x57, 0x41, 0x56, 0x41, 0x55, 0x41, 0x54, 0x53};
    static constexpr std::array<u8, 24> sizes{0x08, 0x02, 0x03, 0x01, 0x10, 0x0c, 0x05, 0x05, 0x04, 0x03, 0x01, 0x01,
                                              0x10, 0x04, 0x03, 0x01, 0x20, 0x18, 0x05, 0x05, 0x08, 0x06, 0x01, 0x01};
    static constexpr std::array<u8, 9> reads{0xc4, 0xc1, 0x7a, 0x10, 0x85, 0x98, 0x02, 0x00, 0x00}; // vmovss xmm0, [r13+0x298]
    if (!Matches(game, 0x5947c30, sizes, "the spray's sizes") || !Matches(game, 0x34ae3c2, reads, "the spray's size")) return;
    g_sort_particles = reinterpret_cast<SortParticles>(
        Hook(code, exe_base, 0x34ac050, entry, reinterpret_cast<void*>(&SortParticlesHook), "GT7 particles' order"));
    if (g_sort_particles) Log("the small picture of spray changes its size slowly");
}
