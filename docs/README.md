# Documentação do Turismo7

**PREPARE / TUNE / DRIVE** — escolha seu próximo passo.<br>**01 / GARAGE** — prepare a instalação e inicie: [Manual de pista](GUIA.md).<br>**02 / COCKPIT** — ajuste tela, gráficos e controles: [Manual de pista](GUIA.md) · [Funcionalidades](../README.pt-BR.md#funcionalidades).<br>**03 / TELEMETRY** — compare desempenho e imagem: [Desempenho e qualidade](DESEMPENHO.md).

**Projeto e contribuição**<br>[Início em português](../README.pt-BR.md) · [English](../README.md) · [Última release](https://github.com/Turismo7-Project/Turismo7/releases/latest)<br>[Compilar e empacotar](BUILDING.md) · [Notas  históricas da  versão 1.1.2](RELEASE-1.1.2.md) · [Integração com o upstream](UPSTREAM_INTEGRATION.md) · [Contribuição](../CONTRIBUTING.md)

[Identidade Turismo7](IDENTIDADE.md) — rota, paleta, composição e voz.

## Referência técnica da base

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
