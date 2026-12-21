# Continuidade do Turismo7

FEAT-RT-270 · [Turismo7 2.0.0](RELEASE-2.0.0.md) — Launcher redesign / Launcher renovado. Online experimental.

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
