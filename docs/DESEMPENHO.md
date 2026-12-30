# Turismo7 3.1.0 · Imagem e desempenho

[Português](DESEMPENHO.md) · [English](PERFORMANCE.md) · [Español](RENDIMIENTO.md) · [Docs](README.md) · [Windows x64](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.1.0)

[Instalação e saves](GUIA.md) · [Imagem e desempenho](DESEMPENHO.md) · [Shaders](SHADERS.pt-BR.md) · [Online experimental](ONLINE.pt-BR.md)

## Configuração e imagem

Em Visão geral, comece em Automático. Máquinas com pouca margem podem testar Desempenho ou Equilibrado. Compare Qualidade, Ultra, Fidelidade e Fidelidade+ separadamente. Personalizado permite ajustes individuais. Confira a aba Imagem depois de aplicar. O perfil Fidelidade foi preservado. Fidelidade+ exige comparação visual e pode aumentar o uso de VRAM. Não há comprovação de ray tracing, equivalência com PS5 Pro ou um motor TGE independente.

Confira a resolução do monitor e a proporção. Em 2560 × 1080, teste a resolução nativa sem reconstrução, depois FSR e DLSS apenas onde compatíveis. Os menus podem usar um painel 16:9. Verifique texto, bordas, HUD, espelhos e retorno das recompensas. Compare altas luzes SDR em trechos ensolarados e túneis. Para HDR, verifique Windows, tela e jogo. Salve perfis de teclado, controle, volante e gráficos. Exporte Todas as configurações para JSON, altere um ajuste, importe e reinicie. Confira pedais, câmbio e eixos depois de reconectar o volante.


## Shaders, desempenho e Benchmark

Mantenha o cache automático. A primeira abertura pode compilar mais pipelines. O catálogo não garante cobertura de todos os carros e pistas. Não copie caches entre GPUs ou drivers. Registre a primeira execução e repita sem limpar o cache. Evite alterar mais de um parâmetro por vez. A tentativa experimental de traduzir leituras dinâmicas do shader 0xcc0cbf1a foi retirada após falhas de GPU. Ainda falta isolar a instrução responsável.

Inicie o monitor opcional antes do jogo com o comando abaixo. Use -Hardware para amostras adicionais de CPU e motores da GPU a cada três segundos, ou -Last depois de fechar para analisar o último CSV. Ctrl+C encerra o monitor. Os logs locais podem conter caminhos e identificadores. Remova dados privados antes de compartilhar.

O relatório em launcher/Benchmark mede quadros distintos do jogo, excluindo geração de quadros. Separe sessão completa e corrida. O asterisco indica possível demonstração. O monitor em logs/Homologacao calcula P50, P95, P99, 1% Low e 0,1% Low. Os dois últimos usam a média dos tempos mais lentos. Picos incluem pausas. VRAM é memória registrada pelo Vulkan, não utilização total da placa. Compare somente eventos, clima, câmera, hardware, piloto, driver e cache equivalentes.


Na pasta do programa, inicie o monitor antes do GT7. Compare duas sessões com a mesma pista, clima, câmera, limite de FPS e cache aquecido.

```powershell
powershell.exe -NoProfile -File .\tools\validation\Monitor-RC.ps1
```

Use `-Last` para o último relatório e `-Hardware` para contadores opcionais. Leituras vazias indicam dados indisponíveis. Com FPS médio parecido, prefira 1% Low maior e P99 em ms menor.

## Escolher um perfil

| Situação | Primeiro ajuste | O que observar |
| --- | --- | --- |
| Primeiro uso ou GPU mais simples | Comece com o perfil **Automático**. | 60 FPS é a meta. Se houver oscilações, compare com um limite menor e estável. |
| Prioridade à imagem | **Fidelidade** usa Ultra como base, com cor mais viva em corridas SDR e nitidez nativa. | Compare pintura, linhas da pista e tempo de quadro. O custo pode aumentar. |
| Sol muito forte | Em SDR, teste **Redução de altas luzes** moderada e depois forte. | Compare o asfalto claro e a saída de um túnel na mesma volta. Ajuste o contraste separadamente. |
| Textura distante borrada | Compare a filtragem anisotrópica em um trecho reto. | Reduza a nitidez se aparecerem contornos claros em placas ou grades. |

