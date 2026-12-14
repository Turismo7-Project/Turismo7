# Relatório de validação Windows x64

## Revisão de origem

- Os três artefatos da build RyGT #228 passaram na conferência SHA-256. A cópia local do ZIP interno coincide com o manifesto oficial.
- A suíte Python da revisão de origem executou 64 testes, com 63 aprovados e um ignorado.
- Na revisão de origem, o executável da suíte unificada informou 443 verificações aprovadas.

## Turismo7

- O launcher compilou localmente e a captura de tela inicial abriu em 1280 × 760. Os metadados Win32 do executável registraram Turismo7 e a versão de produto 1.0.0-rc.1.
- As telas inicial e Sobre foram abertas em ambos os modos, GT Sport e GT7, a partir de um diretório isolado. As suítes do launcher retornaram 443 verificações unificadas e 103 verificações de configuração do GT7, além das suítes de logs, persistência e escalonamento de renderização.
- A compilação local do alvo Tools concluiu o adcpatch, o stub GT7 e o servidor C#, além de verificar as dependências AMD fixadas.
- Runtime, conversor, renderer e empacotamento permanecem em verificação.
- Ainda é preciso testar um Windows limpo e os caminhos de conversão e execução de ambos os jogos. A máquina disponível tem GPU AMD Radeon RX 5500 XT. RDNA2, NVIDIA RTX/DLSS e Intel Arc requerem o hardware correspondente. Rede, áudio, entradas, volante e saves precisam de testes funcionais com a distribuição final.
