# Compilação verificada

No Debian 13, com GCC 14.2, CMake 3.31.6 e Ninja no PATH, a partir da raiz limpa sem submódulos inicializados, execute:

```sh
cmake --preset linux-release-cli &&
cmake --build --preset linux-release-cli --parallel 2 &&
ctest --test-dir build/linux-release-cli --output-on-failure --no-tests=error
```

O conversor build/linux-release-cli/core/relinker/ryty gerado teve SHA-256 449467dedaccb3d884309716912e3237dd84c694b4b35abd8ff9c34886f0c90e. O CMake omitiu libs/*.prx por ausência dos submódulos. Este resultado cobre apenas CLI e testes.

Para Windows x64, use ci-package-release.yml no commit revisado. A etapa Windows configura as ferramentas nativas e usa ci/build-windows.ps1 e loader/build.cmd. O launcher exige compilador .NET Framework compatível com C# 5. Confira logs, manifesto, ZIP e hash antes de executar em máquina de teste com Vulkan. Reprodução integral pendente.
