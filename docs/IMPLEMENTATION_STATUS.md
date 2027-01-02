# Continuidade do Turismo7

## FIX-RT-317 · Idiomas e identidade visual (26/12/2026)

Base local 2.1.1-rc.10, descendente de v2.1.0. A [última publicação estável do RyGT](https://github.com/RyGT-Team/RyGT/releases/tag/rygt-2026-12-24)
corresponde à integração já presente em v2.1.0 (main em 2bf2ac8e7). A comparação com
[development](https://github.com/RyGT-Team/RyGT/compare/2bf2ac8e75066add8ee6f7b8b539c3a13fcf4961...ee9531a85df1275b64bff465f433aea0346e6529)
mostrou 57 commits adicionais. Eles ficaram fora desta correção.

O inicializador reconstrói as abas ao trocar de idioma e acompanha alterações de texto
e controles adicionados após a abertura. O teste em UnifiedLauncherTests verifica as
12 abas de GT7 nos dois idiomas. A identificação de exibição foi ajustada em SimHub,
AMD, SDL, Vulkan e no título das notas. Nomes técnicos de arquivos e variáveis,
identificadores de protocolo e créditos foram mantidos para compatibilidade.

## Turismo7 2.1.0 — Integração upstream 24/12/2026 (branch `upstream-sync-2026-12-24`)

FEAT-RT-306 · Preparação da versão `2.1.0` (`loader/Version.cs`, tag `v2.1.0`), com notas em
[RELEASE-2.1.0.md](RELEASE-2.1.0.md) e procedência em [VALIDATION_REPORT.md](VALIDATION_REPORT.md).
Integração local de todo o RyGT até 24/12/2026, sem publicação nem push. Base de comparação:
`c999da42fd85df9a67bc023c27913c65e142bd62` (16/12/2026, registrada em
[UPSTREAM_INTEGRATION.md](UPSTREAM_INTEGRATION.md)); alvo: `2bf2ac8e75066add8ee6f7b8b539c3a13fcf4961`
(`main`, 24/12/2026, inclui `development` `92e3fb93d`), 292 commits e 352 arquivos alterados.
A fusão usa um merge `--no-ff` com um graft temporário apenas para o cálculo de 3 vias; o graft é
removido depois do commit, de modo que o histórico não inventa ancestralidade comum.

Preservam-se a identidade Turismo7, `Turismo7.exe`, os recursos em `assets/turismo7/`, as rotas `/rygt/`,
os cabeçalhos `X-RyGT-*`, `RyGTServer` em `/rygt/status`, os nomes de configuração, as variáveis
`RYGT_*`, `SHADGT_*` e `SHARED_*`, os identificadores técnicos legados e a autoria/tickets do upstream.
Os arquivos novos do launcher (`GT7Auto173.cs`, `Gt7SaveManager.cs`, `Gt7SaveLocation.cs`,
`Gt7SaveUi.cs`, `RigPrograms.cs`) passaram para `namespace Turismo7` para se unirem às classes parciais
locais, mantendo os nomes de arquivo, switches e símbolos de compatibilidade. Conflitos de marketing e
documentação foram resolvidos em favor do Turismo7, incorporando o suporte a GT7 1.71/1.73, edição
europeia CUSA24767, VR, >60 fps em corridas e novos recursos gráficos/de rig.

Verificações locais nesta branch: `loader\test-launcher.cmd` (668 checagens unificadas, 4 de perfis,
480 de setup do GT7, logs e escala de renderização), `loader\build.cmd` (`Turismo7.exe`),
82 testes Python de CI (1 ignorado) e ausência de marcadores de conflito. A compilação completa do
runtime/renderer e a validação em jogo com GT7 1.73 e hardwares adicionais permanecem pendentes.

FEAT-RT-270 · [Turismo7 2.0.0](RELEASE-2.0.0.md) - Launcher redesign / Launcher renovado. Online experimental.

<!-- FEAT-RT-195 -->
O repositório oficial é [Turismo7-Project/Turismo7](https://github.com/Turismo7-Project/Turismo7). Para atualizar uma cópia existente, execute `git remote set-url origin https://github.com/Turismo7-Project/Turismo7.git`. Preserve o remoto de leitura `upstream`.

A primeira candidata está registrada na [tag v1.0.0-rc.1](https://github.com/Turismo7-Project/Turismo7/tree/v1.0.0-rc.1). A tag aponta para o commit compilado `3d6d011a10ad8c1423af6303d38c80ebfff177eb`. A referência `upstream-baseline-228` aponta para `aa79a9a07a24e667ce5c024a38e0f6af8445551d`. Os remotos são `origin` para Turismo7 e `upstream` como referência de leitura.

## Artefatos e verificação

- `Turismo7-1.0.0-rc.1-Windows-x64.zip` com 223 arquivos e SHA-256 `07907c2afaf8ff70c50aacb6c5d39549b3c7ca87918811ff5e25970d50f7185f`.
- `Turismo7-1.0.0-rc.1-Source.zip` com o código-fonte correspondente, submódulos e fontes externas e SHA-256 `88b29ef718a4b565fd60b31411c4948876d2691aac38e6b37a8a24fd9e6b241a`.
- Checksums, manifesto e relatório de validação anexados. O GitHub confirmou os hashes dos assets publicados.
- O pacote foi extraído em uma pasta isolada e usado para converter e iniciar GT7 1.71 com Vulkan numa Radeon RX 5500 XT. As diferenças e limitações estão em [VALIDATION_REPORT.md](VALIDATION_REPORT.md).

## Turismo7 1.1.2

Integra as mudanças oficiais da [build #236 do RyGT](https://github.com/RyGT-Team/RyGT/actions/runs/49931572398), a correção de entrada em salas online e a correção de inicialização do launcher com servidor salvo. Consulte as [notas da versão](RELEASE-1.1.2.md).

## Turismo7 1.1.1

Atualização por ZIP com verificação, backup de saves e perfis e restauração da versão anterior. O usuário validou os dois fluxos. Consulte as [notas da versão](RELEASE-1.1.1.md).

## Turismo7 1.1

A versão 1.1 integra as três correções oficiais da [build #232 do RyGT](https://github.com/RyGT-Team/RyGT/actions/runs/49852070940). As transições em 2560 × 1080 foram conferidas pelo usuário na RX 5500 XT com seu perfil habitual. As [notas da versão](RELEASE-1.1.md) descrevem as correções e o alcance da validação.

## Histórico da candidata 1.0.1

A branch `main` agora abre diretamente no GT7 e oferece apenas o GT7 no RecompLauncher. A compatibilidade técnica do GT Sport, incluindo o comando explícito e a cobertura de backup dos saves no manifesto, continua disponível.

A integração local do [RyGT #229](https://github.com/RyGT-Team/RyGT/actions/runs/49440499599), revisão `e7799f6a7fdaf766a52d39379d9ff2171a62c571`, reúne o HDR híbrido da [PR #338](https://github.com/RyGT-Team/RyGT/pull/338) e a correção `FIX-GT7-269` de Sergey Samsonov. A cópia de testes fica em `.git/gt7-rygt229-runtime`. A validação visual inclui abertura, menus, garagem, carregamento e HUD em 2560 × 1080, com HDR ligado e desligado quando a tela suportar os dois modos.

Os arquivos da candidata 1.0.1 estão descritos em [Notas da versão](RELEASE-1.0.1.md). Os patches de SDL2 e VMA que acompanham essa integração estão versionados e são aplicados sobre os gitlinks fixados durante a compilação Windows.

Repetir as medições na mesma pista, carro, resolução e perfil gráfico antes de comparar mudanças no renderer. A lista de validação inclui um Windows limpo, sessão online completa, uma medição pareada em ultrawide e a ampliação do teste de hardware para NVIDIA e Intel. O launcher atualiza pelo ZIP local.

## FEAT-RT-354 · Prévia local sobre 3.1.2

Integração seletiva do RyGT documentada em [INTEGRATION-354.md](INTEGRATION-354.md). Inclui as correções de cache e filas de shaders, gravação opcional de comandos em NVIDIA, semáforos, idiomas do GT7 americano 1.73, controles e diagnósticos locais. A constante inversa de 2π nas operações FP16 empacotadas é arredondada para 0x3118 antes da operação. Mantidos os perfis anteriores e a versão interna. A parte online ficou fora da integração.

## FEAT-RT-365 · 3.1.6-alpha.1

Prévia local e limitações em [RELEASE-3.1.6-alpha.1.md](RELEASE-3.1.6-alpha.1.md). Base 3.1.5. VR experimental, sem mudanças nos componentes online.

## FEAT-RT-366 · Turismo7 3.1.6

[Notas da versão](RELEASE-3.1.6.md). A recomendação considera até três relatórios recentes com pelo menos 600 quadros válidos em corrida, mesma GPU e resolução, sem sinal de demonstração, fora do VR e com saída normal. Precisa de ao menos duas sessões. O FPS é usado só para tornar a sugestão mais conservadora. Não há aplicação sem confirmação. O envio antecipado ou em lotes maiores requer Vulkan Padrão em monitor. A configuração avançada explícita prevalece.

As verificações locais incluem 589 verificações gráficas, 506 verificações de configuração, quatro perfis, 82 testes de integração e empacotamento, comparação de 18.000 históricos do overlay e teste da migração e persistência Vulkan. O teste do GT7 1.73 em instalação isolada cobre a inicialização e a tela de calibração. A separação de replay foi testada com amostras sintéticas. Sem validação física em headset, corrida na chuva, outras GPUs ou GT7 1.71. Sem alegação de ganho de FPS. Vegetação independente, controle de frequência dos retrovisores e alterações adicionais nas cascatas de sombras continuam em avaliação. A referência de desenvolvimento do RyGT permaneceu em d681b1561c4768a3b8b5bade41e60f5933d9a9ee. Componentes online preservados.
