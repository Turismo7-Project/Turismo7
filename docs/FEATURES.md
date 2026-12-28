# Turismo7 — Feature guide / Guia de funcionalidades

## Turismo7 3.0.0

| Português (Brasil) | English |
| --- | --- |
| [Instalação, controles e saves](GUIA.md) | [Setup, controls and saves](GUIDE.md) |
| [Imagem e desempenho](DESEMPENHO.md) | [Picture and performance](PERFORMANCE.md) |
| [Compilação de shaders](SHADERS.pt-BR.md) | [Shader compilation](SHADERS.md) |
| [Criar uma sala ou entrar por convite](ONLINE.pt-BR.md) | [Host or join a room](ONLINE.md) |
| [Notas da versão](RELEASE-3.0.0.md) | [Release notes](RELEASE-3.0.0.md) |

## English

Turismo7 is a Windows x64 launcher and Vulkan runtime for a player-provided racing title. Created and developed by [ms-fastt](https://github.com/ms-fastt), it is maintained independently; credited upstream work and dependencies remain documented in [Authors](../AUTHORS.md) and the repository notices.

**01 / GARAGE — Prepare.** Download the [latest release](https://github.com/Turismo7-Project/Turismo7/releases/latest), verify the ZIP against its SHA-256, and follow the [quick start](../README.md#quick-start) to select your own supported files. The launcher prepares the installation, keeps per-game options and starts the runtime. Updates can back up saves and profiles; see the README before updating or rolling back.

**02 / COCKPIT — Tune.** Choose the Vulkan adapter, display, frame cap and graphics profile. Configure keyboard, controller or wheel and camera options. The shader cache reuses compiled work; optional precompilation moves some work to startup. Upscaling and frame generation depend on hardware, drivers and components; see [graphics compatibility](../README.md#amd-and-nvidia-compatibility) before enabling them.

**03 / DRIVE & TELEMETRY.** Launch locally, view trophies from supplied files and open folders for logs, shaders and exported photos. Online tools support invite-based sessions; joining depends on the host and connectivity. Compare the same scene and settings, record frame times as well as FPS, and distinguish cold from warm cache. See [performance](../README.md#performance); results are hardware- and workload-dependent.

**Responsible use.** Use only files you are entitled to use and follow applicable laws and rights holders' terms. Do not request or share game files, firmware, keys or credentials in the repository or community. Preserve license and attribution notices. Follow the [Code of Conduct](../CODE_OF_CONDUCT.md) and [contributing guide](../CONTRIBUTING.md); remove private information from logs before posting. These practices do not guarantee immunity from third-party sanctions.

## Português

Turismo7 é um launcher Windows x64 e runtime Vulkan para um jogo de corrida cujos arquivos são fornecidos pelo usuário. Criado e desenvolvido por [ms-fastt](https://github.com/ms-fastt), é mantido de forma independente; trabalhos upstream e dependências creditados permanecem documentados em [Autores](../AUTHORS.md) e nos avisos do repositório.

**01 / GARAGE — Preparar.** Baixe a [última versão](https://github.com/Turismo7-Project/Turismo7/releases/latest), confira o SHA-256 do ZIP e siga a [primeira partida](GUIA.md#primeira-partida) com seus próprios arquivos compatíveis. O launcher prepara a instalação, guarda opções por jogo e inicia o runtime. Atualizações podem fazer backup de saves e perfis; consulte o README antes de atualizar ou retornar à versão anterior.

**02 / COCKPIT — Ajustar.** Escolha o adaptador Vulkan, tela, limite de FPS e perfil gráfico. Configure teclado, controle ou volante e opções de câmera. O cache reutiliza shaders compilados; a pré-compilação opcional desloca parte do trabalho para a inicialização. Upscaling e geração de quadros dependem do hardware, driver e componentes; consulte [desempenho e qualidade](DESEMPENHO.md) antes de ativá-los.

**03 / DRIVE & TELEMETRY.** Inicie localmente, veja troféus dos arquivos fornecidos e abra pastas de logs, shaders e fotos exportadas. As ferramentas online permitem sessões por convite; a entrada depende do anfitrião e da conexão. Compare a mesma cena e configurações, registre tempos de quadro além do FPS e distinga cache frio de quente. Resultados dependem do hardware e da carga.

**Uso responsável.** Use apenas arquivos que você tem direito de usar e siga as leis e os termos dos titulares de direitos. Não solicite nem compartilhe arquivos de jogo, firmware, chaves ou credenciais no repositório ou na comunidade. Preserve licenças e créditos. Siga o [Código de Conduta](../CODE_OF_CONDUCT.md) e o [guia de contribuição](../CONTRIBUTING.md); remova dados privados dos logs antes de publicar. Essas práticas não garantem imunidade a sanções de terceiros.
