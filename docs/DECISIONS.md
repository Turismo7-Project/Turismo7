# Decisões de engenharia

- FEAT-RT-297 — O reinício numérico exige uma geração explícita. A instalação inicial será lado a lado porque o executável antigo não interpreta o marcador. Reparos na mesma versão continuam possíveis.
- FIX-RT-298 — O fluxo de distribuição original verificava se o repositório era privado. O repositório é público. O fluxo agora restringe repositório, tag, geração e modo rascunho.
- Os scripts antigos de registro continuam sob auditoria. Excluí-los sem mapear consumidores poderia quebrar funções. Não há aprovação de independência.

DIAG-RT-304 — 22/12/2026. Windows x64 local 9eab02a8, 4 componentes Release compilados, 245 hashes verificados, 16 testes de migração com dados sintéticos aprovados. Ver docs/WINDOWS_VALIDATION_100.md. Não publicado. Falta validar jogo, rede e rollback integral.

FIX-RT-305 — Ensaio de reparo e rollback aprovado em cópia isolada. Ver docs/WINDOWS_VALIDATION_100.md para os limites, falhas de shader e troféus e verificações pendentes. Manter o PR em rascunho até a validação final.
