# Turismo7 2.1.0

## English

Turismo7 2.1.0 integrates all upstream RyGT work through 24 December 2026 (`c999da42..2bf2ac8e`,
292 commits), keeping the Turismo7 identity, configuration names and compatibility identifiers.

**What's new**

- **Gran Turismo 7 update 1.73 and the European release.** One launcher sets up and starts GT7
  (US CUSA24769 or Europe CUSA24767, update 1.71 or 1.73), including 1.73 save creation,
  import and migration from another installation, with backups and rollback.
- **Higher race frame rates (experimental).** Offline races offer 90, 120, 144 and 240 fps in
  addition to 60 (`SHADGT_RACE_RATE`); above 60 the race is worked out anew for every picture,
  so it requires a fast processor.
- **More graphics options (experimental).** Adjustable shadow range and resolution, spectator
  removal, sharper GT7 rendering, and full-width 21:9 menus, garage, loading screens, race
  interface and HUD.
- **Rig page.** Send the car's data to SimHub (fans, bass shakers, dashboards) and Simucube Tuner
  (ActivePedal effects), and switch Qubic Manager and Sensit Cockpit to GT7 when the game starts.
  Every switch is off by default; configure them under **Settings → Rig**.
- **VR support (in development)** and upstream renderer, runtime, performance and stability fixes.
- Upstream authors, ticket IDs and licences are preserved in [AUTHORS.md](../AUTHORS.md),
  [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md), [CHANGELOG.md](../CHANGELOG.md) and
  [loader/CHANGELOG.md](../loader/CHANGELOG.md).

**Update safely.** Close the game and server. Back up your installation, profiles and the entire
`user/accounts` folder, then use the launcher's ZIP updater with the Windows x64 archive and
`Turismo7-SHA256.txt` from this release, or extract the ZIP into a separate writable folder.
Keep your previous copy for rollback. You supply your own legally obtained game files and PS4
firmware modules and fonts.

Experimental options and VR are still in development; start with optional features off and test
one option at a time. Offline GT7 1.71/1.73 and launcher/setup checks passed locally, while
in-game validation of 1.73, VR, >60 fps, rig devices and additional GPUs is still pending.

## Português brasileiro

O Turismo7 2.1.0 integra todo o trabalho do upstream RyGT até 24 de dezembro de 2026
(`c999da42..2bf2ac8e`, 292 commits), preservando a identidade Turismo7, os nomes de configuração
e os identificadores de compatibilidade.

**Novidades**

- **Gran Turismo 7 atualização 1.73 e edição europeia.** Um único launcher prepara e inicia o GT7
  (EUA CUSA24769 ou Europa CUSA24767, atualização 1.71 ou 1.73), incluindo criação, importação e
  migração de saves da 1.73 a partir de outra instalação, com backups e reversão.
- **Taxa de quadros mais alta nas corridas (experimental).** Corridas offline oferecem 90, 120,
  144 e 240 fps além de 60 (`SHADGT_RACE_RATE`); acima de 60 a corrida é recalculada a cada imagem,
  exigindo um processador rápido.
- **Mais opções gráficas (experimental).** Alcance e resolução de sombras ajustáveis, remoção de
  espectadores, renderização mais nítida do GT7 e interface/HUD em largura total em 21:9 nos
  menus, garagem, carregamento e corridas.
- **Página Rig.** Envia os dados do carro ao SimHub (ventiladores, shakers, dashboards) e ao
  Simucube Tuner (efeitos do ActivePedal), e alterna Qubic Manager e Sensit Cockpit para o GT7 ao
  iniciar o jogo. Todas as opções começam desligadas; configure em **Configurações → Rig**.
- **Suporte a VR (em desenvolvimento)** e correções de renderização, runtime, desempenho e
  estabilidade do upstream.
- Autoria, IDs de ticket e licenças do upstream permanecem em [AUTHORS.md](../AUTHORS.md),
  [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md), [CHANGELOG.md](../CHANGELOG.md) e
  [loader/CHANGELOG.md](../loader/CHANGELOG.md).

**Atualização segura.** Feche o jogo e o servidor. Faça uma cópia da instalação, dos perfis e de
toda a pasta `user/accounts`; depois use o atualizador por ZIP do launcher com o arquivo Windows x64
e o `Turismo7-SHA256.txt` desta versão, ou extraia o ZIP em uma pasta separada com permissão de
escrita. Guarde a cópia anterior para voltar de versão. Os arquivos do jogo, módulos de firmware e
fontes do PS4 ficam por sua conta.

As opções experimentais e a VR ainda estão em desenvolvimento; comece com os recursos opcionais
desligados e teste uma opção por vez. Os testes locais do launcher e da preparação do GT7 1.71/1.73
passaram; a validação em jogo da 1.73, VR, >60 fps, equipamentos de rig e GPUs adicionais segue
pendente.
