# Tarefas por evidência

- [x] Verificar base, seis arquivos e restauração do histórico Git.
- [x] Compilar CLI Linux e testar política C# e scripts de pacote.
- [x] Abrir PR em rascunho.
- [ ] P0 — Obter execução de Actions Windows x64 e confirmar build completo e testes do launcher.
- [ ] P0 — Validar instalação, migração e rollback em cópia real da 2.0.1 com Vulkan e arquivos próprios.
- [ ] P0 — Validar dependências e execução sob bloqueio seletivo, incluindo ferramentas legadas.
- [ ] P1 — Concluir licenças, análise de segredos, dependências transitivas, assinatura e comparação de desempenho.
- [ ] Gerar fontes correspondentes, ZIP, hashes e relatório do commit aprovado. Preservar e testar recuperação das demais releases antes de qualquer pedido de exclusão.

## Nova rodada

- [x] Conferir os 48 arquivos distribuídos e 1.828 hashes internos dos oito pacotes Windows.
- [x] Repetir o build parcial Linux com IP bloqueado e compilar o launcher em C# 5.
- [x] Testar conflitos, repetição e backup inválido na transferência de dados.
- [ ] Confirmar alocação de runner e resultado das execuções. Acesso ao dispatch recuperado.
- [ ] Transferir o backup para armazenamento durável autorizado antes de qualquer limpeza.

DIAG-RT-304 — 22/12/2026. Windows x64 local 9eab02a8, 4 componentes Release compilados, 245 hashes verificados, 16 testes de migração com dados sintéticos aprovados. Ver docs/WINDOWS_VALIDATION_100.md. Não publicado. Falta validar jogo, rede e rollback integral.

FIX-RT-305 — Ensaio de reparo e rollback aprovado em cópia isolada. Ver docs/WINDOWS_VALIDATION_100.md para os limites, falhas de shader e troféus e verificações pendentes. Manter o PR em rascunho até a validação final.
