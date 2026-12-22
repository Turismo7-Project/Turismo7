# Evidências de testes

Debian 13 x64, GCC 14.2, CMake 3.31.6, Ninja e PowerShell 7.4.13. Logs locais em /workspace/Turismo7-backup.

| Escopo | Comando | Aprovados | Falhas | Ignorados |
|---|---|---:|---:|---:|
| Base sem PowerShell | python3 -B -m unittest discover -s ci/tests | 57 | 0 | 7 |
| Revisão com PowerShell | python3 -B -m unittest discover -s ci/tests -v | 67 | 0 | 0 |
| Política C# isolada | pwsh -NoProfile -File ci/test-update-policy.ps1 | 8 | 0 | 0 |
| CLI Linux | ctest --test-dir build/linux-release-cli --output-on-failure --no-tests=error | 9 | 0 | 0 |

A primeira revisão falhou na ordem do changelog. A seção foi reposicionada e os três testes de versão passaram. O PowerShell inicialmente falhou ao criar o cache em HOME somente leitura. Reexecução com HOME gravável passou. Evidências em after.log, retest.log, final.log e build.log. Os testes de empacotamento usam fixtures. Add-Type compilou Version.cs, sem Windows Forms. Não foram executados os testes completos do launcher, instalação, assinatura, migração, atualização de arquivos reais, controle, sessões online ou renderização.
