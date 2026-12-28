# Turismo7 3.0.0 · Documentação / Documentation

[Português](GUIA.md) · [English](GUIDE.md) · [Downloads](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.0.0)

| Português (Brasil) | English |
| --- | --- |
| [Instalação, controles e saves](GUIA.md) | [Setup, controls and saves](GUIDE.md) |
| [Imagem e desempenho](DESEMPENHO.md) | [Picture and performance](PERFORMANCE.md) |
| [Compilação de shaders](SHADERS.pt-BR.md) | [Shader compilation](SHADERS.md) |
| [Criar uma sala ou entrar por convite](ONLINE.pt-BR.md) | [Host or join a room](ONLINE.md) |
| [Notas da versão](RELEASE-3.0.0.md) | [Release notes](RELEASE-3.0.0.md) |

[Funcionalidades / Features](FEATURES.md) · [F4 / Camera Manager](user/CAMERA_MANAGER.md) · [Compilação / Build](BUILDING.md) · [Identidade](IDENTIDADE.md) · [Integração](UPSTREAM_INTEGRATION.md) · [Contributing](../CONTRIBUTING.md)

## Arquivo técnico / Technical archive

Referências da base e ferramentas de desenvolvimento. Para jogar GT7, use os guias acima.

Base runtime and development references. For GT7 gameplay, use the guides above.

* [Building](user/BUILDING.md) - dependencies, presets and build targets.
* [Usage](user/USAGE.md) - CLI reference, options and the JSON report.
* [Input mapping](user/INPUT_MAPPING.md) - controller, keyboard and mouse
  configuration for ported games.
* [Compatibility](user/COMPATIBILITY.md) - tested games.
* [Ponte de rede experimental](user/RYTNET.md) — módulo legado do conversor.
* [Porting pipeline](dev/PORTING_PIPELINE.md) - what the relinker does to an
  executable, step by step.
* [Instruction lowering](dev/INSTRUCTION_LOWERING.md) - how AMD-only
  instructions are lowered for Intel hosts, including the SHA extension
  suite and its verification suite.
* [GPU support](dev/GPU_SUPPORT.md) - vendor matrix, device selection and
  vendor awareness.
* [Histórico do CI upstream](dev/CI.md) — workflow anterior e pacotes da base.
* [Conventions](dev/CONVENTIONS.md) - code style rules.
* [Technical debt](dev/TechnicalDebt.md) - known gaps and silent stubs.
