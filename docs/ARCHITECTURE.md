# Arquitetura do relançamento

O launcher C# orquestra preparação, preferências e execução. O conversor fica em core/relinker. O runtime usa módulos nativos e o renderer Vulkan. A distribuição reúne componentes em ci/package.py.

O empacotador escreve generation em Turismo7-BuildManifest.json. ZipUpdater verifica o manifesto durante o preparo em diretório temporário. LauncherVersion centraliza a política numérica, executada antes do backup e da substituição de arquivos. A recuperação usa o registro da transação existente. A interface gráfica não é necessária para testar a comparação.
