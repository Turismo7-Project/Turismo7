# Turismo7 3.1.0 · Shaders

[Português](SHADERS.pt-BR.md) · [English](SHADERS.md) · [Español](SHADERS.es-ES.md) · [Docs](README.md) · [Windows x64](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.1.0)

[Instalação e saves](GUIA.md) · [Imagem e desempenho](DESEMPENHO.md) · [Shaders](SHADERS.pt-BR.md) · [Online experimental](ONLINE.pt-BR.md)

O modo Automático limita o trabalho simultâneo de pré-carga conforme a CPU e a memória local da GPU. Evite transferir caches entre drivers.

Um shader é um programa que a GPU executa. Um pipeline combina esses programas com o estado de renderização. Por isso a tradução dos shaders pode chegar a 100% antes do fim da preparação dos pipelines.

## Escolha antes de abrir o GT7

| Preparação ao iniciar | Quando usar |
| --- | --- |
| Automático (recomendado) | Para jogar normalmente. Reutiliza resultados compatíveis e prepara entradas novas. |
| Completo (todos os conhecidos) | Verifica todos os pipelines registrados a cada início. Pode aumentar o tempo de abertura. |
| Somente sob demanda | Pula a preparação inicial. Pode causar pequenas pausas ao encontrar efeitos novos. |
| Completo no menu (manual) | Para controlar o horário da preparação. Abra o GT7, aguarde o menu, volte ao launcher e clique em **Iniciar**. Pause antes de carregar uma corrida. |
| Catálogo de carros e pistas (teste) | Abra o Mapa Mundial e aguarde. A leitura começa sem escolher carros ou pistas. Minimizar pausa novos carregamentos. |

**No modo Catálogo, fique nos menus.** Carregar uma corrida pode travar o jogo. Aguarde o término, feche o GT7, volte ao Automático e inicie novamente para correr. Nenhum modo garante compilar todos os efeitos de todas as combinações de pista, horário e carro.

## Se o progresso parecer parado

1. Observe a etapa e os contadores. Por exemplo, 661/661 na tradução indica o fim daquela etapa. A estimativa inicial pode variar bastante.
2. Verifique o último progresso dos pipelines no launcher. Compare a primeira e a segunda abertura na mesma pista. Uma instalação limpa gera seu próprio cache.
3. Se a mesma etapa parar repetidamente, guarde os logs antes de reiniciar. Anote a GPU, o driver, a etapa e o último contador.
4. Se suspeitar de cache incompatível, feche o jogo e use **Reconstruir cache**. O launcher guarda uma cópia do cache do driver e preserva os shaders conhecidos e os saves. A próxima abertura pode demorar mais.

As mensagens de compilação seguem o idioma do launcher. Veja também [como medir desempenho](DESEMPENHO.md).
