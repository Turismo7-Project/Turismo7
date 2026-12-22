# Ensaio de migração 2.0.1 → 1.0.0

Procedimento pendente de validação. Não há ZIP 1.0.0 aprovado.

1. Feche launcher, jogo e servidor. Copie a pasta inteira da 2.0.1 e os dados externos configurados para destino reservado. Compare arquivos, tamanhos e SHA-256. Interrompa se houver divergências.
2. Valide a origem e o SHA-256 do novo ZIP. Extraia em outra pasta vazia. Confira versão, commit aprovado e geração turismo7-relaunch no manifesto. Nunca instale sobre a única cópia existente.
3. Teste a primeira execução limpa. Com os processos fechados, use cópias dos perfis, saves e configurações por número de série. Não copie executáveis, DLLs, filas de atualização ou caches antigos. Confira caminhos externos antes de jogar para evitar gravação na base.
4. Compare idioma, peso, controles, áudio, vídeo e progresso. Reinicie duas vezes. Repita o ensaio em outra pasta a partir do mesmo backup. Se houver perda ou incompatibilidade, interrompa e siga [recuperação](ROLLBACK_GUIDE.md).

O cliente 2.0.1 não conhece a nova geração. A transição inicial é manual. O novo cliente verifica geração e versão no fluxo de ZIP, sem exceção global para downgrade. Reversão por transação é um fluxo separado.
