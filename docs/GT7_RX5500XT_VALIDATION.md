# GT7 1.71 na Radeon RX 5500 XT

## Time Trial no Autodrome Lago Maggiore – Full Course

Captura de 14/12/2026 no Windows, em Vulkan, com o renderer Turismo7 da revisão `3d6d011a10ad8c1423af6303d38c80ebfff177eb` e driver AMD `32.0.21045.29003`. A janela de jogo estava em 1280 × 720, com o Toyota Supra GT Road Car (JZA80) em câmera externa. O perfil de referência usou limite de 30 FPS e orçamento automático de VRAM do Vulkan (6.460 MiB no início). A GPU é a variante de 8 GB.

O recorte começa 15 segundos depois do início da captura, aproximadamente 6 segundos após o marcador de largada do renderer. São 69,98 segundos de Time Trial e 1.999 intervalos entre quadros exibidos. O tempo de quadro vem dos eventos de apresentação do processo do jogo. A memória vem dos contadores por processo do Windows, com 68 amostras no recorte. [PresentMon 2.6.1](https://github.com/GameTechDev/PresentMon/releases/tag/v2.6.1)

| Métrica | Referência em pista |
| --- | ---: |
| Tempo de quadro exibido, mediana | 33,34 ms |
| Tempo de quadro exibido, p95 | 50,02 ms |
| Tempo de quadro exibido, p99 | 66,67 ms |
| Maior intervalo exibido | 283,32 ms |
| Intervalos acima de 100 ms | 3 |
| Tempo de GPU ativo, mediana | 23,85 ms |
| VRAM dedicada do processo, pico | 3,67 GiB |
| Memória gráfica compartilhada do processo, pico | 3,42 GiB |

No intervalo completo de captura, que inclui a largada, o armazenamento de traduções e dados do renderer cresceu de 22.571.580 para 22.945.404 bytes, com cinco arquivos adicionais. O arquivo de cache de pipelines Vulkan em disco permaneceu em 7.202.912 bytes durante a captura. Os tamanhos em disco registram persistência e crescimento, sem medir a taxa de acertos do cache em memória. A execução já havia carregado o cache de sessões anteriores.
