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

## Varredura de arquivos preservados

A busca por rygt e rygt-team/ em bytes ASCII e UTF-16LE, sem diferenciar caixa, encontrou respectivamente 381 e 37 entradas no review.zip de 6be8ba775, incluindo dependências, documentação e binários. No ZIP Windows 2.0.1 foram 44 e 3. As três ocorrências de rygt-team/ estão em AUTHORS.md, THIRD_PARTY_NOTICES.md e Turismo7.exe. No launcher novo, strings -el mostra as rotas GitHub de Turismo7-Project/Turismo7, copyright legado e convite em 127.0.0.1. O cliente remoto continua desativado. Não confundir os resultados da busca com prova de ausência de tráfego.