**Visão Geral** e **Imagem** compartilham o perfil. Selecione a resolução de saída antes de ajustar a resolução interna. Sem reconstrução, use a imagem nativa como referência. Em ultrawide compatível, compare o FSR 3.1 com a mesma saída. O DLSS requer uma RTX compatível e os componentes NVIDIA. Não presuma que os ajustes de nitidez nativa se apliquem igualmente a todos os métodos. Teste geração de quadros por último. Em HDR, calibre a tela separadamente dos ajustes SDR.

## Comparação rápida

Use a mesma pista, câmera, clima, carro e número de adversários. Faça uma passagem para aquecer o cache e duas medições de 60 segundos. Altere uma opção por vez. Registre FPS, tempo de quadro, VRAM e pausas. A 60 FPS o orçamento é de 16,7 ms por quadro e a 30 FPS é de 33,3 ms. Se reduzir a resolução interna não ajudar, verifique a carga por núcleo e a [preparação de shaders](SHADERS.pt-BR.md).

[Voltar ao início](../README.md) · [Manual de pista](GUIA.md)

## Comece pelo que preserva o visual

1. Confira em **Gerenciador de Tarefas → Desempenho → CPU** se o Windows reconhece a topologia esperada. No Ryzen do teste, o usuário confirmou **6 núcleos e 12 processadores lógicos** após ajustar a BIOS.
2. Mantenha a resolução interna, o modo gráfico, HDR e efeitos iguais entre as execuções. Compare a saída e os tempos de quadro antes de atribuir um ganho a uma alteração.
3. Deixe os shaders compilados disponíveis para a segunda passagem. Reutilizar o cache reduz trabalho repetido quando a revisão e o driver são compatíveis.
4. Considere o limite de FPS e o modo de apresentação. A 30 FPS, o intervalo nominal é 33,33 ms. Um platô pode vir do limite de FPS, do tempo de CPU ou GPU ou da sincronização.

## Recursos e alcance da validação

| Recurso | Efeito esperado | O que foi observado |
| --- | --- | --- |
| Cache persistente de shaders e pipelines Vulkan | Reutiliza traduções e pipelines em visitas posteriores | Inicialização do cache AMD e persistência em disco na RX 5500 XT. |
| Pré-compilação opcional | Antecipa trabalho para a abertura do jogo e pode aumentar o carregamento inicial | Controle disponível em **Shaders**. O efeito depende do conteúdo e da passagem. |
| Gestão de memória do renderer | Libera blocos vazios do alocador em caminhos compatíveis após descarregamentos | A revisão inclui a política. O ganho de FPS isolado por essa mudança ainda precisa de medição. |
| Ultrawide nativo | Mantém a proporção ao longo do jogo. A cena nativa pode desenhar mais pixels | 2560 × 1080 confirmado na abertura, menus, garagem, carregamento e corrida. |
| DLSS, FSR e geração de quadros | Permitem ajustar o custo de renderização e a fluidez percebida de acordo com o perfil e hardware | O código inclui o encaminhamento de qualidade e multiplicador do DLSS e o caminho HDR híbrido. A RX 5500 XT não valida DLSS em RTX. |
| Limite de FPS | Pode estabilizar o ritmo quando o sistema sustenta o alvo | A captura de referência usou 30 FPS. O p95 e p99 mostram as quedas de cadência mesmo com o limite aplicado. |

**Resolução de saída** é o tamanho da imagem apresentada à tela. **Resolução interna** é o tamanho que o renderer desenha. Reconstrução, modo esticado, modos de console e efeitos podem alterar a imagem. Geração de quadros adiciona apresentações intermediárias. Compare nitidez, artefatos e resposta dos controles antes de trocar de perfil.

## Vulkan, DXGI e ferramentas de monitoramento

