<p align="center"><img src="assets/turismo7/wordmark.png" alt="Turismo7" width="540"></p>

# Turismo7

**Launcher e runtime Vulkan para Windows x64, com arquivos do jogo fornecidos pelo jogador.** Prepare a instalação, ajuste como ela roda e inicie pelo mesmo lugar.

[Baixar](https://github.com/ms-fastt/Turismo7/releases/latest) · [Primeira partida](#primeira-partida) · [Funcionalidades](#funcionalidades) · [Desempenho](#desempenho) · [English](README.md)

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

## Resolução de problemas

| Sintoma | Primeira verificação |
| --- | --- |
| **Jogar** indisponível | Veja o log da preparação e confira se as pastas de origem ainda existem. |
| A imagem muda de tamanho entre menu e corrida | Confira a resolução da área de trabalho no modo sem bordas e verifique a resolução de saída e a proporção em **Tela**. |
| Travadas na primeira passagem | Repita o mesmo trecho com o cache preservado e compare os tempos de quadro. |
| Não entra pelo convite | Confira a conta selecionada, se a sessão ainda está aberta e a conexão do anfitrião. |
| Erro ao iniciar | Abra os logs em **Sobre → Pastas**. Inclua a versão do projeto e a etapa do erro no relato. Remova caminhos privados e dados de conta dos logs compartilhados. |

## Informações do projeto

[Notas de versão](https://github.com/ms-fastt/Turismo7/releases) · [Guia de compilação](docs/BUILDING.md) · [Créditos](AUTHORS.md) · [Licença](LICENSE) · [Avisos de terceiros](THIRD_PARTY_NOTICES.md)

Turismo7 é um projeto independente. Os nomes de produtos no guia de compatibilidade ajudam a identificar os arquivos necessários para a instalação.
