# Ensaio de migração 2.0.1 → 1.0.0

Procedimento pendente de validação. Não há ZIP 1.0.0 aprovado.

1. Feche launcher, jogo e servidor. Copie a pasta inteira da 2.0.1 e os dados externos configurados para destino reservado. Compare arquivos, tamanhos e SHA-256. Interrompa se houver divergências.
2. Valide a origem e o SHA-256 do novo ZIP. Extraia em outra pasta vazia. Confira versão, commit aprovado e geração turismo7-relaunch no manifesto. Nunca instale sobre a única cópia existente.
3. Teste a primeira execução limpa. Com os processos fechados, use cópias dos perfis, saves e configurações por número de série. Não copie executáveis, DLLs, filas de atualização ou caches antigos. Confira caminhos externos antes de jogar para evitar gravação na base.
4. Compare idioma, peso, controles, áudio, vídeo e progresso. Reinicie duas vezes. Repita o ensaio em outra pasta a partir do mesmo backup. Se houver perda ou incompatibilidade, interrompa e siga [recuperação](ROLLBACK_GUIDE.md).

O cliente 2.0.1 não conhece a nova geração. A transição inicial é manual. O novo cliente verifica geração e versão no fluxo de ZIP, sem exceção global para downgrade. Reversão por transação é um fluxo separado.

## Transferência de dados com PowerShell 7

FEAT-RT-301. Use somente o pacote obtido de fonte confiável após conferir o SHA-256 externo. O script verifica a identidade do launcher antigo e a consistência do novo com seu manifesto, sem autenticar o publicador. Feche o programa e reserve três pastas distintas, em disco local privado, sem links e com espaço livre. Faça uma cópia integral anterior ao ensaio, inclusive de dados externos. Antes do primeiro uso da pasta nova, execute a partir dela:

```powershell
pwsh -NoProfile -File .\tools\Migrate-Turismo7.ps1 -Original 'C:\Jogos\Turismo7-2.0.1' -Candidate 'C:\Jogos\Turismo7-1.0.0' -Backup 'D:\Backup\Turismo7-perfis'
```

Os caminhos são exemplos. O script preserva nomes de INIs, perfis, dados das contas, saves e configurações de entrada e de jogo. Copia primeiro para backup, verifica SHA-256 e depois copia para o destino. Arquivos idênticos são reaproveitados. Divergências interrompem a operação. Se uma gravação falhar, preserve as pastas, confira os arquivos parciais e use uma nova pasta de destino e backup se necessário. Mantenha o backup privado pois pode conter dados de conta. Revise caminhos absolutos e dados externos separadamente. Não execute o programa se o script falhar.

## Recuperação de gravação interrompida

FIX-RT-303 grava cada arquivo em um temporário exclusivo na mesma pasta, solicita gravação em disco e confere SHA-256 antes de mover para o nome definitivo sem sobrescrever. A operação é por arquivo. Uma interrupção pode deixar arquivos já concluídos e temporários. Preserve a origem e o backup, identifique a causa da interrupção e repita o comando com os mesmos caminhos se não houver alterações nos dados. Uma divergência requer inspeção antes de prosseguir. O atualizador ZIP também confere os backups de dados do jogador antes de trocar os arquivos de programa.
