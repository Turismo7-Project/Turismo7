# Dependências observadas

| Componente | Uso | Verificação |
|---|---|---|
| GCC, Ninja e CMake | Construção do conversor Linux | Compilado localmente |
| .NET Framework, Windows Forms | Interface e atualizador | Launcher compilado com Roslyn, sem execução Windows |
| SDL2, FFmpeg, Vulkan-Headers, glslang | Entrada, mídia e renderização | Revisões registradas como gitlinks, build completo pendente |
| GitHub Actions | Compilação e distribuição | Disparos aceitos, sem resultado confirmado |
| Jogo e componentes fornecidos pelo usuário | Execução real | Ausentes no ambiente |

Há 10 gitlinks em 3rdparty e 41 em renderer. Use git ls-files -s para os hashes e .gitmodules para as origens. A resolução transitiva não foi concluída.

O manifesto de fontes 2.0.1 registra 68 revisões incluindo o produto, 51 gitlinks diretos, nove submódulos aninhados no produto e sete revisões em shadNet e GTAdhocToolchain. Os 51 IDs coincidem com a árvore 6be8ba775. Nenhum campo repository das 68 revisões contém rygt em busca insensível à caixa. Isso não cobre downloads dinâmicos. O arquivo review.zip mantém os componentes externos sob baseline/ para distinguir a procedência histórica.
