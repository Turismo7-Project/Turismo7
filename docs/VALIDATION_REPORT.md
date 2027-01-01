# Turismo7 2.1.0

FEAT-RT-306 · Versão `2.1.0` (`loader/Version.cs`), tag `v2.1.0`, pacote
`Turismo7-2.1.0-Windows-x64.zip`. Integração completa do upstream RyGT de
`c999da42fd85df9a67bc023c27913c65e142bd62` até
`2bf2ac8e75066add8ee6f7b8b539c3a13fcf4961` (292 commits, 352 arquivos), preservando a identidade
Turismo7. Notas de versão: [RELEASE-2.1.0.md](RELEASE-2.1.0.md).

| Verificação | Resultado |
| --- | --- |
| Conflitos e marcadores | 16 conflitos resolvidos manualmente; `git diff --check` limpo e nenhum marcador `<<<<<<<`/`>>>>>>>` na árvore. |
| Launcher | `loader\test-launcher.cmd` aprovado: 668 checagens unificadas, 4 de perfis embutidos, 480 de setup do GT7, saves/migração, logs e escala de renderização. `loader\build.cmd` gerou `Turismo7.exe`. |
| CI Python | `py -m unittest discover -s ci/tests -p 'test_*.py'`: 82 aprovados, 1 ignorado. |
| Identidade e procedência | `Turismo7.exe`, `assets/turismo7/`, `/rygt/`, `X-RyGT-*`, `RyGTServer`, `RYGT_*`/`SHADGT_*`/`SHARED_*` e tickets/autoria do upstream preservados; textos de produto dos novos arquivos do launcher adaptados para Turismo7. |

Pendente no CI do GitHub (`Turismo7 Windows x64`): compilação nativa de runtime/renderer/tools e
verificação do ZIP assinado por SHA-256. Pendente em jogo: GT7 1.71/1.73 (inclusive CUSA24767),
VR, >60 fps em corridas offline, rig e validação em GPU adicional. O relatório da candidata
1.0.0-rc.1 segue abaixo para referência histórica.

# Turismo7 1.0.0-rc.1

Candidata para Windows x64. Compilada em 13/12/2026 22:34 -03:00 com base na build RyGT #228.

- Revisão Turismo7 e do renderer `3d6d011a10ad8c1423af6303d38c80ebfff177eb`
- Revisão upstream `aa79a9a07a24e667ce5c024a38e0f6af8445551d`
- Plataforma Windows x64. Executável do launcher sem assinatura Authenticode.

## O que mudou

O launcher WinForms existente ganhou a identidade Turismo7, logomarca, ícone, nova paleta, metadados e página Sobre. O título das janelas e a indicação de build do renderer usam a nova identidade. O runtime, o conversor e o renderer foram compilados com as ferramentas fixadas pela base. O PR #343 de cache de pipelines AMD RDNA2 permanece no código. Arquivos por serial, formato de saves, variáveis de ambiente e nomes necessários à comunicação entre componentes seguem a revisão original. O atualizador remoto fica indisponível enquanto o repositório exigir autenticação sem um mecanismo de atualização próprio.

## Instalação e uso

Extraia o ZIP para uma pasta própria e execute `Turismo7.exe`. Escolha GT Sport (CUSA03220, versão 1.69) ou GT7 (CUSA24769, versão 1.71). Na página **Game**, selecione as pastas da sua cópia legal do jogo, da atualização quando separada, dos módulos de sistema e das fontes exigidas. Use **Set up** para converter e **Play** para executar. O ZIP contém os binários e recursos do Turismo7. Jogos, firmware, chaves, saves e caches pessoais ficam fora da distribuição.

## Validação concluída

