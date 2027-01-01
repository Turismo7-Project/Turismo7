# Turismo7 · Revisão da integração local em relação à 3.1.2

A referência é a tag 3.1.2 (750a37d73). A revisão inclui as prévias locais e a restauração do volante T7 (7ea1b31e3). A versão interna permanece 3.1.2. Os componentes online ficaram fora da revisão funcional e das alterações.

## O que mudou para o usuário

- Em GT7, **Gráficos → Graphics+ → Nitidez das texturas** fica disponível diretamente nos perfis. Os níveis são padrão do jogo (0), meio nível (−0,5) e um nível (−1). Cada perfil fixo guarda seu ajuste separadamente, sem alterar o valor manual do Personalizado. O perfil continua controlando as outras opções. O resumo e o lançamento leem o mesmo valor.
- O antigo controle duplicado de detalhe de texturas foi incorporado ao seletor de nitidez. O Personalizado continua lendo os perfis antigos. O atalho Texturas altera nitidez e filtragem em conjunto. A nitidez adaptativa e a nitidez SDR são filtros de imagem diferentes e continuam separadas.
- No Personalizado, **Reflexos de pista e carros** aplica os dois parâmetros em conjunto. O menu mostra a escala da pista molhada e a resolução por face do mapa de reflexos dos carros. As opções individuais continuam em configurações avançadas. Ajustá-las atualiza o nível conjunto ou indica Personalizado, sem forçar a outra opção.
- O relatório de filtragem anisotrópica considera a escolha do perfil Personalizado.

| Nível | Pista molhada | Carros sem Pro ou em ultrawide | Carros com Pro compatível |
|---|---:|---:|---:|
| Baixa | 0,5× | 64 px | 64 px |
| Média | 4× | 128 px | 128 px |
| Alta | 8× | 256 px | 256 px |
| Ultra | 16× | 256 px | 512 px |

O perfil rápido mantém o limite de 256 px sem Pro ou em ultrawide. Por isso a passagem de Alta para Ultra nesses casos aumenta apenas a qualidade da pista. O renderizador exige o modo Pro para tamanhos maiores. O launcher agora reconhece 1080p, 4K, Completo e Personalizado com checkerboard. A opção avançada de 1024 px continua disponível e tem custo elevado. Não há troca automática do modo do console.

## Comparação com a versão base

O bloqueio da nitidez, a duplicação dos controles e o limite compartilhado pelos níveis Alta e Ultra já estavam presentes na 3.1.2. O desenho do volante havia mudado durante a integração e foi restaurado na prévia anterior. A seleção automática de alguns modelos mudou intencionalmente. Por exemplo, um Thrustmaster com identificador 044f:b696 passa a usar o perfil compatível T300 em GT7. A escolha manual continua disponível.

A integração também altera a preparação de idiomas do GT7 EUA 1.73, os diagnósticos locais, o cache de shaders, o processamento de filas, os semáforos, a seleção de dispositivos e o retorno de força. A gravação multithread em NVIDIA é opcional. A nova revisão gráfica modifica o launcher e mantém as cinco bibliotecas da prévia anterior.

## Escopo e limites dos testes

- Comparação das árvores de código. Nos arquivos modificados, busca das declarações literais de nomes de controles, chaves de GPU e variáveis lidas via getenv. Nenhuma das 54 identificações de interface, 39 chaves de GPU, 783 variáveis do renderizador e 19 do núcleo identificadas pelo levantamento desapareceu. Esta análise não cobre referências construídas dinamicamente ou diferenças de comportamento.
- As cinco bibliotecas preservam os símbolos exportados da 3.1.2. Nenhum arquivo gráfico de marca foi substituído. As 36 renderizações do controle de volante nos 12 modelos coincidiram byte a byte com a prévia T7 restaurada, incluindo a troca de diagramas e o retorno à vista original.
- 396 verificações gráficas aprovadas. Incluem a resolução dos valores de nitidez por perfil, as duas variáveis de lançamento, leitura de perfis, modos Pro, limites ultrawide e sincronização dos seletores de reflexo nos dois sentidos.
- Sem corrida completa, captura de reflexos em jogo, medição de FPS ou validação em headset, NVIDIA e volantes físicos. A verificação do lançamento comprova os parâmetros preparados pelo launcher. Substituições explícitas na página avançada continuam tendo prioridade.
- A suíte geral passou em 1.027 verificações do launcher, quatro de perfis e 501 de preparação do GT7. Também passaram os testes de migração, restauração de saves, registros e escala de renderização.
