# Turismo7 3.0.0 · Manual do jogador

[Português](GUIA.md) · [English](GUIDE.md) · [Downloads](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.0.0)

[Imagem e desempenho](DESEMPENHO.md) · [Shaders](SHADERS.pt-BR.md) · [Online](ONLINE.pt-BR.md)

Para jogar ou hospedar, baixe o pacote principal. Para entrar por convite, use o Guest em pasta separada. Compare `Get-FileHash .\Turismo7-3.0.0*Windows-x64.zip -Algorithm SHA256` com a linha correspondente ao arquivo no Turismo7-SHA256.txt.

Comece com **Adaptativo** e shaders em **Automático**. As mensagens de compilação seguem o idioma do launcher. O cartão do GitHub aparece somente na tela inicial do GT7. Em **Instalação**, mantenha o Menu Debug desligado para jogar normalmente. Se houver apenas `trophy00.trp`, é possível jogar sem troféus. O suporte exige os arquivos de troféus extraídos.

## 1. Preparar a garagem

| Você precisa de | Onde usar |
| --- | --- |
| Windows x64 e driver gráfico com Vulkan | O renderer usa a GPU selecionada no launcher. Consulte a documentação da versão para conhecer o hardware testado. |
| Cópia descriptografada do GT7, CUSA24769 ou CUSA24767 | Em **Installation**, selecione a pasta que contém o executável e os dados do jogo. |
| Atualização 1.71 ou 1.73 do GT7 | Indique a pasta da atualização se a cópia base ainda não a tiver incorporada. Consulte as notas da última versão. |
| Módulos e fontes de sistema | Preencha os campos de firmware exigidos pelo preparador usando seus próprios arquivos. |
| Pasta de instalação gravável | Extraia o ZIP inteiro. Reserve espaço para o perfil, logs, cache e arquivos temporários. |

Na primeira abertura, use a engrenagem no canto superior direito ou **F2**. Clique em **Installation → Set up** e acompanhe o registro da preparação. Quando estiver pronto, volte ao início e clique em **Play**. A tela inicial usa o fundo fotográfico, o botão de jogar no centro inferior e a logomarca no canto inferior direito.

**English (US)** é o padrão. Em **About → Launcher language**, escolha **Português (Brasil)**. A troca é imediata e fica salva em **Turismo7-Launcher.ini**. O idioma do jogo tem ajuste próprio. Algumas mensagens técnicas e opções experimentais aparecem em inglês.

## 2. Ajustar a tela e os gráficos

- Em **Display**, escolha o modo de janela. **Borderless fullscreen** usa a resolução atual da área de trabalho. Em tela cheia exclusiva, escolha a resolução e a taxa de atualização no launcher.
- Em um monitor **2560 × 1080**, selecione essa resolução no Windows para usar o modo sem bordas. Escolha **21:9** ou a opção que acompanha a tela. A resolução interna e a resolução de saída têm controles separados.
- O modo **Nativo** desenha a cena ultrawide nos perfis compatíveis. **Esticado** preenche a tela expandindo a imagem e pode distorcer elementos. A saída 21:9 cobre menus, corrida e transições.
- Em **Imagem**, ajuste o modo de console, os efeitos, a reconstrução de imagem, a geração de quadros e o limite de FPS, conforme as opções disponíveis no seu hardware.
- **HDR** depende da saída, driver e monitor. Confira a luminância de pico e compare com SDR ao diagnosticar cores ou brilho. A maioria dos ajustes de vídeo passa a valer na próxima abertura do GT7.

## 3. Controles, câmera e recursos do GT7

Em **Controls**, escolha teclado, gamepad ou volante. Use a detecção de entrada antes de reatribuir botões, pedais ou eixos. Vibração, força e gatilhos dependem do dispositivo. Durante a corrida, **F4** abre o menu de câmera nos modos compatíveis. [Referência da câmera](user/CAMERA_MANAGER.md)

A aba **Trophies** lê os arquivos de troféus extraídos da sua cópia. O painel mostra a pasta e os arquivos esperados. Em **About → Folders**, estão os atalhos para os logs, shaders e fotos exportadas, quando disponíveis.

O convite conecta ao servidor. O anfitrião cria a sala no GT7. [Passo a passo para anfitrião e convidado](ONLINE.pt-BR.md).

## 4. Atualizar e preservar o progresso

Com o jogo fechado, abra **Configurações → Sobre → Atualizações → Atualizar por ZIP**. Selecione o ZIP para Windows x64 e o arquivo `Turismo7-SHA256.txt` da mesma release do GitHub. O launcher confere o ZIP, o manifesto e os arquivos antes de instalar.

A cópia de segurança de saves e perfis fica em `update/zip-…/player-data/`, ao lado do launcher. **Voltar à versão anterior** restaura os arquivos do launcher e do runtime e mantém o progresso e as configurações atuais. Se o launcher instalado não abrir ou não oferecer essa opção, feche o jogo e execute `update/Turismo7-Recovery.exe` na pasta da instalação.

Para uma atualização manual, feche o jogo e o launcher. Extraia a nova versão em uma pasta separada e restaure seus dados após conferir a versão. O launcher e o runtime conseguem ler ou migrar perfis anteriores. Se mover o jogo base ou a atualização, ajuste os caminhos em **Installation**.

| Arquivo ou pasta | Conteúdo |
| --- | --- |
| **user/savedata/CUSA24769/** | Progresso local do GT7 |
| **Turismo7-Launcher.ini** | Preferências do launcher |
| **CUSA24769.Turismo7.ini** | Perfil do GT7, caminhos e opções por jogo |
| **user/custom_configs/CUSA24769.json** | Configuração usada pelo runtime |
| **user/input_config/** | Configurações de entrada |
| **shaders/** | Cache reutilizável quando as revisões são compatíveis |
| **Photos/** | Fotos exportadas |

Os perfis podem conter caminhos locais e dados de conta. Remova esses dados de uma cópia antes de compartilhá-la.

## 5. Diagnóstico rápido

| Sintoma | O que conferir |
| --- | --- |
| **Play** indisponível | Resultado da preparação, pastas selecionadas e se existe outra instância do jogo. |
| Resolução muda ao entrar na pista | Resolução do Windows no modo sem bordas, resolução de saída, resolução interna e proporção no painel **Display**. |
| Primeira passagem tem travadas | Repita a mesma pista com o cache preenchido e compare os tempos de quadro. |
| FPS semelhante em resoluções diferentes | Confira limite de FPS, sincronização, carga da GPU e núcleos e processadores lógicos do Windows. [Como medir](DESEMPENHO.md) |
| Erro ao iniciar | Abra a pasta de logs em **About**. Ao relatar o erro, inclua versão do Turismo7, GPU, driver e a etapa em que ocorreu. |