O renderer desenha a cena com **Vulkan**. Em Windows, o modo HDR híbrido pode apresentar a imagem final por **DXGI** quando a saída HDR10 nativa do Vulkan não está disponível. O caminho híbrido de geração de quadros pode fazer o mesmo. O processo também pode carregar DXGI apenas para consultar as capacidades do monitor.

No PresentMon, **Runtime** identifica a API de apresentação. A apresentação Vulkan pode aparecer como **Other**. Um rótulo **DXGI** indica a API registrada para aquele evento. Use o log do renderer para identificar o caminho da imagem. **DxDiag** é uma ferramenta do Windows e deve ser distinguido do rótulo **DXGI**. [Documentação do PresentMon](https://github.com/GameTechDev/PresentMon/blob/main/PresentMon/README-CaptureApplication.md)

| O que conferir | Como interpretar |
| --- | --- |
| Processo e PID | Filtre pelo executável da sessão. O launcher e o jogo são processos diferentes. |
| `Render_Vulkan` e inicialização da GPU no log | Indicam o renderer Vulkan. Uma DLL carregada sozinha não confirma qual caminho foi usado para apresentar. |
| `HYBRID-HDR3: active` no log | Confirma que a sessão escolheu a saída híbrida. Se houver aviso de falha e retorno a Vulkan, considere o caminho após a recuperação. |
| `Runtime` e `SwapChainAddress` no CSV | Classifique os eventos por processo e swapchain. Preserve as colunas originais ao comparar ferramentas. |

Para reproduzir uma divergência de rótulo, capture primeiro o mesmo trecho com HDR e geração de quadros desligados e reinicie o jogo após mudar o perfil. Se a tela oferecer HDR, faça uma segunda captura mudando apenas esse recurso. Registre o texto exato do overlay, a versão da ferramenta e o trecho do log que mostra o caminho usado. Mantenha o perfil de uso diário após o teste.

## Medir em duas passagens

Use o mesmo replay ou a mesma corrida. Fixe pista, carro, câmera, condições, driver, duração do recorte, resolução de saída e interna, HDR e limite de FPS. Registre a primeira passagem e repita com o mesmo cache. Para estudar um ajuste, altere somente uma variável e repita o par de passagens.

| Métrica | Como interpretar |
| --- | --- |
| FPS médio e 1% low | Visão geral da fluidez e dos trechos mais lentos. Use a mesma ferramenta e a mesma janela de captura. |
| Mediana, p95 e p99 de tempo de quadro | Cadência típica e intervalos mais longos. Menor é melhor para o mesmo perfil. |
| Tempo de GPU ativo | Ajuda a avaliar se reduzir a carga gráfica pode liberar tempo de GPU. |
| VRAM dedicada e memória compartilhada | São contadores separados. Registre o pico, o recorte e o processo medido. |
| Cache em disco | Compare tamanho e quantidade de arquivos. Esses números mostram persistência e crescimento. A taxa de acertos em memória requer instrumentação separada. |

## Referência histórica anterior à 3.1.0 na Radeon RX 5500 XT

A captura de referência registrou cerca de 70 segundos de Time Trial em **Lago Maggiore – Full Course**, no Toyota Supra GT Road Car, em Vulkan a **1280 × 720**, com limite de **30 FPS**. O tempo de quadro exibido teve mediana de **33,34 ms**, p95 de **50,02 ms** e p99 de **66,67 ms**. O pico de VRAM dedicada foi **3,67 GiB**. O arquivo de pipelines já existia e permaneceu em **7.202.912 bytes** durante a captura. [Método, driver e contadores completos](GT7_RX5500XT_VALIDATION.md)

Na investigação separada em ultrawide, reduzir a resolução não trouxe ganho perceptível no teste do usuário. Depois de o Windows reconhecer os 6 núcleos e 12 threads do Ryzen, o usuário relatou **30–45 FPS** e **1% low de 19 FPS**. Esse relato não tem capturas pareadas para atribuir o ganho ao software. Ele também não deve ser comparado diretamente ao recorte de 720p limitado a 30 FPS.

Ainda faltam medições A/B em 2560 × 1080 com capturas completas e validação em outras GPUs. Os resultados acima descrevem a máquina e os testes em que foram obtidos.
