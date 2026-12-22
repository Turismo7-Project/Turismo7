# Decisões de engenharia

- FEAT-RT-297 — O reinício numérico exige uma geração explícita. A instalação inicial será lado a lado porque o executável antigo não interpreta o marcador. Reparos na mesma versão continuam possíveis.
- FIX-RT-298 — O fluxo de distribuição original verificava se o repositório era privado. O repositório é público. O fluxo agora restringe repositório, tag, geração e modo rascunho.
- Os scripts antigos de registro continuam sob auditoria. Excluí-los sem mapear consumidores poderia quebrar funções. Não há aprovação de independência.