| Verificação | Resultado |
| --- | --- |
| Procedência da baseline | Artefatos oficiais Windows, pacote e manifesto conferidos por SHA-256. Os 60 gitlinks recursivos conferem com a revisão fixada. |
| Compilação | Launcher, 139 bibliotecas do alvo Runtime, conversor, ferramenta de volantes, renderer Vulkan, plugin DLSS e ferramentas/servidor concluídos no mesmo commit. |
| Suítes do launcher | 443 verificações unificadas, 103 de configuração do GT7 e suítes de logs e escala de renderização aprovadas. |
| CI, conversor e câmera | CI Python com 63 aprovados e 1 ignorado. Controlador histórico com 20 aprovados. CTest do conversor e do plugin com 9 de 9. Câmera com 16 de 16. Workflows aprovados pelo actionlint e reconhecidos pelo GitHub. A candidata foi compilada localmente. |
| Suíte avulsa do renderer | 44 aprovados, 4 falharam e 14 não executaram. A mesma lista de resultados foi reproduzida na revisão RyGT #228. |
| Integridade e paridade | 223 arquivos no ZIP e 222 hashes internos conferidos após a extração. Os 175 binários correspondem ao inventário da base, com `Turismo7.exe` no lugar do launcher anterior. A logomarca original corresponde por SHA-256. |
| Inicialização do pacote | As telas inicial e Sobre abriram para GT Sport e GT7 a partir de uma pasta extraída, e o conversor passou no teste de versão. |
| GT7 1.71 na Radeon RX 5500 XT | Conversão concluída no pacote extraído. A janela Turismo7 - Gran Turismo 7 abriu e os logs confirmaram a inicialização do Vulkan, da swapchain e do cache AMD. O modo Mailbox solicitado caiu para FIFO nesta máquina. O teste terminou na inicialização, antes de uma corrida. |

## Validações ainda pendentes

Execução em uma instalação Windows limpa independente, paridade ponta a ponta do GT Sport, teste específico do cache de pipelines em RDNA2, NVIDIA RTX/DLSS e Intel Arc, além de rede, controles, volante, áudio e saves em uso prolongado. Os testes de estado do plugin não substituem a validação em uma GPU NVIDIA. A condição de candidata permanece até a validação dos caminhos essenciais.

## Licenças e código-fonte correspondente

O código principal e os avisos de autoria são distribuídos sob os termos originais. O ZIP de código-fonte contém a revisão Turismo7, os submódulos fixados, GTAdhocToolchain, shadNet, Qt 6.10.3 e FFmpeg 5.1.2. O código e as receitas dos componentes estão identificados em `SOURCE-MANIFEST.json` e `ci/runtime-toolchain.json`.

O `shadnet.exe` (SHA-256 `c20cf00f966f6dc42e1e025f448ffd480e66dfc09cbba37ae0ac9712e238bdd4`) e as 15 DLLs coincidem integralmente com o artefato Windows 12176963519 da execução 39233706675, no commit `6b12966c79102f7b3f749bce229e070f34e68ccd`. O componente shadNet tem termos GPL-2.0-or-later no upstream e utiliza o módulo Qt HTTP Server oferecido nos termos GPLv3. [Artefato shadNet](https://github.com/shadps4-emu/shadNet/actions/runs/39233706675/artifacts/12176963519) · [Licença do shadNet](https://github.com/shadps4-emu/shadNet/blob/6b12966c79102f7b3f749bce229e070f34e68ccd/LICENSES/GPL-2.0-or-later.txt) · [Licença do Qt HTTP Server](https://doc.qt.io/qt-6/qthttpserver-index.html#licenses-and-attributions)

Os checksums publicados identificam os ZIPs Windows e de código-fonte. O arquivo `Turismo7-BuildManifest.json` descreve as revisões, os componentes e as ferramentas da compilação.

## FEAT-RT-354 · Validação da prévia Windows x64 sobre 3.1.2

- Launcher aprovado em 1.002 verificações, quatro de perfis e 501 de preparação do GT7. Passaram também os testes de saves vinculados, migração, restauração, registros e escala de renderização.
- Renderizador aprovado em 136 testes de 17 executáveis e em dois testes adicionais de concorrência (async_mirror_pool e pending_labels).
- Shaders em Vulkan na Radeon RX 5500 XT. Na primeira execução, pk_add_f16_2 e pk_add_f16_5 receberam 0x3117 em vez de 0x3118. Após corrigir a representação de 1/(2π) em FP16, 181 dos 182 casos passaram na configuração padrão. O caso condicional HullsReadByAddressAlone passou com SHADGT_BINDLESS e SHADGT_JOINED_MAD ativos (6/6). JoinedPixelMath passou com SHADGT_RELAXED_FLOAT=0 e SHADGT_JOINED_PIXEL_MATH=1 (1/1).
- Semáforos aprovados em concorrência com 300 mil sinais, tempos limite e cancelamento. Vibração Fanatec e protocolo T300 aprovados em software.
- Compilação local com clang-cl 23.1.7 para o renderizador (CI 23.1.3). Testes nativos do runtime compilados separadamente porque faltam HostThreadLocalLibrary.cpp e GuestModuleFixture.cpp na árvore para a suíte completa.
- Sem execução de corrida completa, confirmação visual dos idiomas no jogo, medição de FPS, headset, RX 9070 XT, NVIDIA ou volantes físicos. Parte online fora do escopo.
