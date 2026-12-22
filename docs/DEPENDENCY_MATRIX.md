# Dependências observadas

| Componente | Uso | Verificação |
|---|---|---|
| GCC, Ninja e CMake | Construção do conversor Linux | Compilado localmente |
| .NET Framework, Windows Forms | Interface e atualizador | Somente política C# compilada com PowerShell |
| SDL2, FFmpeg, Vulkan-Headers, glslang | Entrada, mídia e renderização | Revisões registradas como gitlinks, build completo pendente |
| GitHub Actions | Compilação e distribuição | Disparo negado |
| Jogo e componentes fornecidos pelo usuário | Execução real | Ausentes no ambiente |

Há 10 gitlinks em 3rdparty e 41 em renderer. Use git ls-files -s para os hashes e .gitmodules para as origens. A resolução transitiva não foi concluída.
