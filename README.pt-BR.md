<p align="center"><img src="assets/turismo7/wordmark.png" alt="Turismo7" width="540"></p>

# Turismo7 3.1.6

[Português](README.pt-BR.md) · [English](README.md) · [Español](README.es-ES.md) · [Docs](docs/README.md) · [3.1.6](docs/RELEASE-3.1.6.md)

![Turismo7 · Launcher](assets/turismo7/launcher-3.1.0.png)

[Instalação e saves](docs/GUIA.md) · [Imagem e desempenho](docs/DESEMPENHO.md) · [Shaders](docs/SHADERS.pt-BR.md) · [Online experimental](docs/ONLINE.pt-BR.md)

**Launcher e runtime Vulkan para Windows x64, com arquivos do jogo fornecidos pelo jogador.** Prepare a instalação, ajuste como ela roda e inicie pelo mesmo lugar.

**Graphics+** reúne os controles de imagem e desempenho em uma aba Gráficos simplificada. Comece com **Equilibrado** e use **Personalizado** para ajustar cada efeito.

**PREPARE / TUNE / DRIVE** — Sua configuração. Sua linha.

Criado e desenvolvido por [ms-fastt](https://github.com/ms-fastt), Turismo7 é mantido de forma independente. Trabalhos upstream e dependências permanecem creditados em [AUTHORS.md](AUTHORS.md) e nos avisos do repositório.

[YouTube — Turismo7 Project](https://www.youtube.com/@Turismo7Project) · [Discord — Turismo7 Project](https://discord.gg/NHk2HPk5xw) · [Guia de funcionalidades / Feature guide](docs/FEATURES.md)

[Última release](https://github.com/Turismo7-Project/Turismo7/releases/latest) · [English](README.md) · [Índice da documentação](docs/README.md)

## Sua rota pelo Turismo7

**01 / GARAGE** · [Prepare e inicie](#primeira-partida). Verifique o download e prepare seus próprios arquivos compatíveis.

**02 / COCKPIT** · [Conheça as funcionalidades](#funcionalidades) e a [compatibilidade gráfica](#compatibilidade-com-amd-e-nvidia). Ajuste tela, renderização e controles ao seu hardware.

**03 / TELEMETRY** · [Meça o desempenho](#desempenho). Compare a mesma cena, diferencie cache frio e aquecido e observe a consistência dos quadros e a qualidade da imagem.

**Aprofunde:** [Manual de pista](docs/GUIA.md) · [Desempenho e qualidade](docs/DESEMPENHO.md) · [Contribuição](CONTRIBUTING.md)

<!-- FEAT-RT-194 -->
## Downloads para Windows x64

**3.1.6 · Estável** · [Windows x64](https://github.com/Turismo7-Project/Turismo7/releases/download/v3.1.6/Turismo7-3.1.6-Windows-x64.zip) · [SHA-256](https://github.com/Turismo7-Project/Turismo7/releases/download/v3.1.6/Turismo7-SHA256.txt) · [Notas da versão](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.1.6)

**Online experimental.** Não há relay público incluído. A partida entre redes diferentes ainda precisa de validação. [Guia do online](docs/ONLINE.pt-BR.md)

Um único ZIP inclui os modos solo, anfitrião e convidado. Confira o SHA-256, faça backup dos saves e extraia em uma pasta nova. O jogo não está incluído.

## Novidades do Turismo7 3.1.6

Personalize o **Overlay T7** e use Ctrl + F8 para ocultar ou mostrar a faixa. Ctrl + F busca ajustes em Tela e Gráficos. Compare perfis, exporte benchmarks e configure o arquivamento de backups. O VR continua experimental.

## Novidades do Turismo7 3.1.5

Pequenas correções e melhor dimensionamento das configurações. O contador de FPS agora se chama **Overlay T7**. Em Gráficos, um seletor Vulkan com três modos mantém as preferências da versão anterior. Os controles de retrovisores no monitor e de partículas também ficam em Gráficos. O VR continua experimental.

## Novidades do Turismo7 3.1.4

- Acompanhe o desempenho em uma faixa horizontal com a logo Turismo7, opacidade ajustável e temperatura da CPU via LibreHardwareMonitor ou OpenHardwareMonitor, compare sessões e exporte resultados.
- Amplie a distância das sombras sem deslocar a primeira faixa junto ao carro. Confira os backups dos saves e calibre a zona morta dos pedais.
- **VR experimental** fica em Exibição → VR · OpenXR. Ative o runtime do visor antes de jogar. Os retrovisores ampliados e a resolução adaptativa das partículas no monitor também são experimentais e opcionais.

## Novidades do Turismo7 3.1.3

- Ajuste a nitidez das texturas por perfil e os reflexos da pista molhada e dos carros separadamente no Personalizado.
- As configurações avançadas agrupam o modo de compatibilidade Vulkan e a renderização paralela para NVIDIA. Ambos começam desativados.
- Use o volante T7 clássico ou o diagrama específico do modelo. A versão também melhora o cache de shaders, a compatibilidade com AMD e o retorno de força.

## Novidades do Turismo7 3.1.2

- **Imagem e desempenho.** Desempenho, Equilibrado, Fidelidade, Ultra e Personalizado controlam sombras, reflexos e espectadores. Equilibrado e Fidelidade usam MLAA em resolução nativa. A atualização corrige o corte da imagem ultrawide em Fidelidade e ajusta o cache e a filtragem das texturas.
- **Benchmark.** FPS do jogo, 1% e 0,1% Low, tempos por quadro, percentis e picos. Quadros gerados não entram na medição. Trechos que podem incluir demonstração recebem marcação.
- **Perfis e progresso.** Configurações de controle, teclado, volante e gráficos com exportação conjunta, restauração e proteção de perfis em atualizações. Melhorias de persistência do GT Auto.
- **Launcher.** Novo fundo panorâmico do T7, português, inglês e espanhol, abertura com transparência e correções na troca de idioma.
- **Online experimental.** Convites privados, reconexão, diagnóstico de rede e última busca do GT7 por jogador. Uma sessão conectada não garante que a sala apareça. O relay compartilhado exige um serviço configurado separadamente. Use a mesma versão nos dois PCs e consulte [Online experimental](docs/ONLINE.pt-BR.md).

## Qual perfil gráfico escolher?

| Objetivo | Ajuste recomendado |
| --- | --- |
| Priorizar fluidez | Comece com **Equilibrado**. Se precisar de mais FPS, experimente **Desempenho**. |
| Realçar os detalhes do carro | **Fidelidade** parte do Ultra e acrescenta cores mais vivas nas corridas SDR e nitidez em resolução nativa. Pode reduzir o FPS. |
| Controlar o brilho ao sol | Em **Redução de altas luzes em SDR**, experimente **Moderada**. Se o asfalto ou a pintura ainda perderem detalhes, compare com **Forte**. |
| Ajustar a imagem ao monitor | Combine filtragem anisotrópica, contraste e nitidez em SDR. Para telas ultrawide, há ajustes de FSR 3.1 em equipamentos compatíveis. |

**Visão Geral e Imagem** compartilham o mesmo perfil. A configuração inicial se adapta ao equipamento. Para comparar dois perfis, repita o mesmo trecho com a mesma câmera e resolução depois que o cache estiver aquecido.

### Desempenho e shaders

- **Automático** é a opção recomendada para jogar. A versão 3.1.1 reaproveita registros compatíveis de pipelines e otimiza o processamento da imagem em SDR nativo. Efeitos inéditos ainda podem exigir compilação durante a corrida.
- **Completo no menu** permite iniciar e pausar a preparação dos pipelines conhecidos. Selecione o modo antes de abrir o GT7 e clique em **Iniciar** no launcher quando chegar ao menu do jogo. Pause antes de carregar uma corrida.
- **Catálogo de carros e pistas (teste)** começa no Mapa Mundial sem seleção manual. Minimizar pausa novos carregamentos. **Permaneça no menu**, pois carregar uma corrida nesse modo pode causar travamento. Ao terminar, feche o GT7 e volte ao Automático.

### Novidades do launcher e do jogo

- **Saves** ganham verificação antes de jogar e backup com opção de restauração. A atualização evita incluir backups antigos dentro dos novos.
- **Interface** com progresso dos shaders no idioma do launcher, logo do Turismo7 e atalho do GitHub exclusivo da tela inicial do GT7.
- **Câmera e diagnóstico** com painel renovado no F4 e chave do Menu Debug do GT7 na aba Instalação.
- **Online experimental** com guia de criação de salas e conexão, verificação da sessão e ajustes nos filtros de salas. O acesso entre redes diferentes ainda precisa de validação.

**Versões anteriores:** [2.0.1 · Sons originais do menu](docs/RELEASE-2.0.1.md) — ajuste o volume em **Sobre → Sons do menu**.

[Turismo7 2.0.0 · Launcher, atualização e multiplayer experimental](docs/RELEASE-2.0.0.md)

### Destaques anteriores: versão 2.0.0

- **Unidade de peso independente do idioma.** Em **Configurações → Tela → Unidade de peso**, escolha kg ou lbs. Por exemplo, mantenha os menus em português e veja o peso em libras. Selecione **Automático** para seguir o idioma do jogo. Reinicie o GT7 pelo launcher para aplicar a escolha.
- **Diagnóstico Vulkan.** Selecione o nível de log `Info` antes de iniciar o jogo. Procure `Graphics APIs` em `logs/CUSA24769/stdout.log`. O campo `render` indica a API que desenha a cena. O campo `presentation` mostra como os quadros chegam à tela, por Vulkan ou por DXGI no modo HDR10 híbrido.

## Primeira partida

1. Baixe o **ZIP para Windows x64** e o arquivo `Turismo7-SHA256.txt` da mesma versão. Compare o hash publicado com o resultado de `Get-FileHash .\Turismo7-*-Windows-x64.zip -Algorithm SHA256` antes de extrair.
2. Extraia o ZIP inteiro para uma pasta gravável. Você precisa do Windows x64, de um driver com Vulkan e dos seus próprios arquivos compatíveis do jogo e componentes de sistema. Consulte a revisão aceita e os requisitos no [guia de instalação](docs/GUIA.md#1-preparar-a-garagem).
3. Abra **Turismo7.exe**, clique na engrenagem no canto superior direito e acesse **Installation → Set up**. Selecione os arquivos e pastas solicitados. Mantenha as pastas de origem acessíveis após a preparação.
4. Volte à tela inicial e clique em **Play**. O launcher abre em inglês dos Estados Unidos. Para mudar, use **About → Launcher language → Português (Brasil)**.

O download inclui as ferramentas e os componentes de execução do projeto. Os arquivos do jogo e o firmware são fornecidos pelo jogador.

## Funcionalidades

| Área | O que você pode fazer |
| --- | --- |
| **Tela** | Escolha janela, tela cheia sem bordas ou exclusiva. Ajuste separadamente a resolução de saída e a interna e use HDR quando houver suporte. |
| **Ultrawide** | Use 21:9 em 2560 × 1080 na abertura, menus, garagem, carregamentos, corrida e HUD. O modo nativo desenha a cena ultrawide nos perfis compatíveis. O modo esticado expande a imagem para preencher a tela. |
| **Gráficos** | Ajuste o limite de FPS e o perfil gráfico. Reconstrução de imagem e geração de quadros dependem do driver, do hardware e dos componentes instalados. |
| **Cache de shaders** | Reutilize shaders e pipelines Vulkan compatíveis entre sessões. A pré-compilação opcional antecipa parte desse trabalho para a abertura. |
| **Controles e câmera** | Configure teclado, controle ou volante. A resposta do dispositivo e o menu de câmera durante a corrida dependem do modo e do dispositivo selecionados. |
| **Sessões online** | Hospede uma sessão por convite ou use a aba **Conta** para entrar pelo convite. A entrada depende da conexão do anfitrião e da disponibilidade do serviço. |
| **Recursos locais** | Consulte troféus a partir dos arquivos fornecidos e abra as pastas de logs, shaders e fotos exportadas. |

## Compatibilidade com AMD e NVIDIA

O launcher lista os adaptadores detectados pelo Vulkan. Em um sistema com mais de uma GPU, selecione a dedicada antes de comparar os resultados. Comece com reconstrução e geração de quadros **desligadas**. Verifique a abertura, as transições e uma corrida antes de ativar efeitos opcionais.

| Caminho gráfico | AMD Radeon | NVIDIA GeForce | Validação no Turismo7 |
| --- | --- | --- | --- |
| **Renderização Vulkan** | Disponível com driver compatível | Disponível com driver compatível | Radeon RX 5500 XT detectada no Vulkan e usada em uma captura anterior de corrida. A execução em GeForce ainda não foi verificada. |
| **FSR 1** | Selecionável | Selecionável quando compatível | Caminho de reconstrução espacial no launcher. O desempenho e a imagem variam conforme a resolução de saída. |
| **FSR 3.1** | Opcional em dispositivos compatíveis | Opcional em dispositivos compatíveis | Requer o componente FidelityFX para Vulkan. A reconstrução e a geração de quadros têm controles separados e precisam de testes independentes. |
| **DLSS Super Resolution** | — | GeForce RTX com os arquivos NVIDIA necessários | O launcher oferece download dos componentes. Falta validar em corrida numa RTX. |
| **Geração de quadros DLSS** | — | RTX série 40 ou posterior, conforme suporte dos componentes e do driver | Opcional. Valide primeiro o renderer padrão e o DLSS Super Resolution. |

Consulte as referências da [AMD FidelityFX](https://gpuopen.com/fidelityfx-super-resolution-3/) e do [NVIDIA DLSS](https://www.nvidia.com/en-us/geforce/forums/geforce-graphics-cards/5/555374/dlss-4-faq/) para os requisitos dos fabricantes.

### O que foi verificado

- **Hardware AMD:** o Vulkan enumerou a Radeon RX 5500 XT com versão 1.4.315 da API no dispositivo. A captura de referência abaixo registra a cadência e o uso da memória gráfica em um teste anterior nessa GPU.
- **Launcher e preparação:** a suíte automatizada passou em 467 verificações do launcher e 103 da preparação. Os testes de escala também cobriram patches de abertura, dimensões, limpeza e rejeição de alterações conflitantes.
- **Hardware NVIDIA:** nenhuma GeForce estava disponível para este teste. Ainda não há resultados de corrida nem métricas de FPS em RTX.

### Como validar um perfil gráfico

| Etapa | O que conferir |
| --- | --- |
| **Comece em renderização nativa** | Abra com os recursos opcionais desligados. Confira a imagem e a cadência desde a tela inicial, passando pelo carregamento, garagem, corrida e HUD, até voltar aos menus. |
| **Mude uma opção por vez** | Ative a reconstrução ou a geração de quadros. Confira cortes de câmera, replay, bordas do HUD e resposta dos controles. Repita a cena para isolar a mudança. |
| **Repita após trocar o driver ou a versão** | Use as mesmas opções e identifique em quais passagens o cache já estava preenchido antes de comparar. |
| **Confira o online separadamente** | Use um perfil funcional e um convite para entrar em uma sessão hospedada. Registre se a entrada e o retorno aos menus funcionam. |

## Desempenho

O tempo de quadro indica a regularidade da imagem. A mediana representa a cadência típica. Os percentis 95 e 99 mostram os intervalos mais longos. Como referência, **30 FPS** constantes equivalem a **33,33 ms** por quadro e **60 FPS** a **16,67 ms**.

### Captura de referência

Os números vêm de uma única captura de aproximadamente 70 segundos em contrarrelógio, com limite de quadros. Eles exemplificam como ler os contadores. Resultados em 21:9 ou em outro hardware exigem outra captura. Essa medição não estabelece ganho de FPS em relação a outra versão.

| Métrica | Resultado registrado |
| --- | ---: |
| Mediana do tempo de quadro exibido | 33,34 ms |
| Percentil 95 do tempo de quadro | 50,02 ms |
| Percentil 99 do tempo de quadro | 66,67 ms |
| Pico de memória gráfica dedicada | 3,67 GiB |
| Cache de pipelines em disco | 7,20 MB, estável durante a captura |

### Faça sua própria comparação

1. Use o mesmo replay, câmera, opções gráficas e intervalo de captura nas duas passagens.
2. Registre a primeira passagem e repita com o cache preservado. Para testar um ajuste gráfico, repita esse par mudando apenas o ajuste escolhido.
3. Registre FPS médio, 1% low, mediana e p95/p99 do tempo de quadro, pico de VRAM dedicada e tamanho do cache. Confira artefatos visuais e travadas nas transições.
4. Para comparar com a mesma qualidade de imagem, mantenha iguais a resolução interna, os efeitos, o HDR e a reconstrução. Registre os quadros gerados separadamente ao comparar o FPS renderizado.

## Atualize sem perder o progresso

Feche o jogo e acesse **Configurações → Sobre → Atualizações → Atualizar por ZIP**. Selecione o ZIP para Windows e o arquivo SHA-256 da mesma release. O launcher confere o pacote e faz backup dos saves e perfis antes da instalação. **Voltar à versão anterior** restaura os arquivos do programa e preserva o progresso e as configurações atuais. Se o launcher não abrir, execute `update/Turismo7-Recovery.exe` na pasta da instalação. [Guia de atualização e recuperação](docs/GUIA.md#4-atualizar-e-preservar-o-progresso)

## Como o pacote funciona

| Componente | Função |
| --- | --- |
| **Launcher** | Prepara a instalação, guarda as opções, seleciona o adaptador Vulkan e inicia o runtime. |
| **Conversor e runtime** | Preparam os arquivos fornecidos pelo jogador e carregam cena, controles e progresso. |
| **Renderer Vulkan** | Apresenta os quadros, gerencia o cache de shaders e pipelines e oferece as opções gráficas compatíveis com o dispositivo. |
| **Atualização e recuperação** | Conferem o pacote, fazem backup de saves e perfis e oferecem recuperação após uma instalação interrompida. |
| **Ferramentas online** | Cuidam das sessões por convite. A validação de recursos gráficos pode ser feita separadamente da entrada em uma sessão. |

## Resolução de problemas

| Sintoma | Primeira verificação |
| --- | --- |
| **Jogar** indisponível | Veja o log da preparação e confira se as pastas de origem ainda existem. |
| A imagem muda de tamanho entre menu e corrida | Confira a resolução da área de trabalho no modo sem bordas e verifique a resolução de saída e a proporção em **Tela**. |
| Travadas na primeira passagem | Repita o mesmo trecho com o cache preservado e compare os tempos de quadro. |
| Não entra pelo convite | Confira a conta selecionada, se a sessão ainda está aberta e a conexão do anfitrião. |
| Erro ao iniciar | Abra os logs em **Sobre → Pastas**. Inclua a versão do projeto e a etapa do erro no relato. Remova caminhos privados e dados de conta dos logs compartilhados. |

## Como relatar compatibilidade

Informe a versão do Turismo7, a GPU, o driver, as resoluções de saída e interna, as opções gráficas e a etapa exata em que houve sucesso ou falha. Para relatar desempenho, inclua um replay reproduzível, a duração da captura e tempos de quadro em duas passagens comparáveis. Remova dados da conta e caminhos privados dos logs antes de anexá-los. [Relatar um problema](https://github.com/Turismo7-Project/Turismo7/issues)

## Informações do projeto

[Notas de versão](https://github.com/Turismo7-Project/Turismo7/releases) · [Guia de compilação](docs/BUILDING.md) · [Créditos](AUTHORS.md) · [Licença](LICENSE) · [Avisos de terceiros](THIRD_PARTY_NOTICES.md)

Turismo7 é um projeto independente. Os nomes de produtos no guia de compatibilidade ajudam a identificar os arquivos necessários para a instalação.
