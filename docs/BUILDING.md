# Compilar e empacotar o Turismo7

**Turismo7 3.1.0** · [Código / Source](https://github.com/Turismo7-Project/Turismo7/tree/v3.1.0) · [Português](GUIA.md) · [English](GUIDE.md) · [Downloads](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.1.0)

Para compilar a versão publicada, use a tag `v3.1.0` em uma pasta separada. Para jogar, use os pacotes prontos.

Para compilar, usa la etiqueta `v3.1.0` en una carpeta limpia y las versiones fijadas por el proyecto. Ejecuta los destinos Launcher, Renderer, Runtime y Tools de `ci/build-windows.ps1`. Para jugar, descarga el ZIP de Windows y consulta la [guía](GUIA.es-ES.md).

For the released source, check out `v3.1.0` in a separate working directory. Use the tagged Windows build scripts and pinned tool versions. Build the Launcher, Renderer, Runtime and Tools targets with `ci/build-windows.ps1` in a clean environment. Run `python -m unittest discover -s ci/tests -p 'test_*.py'` and the launcher tests before packaging. For gameplay use the prebuilt downloads above.

O Windows x64 exige Python 3.12, Visual Studio com ferramentas C++ x64 e Windows SDK, LLVM 23.1.3, CMake 3.31.6, Ninja 1.11.1.4 e .NET SDK 10.0.401. `ci/runtime-toolchain.json` fixa GCC UCRT64 16.2.0, FFmpeg e componentes obtidos pelo alvo Tools. O script `ci/setup-hosted-windows.ps1` prepara os executores Windows do GitHub Actions.

A partir de um checkout da revisão Turismo7, configure `LLVM_ROOT` para a instalação verificada do LLVM, assegure que Python, .NET, CMake e Ninja estão no PATH e execute os alvos de `ci/build-windows.ps1`: Launcher, Renderer, Runtime e Tools. O launcher usa o compilador C# do .NET Framework fornecido pelo Windows. O alvo Tools aplica patches num checkout local do GTAdhocToolchain. Use um checkout de compilação limpo para repetir esse alvo.

O comando `python -m unittest discover -s ci/tests -p 'test_*.py'` verifica o empacotamento e as regras de procedência. `loader\test-launcher.cmd <diretório-temporário>` executa as verificações do launcher. No Linux, o workflow executa CMake e CTest com o preset `linux-release-cli`.

Para empacotar, defina `CI_CHANNEL=ci`, `CI_COMMIT_SHA` e `RENDERER_SHA` com o SHA compilado e execute `python ci/package.py` na raiz. A variável `TURISMO7_RELEASE_TAG` aciona a nomenclatura de release e deve coincidir com a versão oficial do launcher prefixada por `v`. O script exige os manifestos internos de cada componente, valida os imports entre módulos e confere os hashes no ZIP após gravá-lo. O empacotamento escreve em `dist`.

As compilações Release e Diagnostics estão disponíveis por acionamento manual no GitHub Actions. O fluxo hospedado preserva os quatro jobs da baseline e usa o SHA do próprio repositório.

Os pacotes usam os nomes `Turismo7Converter.exe`, `Turismo7WheelProbe.exe`, `Turismo7WheelTest.exe` e `Turismo7Server.exe`. O empacotador mapeia os binários compilados para esses nomes e o launcher consegue ler instalações com os nomes anteriores. Os nomes técnicos usados pelo runtime, os formatos de configuração e os avisos de autoria continuam documentados nas respectivas fontes.

O fluxo Windows aplica os patches em [build-support/dependency-patches](../build-support/dependency-patches) sobre os submódulos fixados. Eles reproduzem as mudanças de entrada DirectInput e de liberação de blocos vazios do alocador Vulkan usadas na instalação validada. O manifesto do ZIP registra a revisão do repositório que contém esses patches.
