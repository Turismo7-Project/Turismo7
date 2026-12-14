# Continuidade do Turismo7

A primeira candidata está disponível na [Release privada v1.0.0-rc.1](https://github.com/ms-fastt/Turismo7/releases/tag/v1.0.0-rc.1). A tag aponta para o commit compilado `3d6d011a10ad8c1423af6303d38c80ebfff177eb`. A referência `upstream-baseline-228` aponta para `aa79a9a07a24e667ce5c024a38e0f6af8445551d`. Os remotos são `origin` para Turismo7 e `upstream` como referência de leitura.

## Artefatos e verificação

- `Turismo7-1.0.0-rc.1-Windows-x64.zip` com 223 arquivos e SHA-256 `07907c2afaf8ff70c50aacb6c5d39549b3c7ca87918811ff5e25970d50f7185f`.
- `Turismo7-1.0.0-rc.1-Source.zip` com o código-fonte correspondente, submódulos e fontes externas e SHA-256 `88b29ef718a4b565fd60b31411c4948876d2691aac38e6b37a8a24fd9e6b241a`.
- Checksums, manifesto e relatório de validação anexados. O GitHub confirmou os hashes dos assets publicados.
- O pacote foi extraído em uma pasta isolada e usado para converter e iniciar GT7 1.71 com Vulkan numa Radeon RX 5500 XT. As diferenças e limitações estão em [VALIDATION_REPORT.md](VALIDATION_REPORT.md).

## Próxima verificação

A branch `main` agora abre diretamente no GT7 e oferece apenas o GT7 no RecompLauncher. A compatibilidade técnica do GT Sport, incluindo o comando explícito e a cobertura de backup dos saves no manifesto, continua disponível.

Priorizar o GT7 em testes de corrida, persistência, dispositivos de entrada e medições de tempo de quadro, uso de VRAM e cache de shaders. Repetir as medições na mesma pista, carro, resolução e perfil gráfico antes de comparar mudanças no renderer. Também faltam um Windows limpo e validação em AMD RDNA2, NVIDIA e Intel. O atualizador remoto permanece indisponível no repositório privado. A release candidata permanece com a tag atual.
