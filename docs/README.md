# Documentação do Turismo7

- [Manual de pista](GUIA.md) — instalação, ultrawide, controles, atualização e diagnóstico.
- [Desempenho e qualidade](DESEMPENHO.md) — cache, tempo de quadro, VRAM e resultados na RX 5500 XT.
- [Compilar e empacotar](BUILDING.md) — ferramentas fixadas e reprodução da revisão.
- [Notas da versão](RELEASE-1.1.2.md) — mudanças e alcance da validação.
- [Integração com o upstream](UPSTREAM_INTEGRATION.md) — como trazer novas correções e manter a compatibilidade.

## Referência técnica da base

* [Building](user/BUILDING.md) - dependencies, presets and build targets.
* [Usage](user/USAGE.md) - CLI reference, options and the JSON report.
* [Input mapping](user/INPUT_MAPPING.md) - controller, keyboard and mouse
  configuration for ported games.
* [GT7 with a sim rig](user/RIG.md) - belt tensioner, haptic seat, wind, ActivePedal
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
