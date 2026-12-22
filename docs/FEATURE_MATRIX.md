# Preservação funcional

| Recurso original e resultado esperado | Implementação | Ensaio | Estado |
|---|---|---|---|
| Preparar e iniciar a instalação existente | loader/Gt7Pages.cs, core/relinker | Converter e iniciar em Windows com arquivos próprios | Apenas CLI e testes Linux |
| Idioma, peso, som e preferências por jogo | loader/Turismo7Launcher.cs | Reiniciar e comparar arquivos e interface | Pendente |
| Vulkan, HDR, ultrawide e cache | renderer | Comparar corrida, menu e logs na mesma GPU | Pendente |
| Teclado, controle e volante | loader e plugins | Confirmar mapeamento e retorno físico | Pendente |
| Sessão por convite | server e LanWire.cs | Hospedar e entrar em duas instalações | Pendente |
| ZIP e recuperação | loader/ZipUpdater.cs | Validar versão, aplicar, interromper e restaurar | Somente comparação testada isoladamente |

A matriz cobre os grupos principais. A equivalência completa ainda não foi demonstrada.
