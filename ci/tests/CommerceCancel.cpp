// Regression for unavailable commerce. No accounts or network requests.
#include <cassert>
#include <cstdio>
#include "prx/libSceNpCommerce/Export.cpp"
int main() {
    int arg = 1;
    struct Result { int status; unsigned char approved; } result{0, 1};
    assert(sceNpCommerceDialogOpen(&arg) == COMMON_DIALOG_ERROR_NOT_INITIALIZED);
    for(int i = 0; i < 2; ++i) {
        assert(sceNpCommerceDialogInitialize() == 0);
        assert(sceNpCommerceDialogOpen(nullptr) == COMMON_DIALOG_ERROR_ARG_NULL);
        assert(sceNpCommerceDialogGetResult(&result) == COMMON_DIALOG_ERROR_NOT_FINISHED);
        assert(sceNpCommerceDialogOpen(&arg) == 0);
        assert(sceNpCommerceDialogGetStatus() == COMMON_DIALOG_STATUS_FINISHED);
        result = {0, 1};
        assert(sceNpCommerceDialogGetResult(&result) == 0);
        assert(result.status == COMMON_DIALOG_RESULT_USER_CANCELED && result.approved == 0);
        assert(sceNpCommerceDialogClose() == 0);
        assert(sceNpCommerceDialogTerminate() == 0);
    }
    puts("PASS commerce cancellation and reopen");
}
