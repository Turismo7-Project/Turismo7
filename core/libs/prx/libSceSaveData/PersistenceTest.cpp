#include <windows.h>
#include <cassert>
#include "prx/libSceSaveData/SaveDataCore.hpp"
namespace fs=std::filesystem;
fs::path root;
extern "C" fs::path ResolvePath_nid_no_patch(const char*) {return root;}
int main(int argc,char**argv){
 using namespace savedata;
 assert(argc==3);
 root=fs::absolute(argv[1])/"_sd";
 state().instances=1;
 auto &slot=state().memory[memory_key(1,0)];
 slot.data.resize(1024*1024);
 auto path=memory_directory(1,0)/"memory.dat";
 char value=0;
 auto check=[&](){std::ifstream in(path,std::ios::binary);in.seekg(20);assert(in.get()==42);};
 if(std::string(argv[2])=="read"){check();return 0;}
 assert(!fs::exists(path));
 MemoryData data{&value,1,20};
 SaveDataMemorySet2 req{};req.user_id=1;req.data_num=1;req.data=reinterpret_cast<const SaveDataMemoryData*>(&data);
 for(value=39;value<=42;++value)assert(set_memory_internal(&req)==SD_OK);
 check();
 HANDLE lock=CreateFileW(path.c_str(),GENERIC_READ,FILE_SHARE_READ,nullptr,OPEN_EXISTING,0,nullptr);
 assert(lock!=INVALID_HANDLE_VALUE);
 assert(set_memory_internal(&req)==SD_ERROR_INTERNAL);
 CloseHandle(lock);check();assert(slot.data[20]==42);
 std::puts("OK");
}
