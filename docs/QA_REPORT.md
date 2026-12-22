# Evidências de testes

Debian 13 x64, GCC 14.2, CMake 3.31.6, Ninja e PowerShell 7.4.13. Logs locais em /workspace/Turismo7-backup.

| Escopo | Comando | Aprovados | Falhas | Ignorados |
|---|---|---:|---:|---:|
| Base sem PowerShell | python3 -B -m unittest discover -s ci/tests | 57 | 0 | 7 |
| Revisão com PowerShell | python3 -B -m unittest discover -s ci/tests -v | 67 | 0 | 0 |
| Política C# isolada | pwsh -NoProfile -File ci/test-update-policy.ps1 | 8 | 0 | 0 |
| CLI Linux | ctest --test-dir build/linux-release-cli --output-on-failure --no-tests=error | 9 | 0 | 0 |

A primeira revisão falhou na ordem do changelog. A seção foi reposicionada e os três testes de versão passaram. O PowerShell inicialmente falhou ao criar o cache em HOME somente leitura. Reexecução com HOME gravável passou. Evidências em after.log, retest.log, final.log e build.log. Os testes de empacotamento usam fixtures. Add-Type compilou Version.cs, sem Windows Forms. Não foram executados os testes completos do launcher, instalação, assinatura, migração, atualização de arquivos reais, controle, sessões online ou renderização.

## Reteste com rede restrita

Em um worktree novo, bash ci/offline-tests.sh instalou filtro seccomp nos processos de teste e nos descendentes. A sondagem confirmou negação de sockets IPv4 e IPv6 TCP e UDP. Passaram 67 testes Python, 8 casos C# e 9 CTest, sem falhas. A segunda execução após adicionar a migração gerou converter-tests.xml. Nenhum desses resultados é do runner Windows.

O teste python3 ci/check_migration.py com o ZIP oficial 2.0.1 cobriu pastas sobrepostas, conflito no destino, primeira cópia, repetição e backup corrompido. Os cinco cenários passaram tanto com destino sintético como com o launcher compilado localmente e manifesto de teste. Os arquivos de perfil e save eram dados de teste. Nenhum executável Windows foi iniciado. Para repetir contra um pacote novo, passe a pasta extraída como segundo argumento. O teste usa um diretório temporário.

## FIX-RT-302

O comando python3 -B -m unittest discover -s ci/tests -v, sob o filtro de rede IP, passou em 73 testes sem falhas ou omissões. Seis testes novos validam a preparação do rascunho com arquivos de teste, incluindo substituição do launcher e divergência entre manifestos. A criação de um rascunho real não foi executada. Log local em /workspace/Turismo7-backup/draft-check.log.

## FIX-RT-303 — Falha de gravação e retomada

Na revisão 8c55e279b, o worktree isolado passou em 73 testes Python, 8 verificações de versão, 9 CTest e nas verificações de hash, escopo e colisão do backup C#. O comando bash ci/offline-tests.sh compilou e exercitou os métodos de backup extraídos de ZipUpdater.cs, sem carregar a interface Windows. O primeiro ensaio do novo teste teve erro de sintaxe PowerShell, corrigido antes da repetição. Log local em /workspace/Turismo7-backup/rt303/retest.log.

O comando python3 ci/check_migration.py com o ZIP 2.0.1 e a pasta local rt303 passou nos 10 cenários. Foram verificados caminhos sobrepostos, mesma origem e destino, destino igual ao backup, executável inesperado entre os saves, conflito de conteúdo, falha por diretório obstruído, cópia após desobstrução, repetição idempotente, destino incompleto e backup corrompido. O launcher 1.0.0 foi compilado com Roslyn. O manifesto de destino e os dados de jogador eram de teste. Não houve inicialização do jogo ou simulação de queda de energia.
