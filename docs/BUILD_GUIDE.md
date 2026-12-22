# Compilação verificada

No Debian 13, com GCC 14.2, CMake 3.31.6 e Ninja no PATH, a partir da raiz limpa sem submódulos inicializados, execute:

```sh
cmake --preset linux-release-cli &&
cmake --build --preset linux-release-cli --parallel 2 &&
ctest --test-dir build/linux-release-cli --output-on-failure --no-tests=error
```

O conversor build/linux-release-cli/core/relinker/ryty gerado teve SHA-256 449467dedaccb3d884309716912e3237dd84c694b4b35abd8ff9c34886f0c90e. O CMake omitiu libs/*.prx por ausência dos submódulos. Este resultado cobre apenas CLI e testes.

Para Windows x64, use ci-package-release.yml no commit revisado. A etapa Windows configura as ferramentas nativas e usa ci/build-windows.ps1 e loader/build.cmd. O launcher exige compilador .NET Framework compatível com C# 5. Confira logs, manifesto, ZIP e hash antes de executar em máquina de teste com Vulkan. Reprodução integral pendente.

## Compilação cruzada de diagnóstico

No Linux, use PowerShell 7.4.13 com Roslyn e referências de Microsoft.NETFramework.ReferenceAssemblies.net48 1.0.3, extraídas do pacote NuGet de SHA-256 8a7e348538e7eb91351696911689f49e3d4f63f8bab517432bbe159b8b1104a2. Execute na raiz, com diretório de saída existente e arquivo de saída novo.

```sh
pwsh -NoProfile -File ci/check-launcher.ps1 /caminho/net48/build/.NETFramework/v4.8 /caminho/saida/Turismo7.exe
python3 ci/source_snapshot.py /caminho/Turismo7-2.0.1-Source.zip /caminho/saida/review.zip
```

O compilador usa os arquivos e recursos listados em loader/build.cmd. Duas compilações produziram o mesmo SHA-256. Os avisos CS1701 sobre referências de assemblies, CS0108 em NotesView.Layout e CS0649 em dois campos precisam de revisão no Windows. O ZIP de revisão usa Python 3.11+, git archive do HEAD e fontes preservadas verificadas. Contém os binários rastreados no Git e não foi aprovado para distribuição.
