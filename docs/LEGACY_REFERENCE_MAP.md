# Mapa preliminar de origem

Antes dos relatórios, git grep -il rygt encontrou 375 arquivos e a busca por RyGT-Team encontrou 41. Contagem por arquivo não prova dependência.

| Local | Classificação e tratamento |
|---|---|
| loader/Updater.cs | Repositório da consulta trocado para Turismo7. RemoteAvailable continua falso. Comentário de leitura de metadados históricos |
| loader/Turismo7Launcher.cs e 3rdparty/patches/SDL2 | Autoria preservada |
| loader/UnifiedLauncherTests.cs, ci/tests | Dados históricos de teste e verificação de regressão |
| ci/github-registry, ci/rygt7, build-support/renderer.json | APIs, repositórios e assinatura de fluxos antigos. Não usar como pipeline do relançamento |
| renderer/.github/workflows | Referências de distribuição se o subdiretório for usado isoladamente |
| build-support/release-readme.txt e .gitlab-ci.yml | Instruções antigas de suporte e distribuição |

A classificação individual de símbolos, configurações, submódulos e binários está pendente.
