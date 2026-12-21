# Turismo7 • Foundation preview

Local experiment for GT7 1.71. Keep it separate from your normal installation. Do not distribute this folder. Never point it at your save directory. If a save migration prompt appears, choose **Do nothing**.

1. Open Turismo7.exe. Use Settings → About to change launcher language. Game language is independent.
2. Open Settings → Overview after setup. Windows reports displays and HDR. Vulkan reports adapters, API and local heaps, which may include shared memory. The last log describes a past session. Installed libraries alone cannot confirm frame generation.
3. Native Quality requests native output with neutral texture bias (0). Maximum Quality keeps native output and selects finer texture levels (−1), even with DLSS off. With DLSS active it also restores full texture detail. Finer textures may increase GPU load and cause distant shimmer. Balanced restores neutral bias without changing resolution. None activates an upscaler, changes HDR or enables frame generation. Check every difference before confirming. Custom opens Graphics.
4. Enter a new name and choose Create to capture portable settings. Select a saved profile to apply, export or remove. Enter another name before duplicating, renaming or importing. Export to a new JSON file. Import only trusted profiles. Version 1 stores recognized units, texture and scaling choices, counter and splash preferences. Profiles accept standard 16:9 and ultrawide scene sizes recognized by the renderer, including 2560 × 1080 and 3440 × 1440. A preview warns when a stored size differs from the current output. Accounts, paths and saves are excluded. Defaults clears covered keys. Review the preview. Backups are stored next to changed files with a .bak suffix. Close the game and launcher before restoring a copy.
5. In Display, change units and restart GT7 through Turismo7. Automatic uses the game language. GT7 uses its own rounding and labels. Torque also selects spring units. Speed still follows the game language. Check values on the same car before and after. Report the screen, language, old value and new value.
6. Return to the existing stable installation by closing this copy and opening your original launcher. Do not install this experiment as an update.

### Virtual keyboard (FIX-SGT-476)

In IME-Trace, look for DIAG-SGT-477 in stderr.log. The ime first_draw event confirms the corrected layer reached the end of its first draw. The keyboard open event only identifies the keyboard service. The dialog path has separate events.

Open a text field, type and cancel. Reopen it immediately, confirm text and return to the menu. Repeat with a controller and check that navigation resumes after closing the keyboard.

### Smart Graphics and Compatibility (FEAT-RT-207)

Open Graphics → Explore. Compare Native Quality, Balanced and Maximum Quality against the saved values. A recommendation considers the selected Vulkan device, planned output, reconstruction mode and texture settings. It is not a benchmark. If the native plan is blocked, review Display. Custom opens the manual controls. Review the proposed changes and confirm to save. Restart GT7 to use them.

Select **Compatibility** to see the feature, status and evidence. Select **Overview** to return. Reopen Explore after changing drivers, files or displays. The matrix uses the selected adapter and lists Windows HDR by monitor. Vulkan extension support, the HDR preference and an HDR swapchain are distinct. Installed libraries alone leave runtime support unverified. Missing dependencies list requirements. An incompatible adapter cannot run the indicated technology. The matrix never installs or activates features.

Last launch rows use the latest monitored GT7 launch in the local Foundation log. Render and Present are separate. A sample can describe a menu or a transition. An enabled query does not prove how many frames were generated. Missing evidence, rotated logs and a new launch in progress can leave these rows unverified. Close the game and reopen Explore.

### Saved preset (FEAT-RT-206)

Check Graphics → Rendering → Texture sharpness. The panel highlights recent changes in this launcher session. Balanced only adjusts filtering and may match Native Quality. Its selection is session-only. Custom means neither full preset matches. Restart GT7 to apply changes. After a monitored exit, last session shows the texture LOD reported by the renderer. Neutral LOD may remain unverified.

### Checking the adapter

The dot marks the selected Vulkan adapter. If multiple adapters are listed in Automatic mode, select one under Display to get recommendations. Vulkan 1.3 and swapchain support are prerequisites. HDR metadata support is independent of the current Windows display mode. Present wait is optional. If the current render size is higher than the output, the panel preserves it. Check Display before importing a profile from another monitor.

### Local diagnostics

In the Foundation-Quality test build, open Settings → Overview, select a recommendation or apply a saved profile, and review the differences. You may cancel. The launcher records these actions even without starting GT7. Look in `logs/CUSA24769/foundation.log`. Each action has an ID. Profile names are represented by a local code. Readback checks saved settings, not the image on the screen.

- `cancelled`, `no_change` and `blocked` mean the action did not apply a new setting.
- `saved_verified` means the requested keys matched the file after saving. `readback_failed` indicates a discrepancy.
- Compare `settings` with the next launch to check the covered preferences. `requested` describes configuration. `observed` summarizes available runtime messages after a monitored game exits. The last viewport in the first 12,000 log lines may be a menu or transition. A buffer size is not necessarily the scene resolution.
- `unverified` means evidence was insufficient. An initialization message does not establish frame generation or performance. Logs rotate at 1 MiB with up to 20 archives. Review logs before sharing.

# Turismo7 • Prévia Foundation

Experimento local para o GT7 1.71. Mantenha separado da instalação habitual. Não distribua esta pasta. Nunca indique a pasta dos seus saves. Se surgir uma pergunta de migração de saves, escolha **Do nothing**.

1. Abra Turismo7.exe. Em Configurações → Sobre, escolha o idioma do launcher. O idioma do jogo é independente.
2. Após a preparação, abra Configurações → Visão geral. O Windows informa as telas e o HDR. O Vulkan informa adaptadores, API e memória local, que pode incluir memória compartilhada. O último log descreve uma sessão anterior. A presença das bibliotecas por si só não confirma geração de quadros.
3. Qualidade nativa solicita a resolução de saída e usa ajuste neutro de textura (0). Qualidade máxima mantém a resolução nativa e seleciona texturas mais nítidas (−1), mesmo com DLSS desligado. Com DLSS ativo, também restaura o detalhe completo das texturas. A nitidez adicional pode aumentar a carga da GPU e a cintilação à distância. Equilibrado restaura o ajuste neutro sem mudar a resolução. Nenhuma opção ativa reconstrução ou geração de quadros nem altera o HDR. Confira todas as diferenças antes de confirmar. Personalizado abre Gráficos.
4. Digite um novo nome e escolha Criar para registrar as preferências portáteis. Selecione um perfil para aplicar, exportar ou remover. Digite outro nome antes de duplicar, renomear ou importar. Exporte para um JSON novo. Importe apenas perfis de confiança. A versão 1 guarda unidades, ajustes reconhecidos de textura e escala, contador e tela de abertura. Os perfis aceitam resoluções de cena 16:9 e ultrawide reconhecidas pelo renderer, inclusive 2560 × 1080 e 3440 × 1440. A prévia avisa quando a resolução salva difere da saída atual. Contas, caminhos e saves ficam de fora. Padrões remove as chaves cobertas. Confira a prévia. As cópias ficam junto aos arquivos alterados com sufixo .bak. Feche jogo e launcher antes de restaurar uma cópia.
5. Em Tela, escolha unidades e reinicie o GT7 pelo Turismo7. Automático segue o idioma do jogo. O GT7 usa seus próprios arredondamentos e símbolos. O torque também seleciona as unidades das molas. A velocidade segue o idioma do jogo. Compare os valores do mesmo carro antes e depois. Informe a tela, idioma, valor anterior e novo valor.
6. Para voltar à instalação estável, feche esta cópia e abra o launcher anterior. Não instale este experimento como atualização.

### Teclado virtual (FIX-SGT-476)

Na IME-Trace, procure DIAG-SGT-477 em stderr.log. O evento ime first_draw confirma que a camada corrigida chegou ao fim do primeiro desenho. O evento keyboard open indica apenas a abertura do serviço de teclado. A caixa de diálogo tem eventos próprios.

Abra um campo de texto, digite e cancele. Reabra imediatamente, confirme o texto e volte ao menu. Repita com o controle e verifique se a navegação volta a funcionar ao fechar o teclado.

### Gráficos inteligentes e Compatibilidade (FEAT-RT-207)

Abra Gráficos → Explorar. Compare Qualidade nativa, Equilibrado e Qualidade máxima com os ajustes salvos. A recomendação considera o adaptador Vulkan selecionado, a saída planejada, a reconstrução e as texturas. Não há estimativa de ganho de FPS. Se o plano nativo estiver bloqueado, confira Tela. Personalizado abre os controles manuais. Revise e confirme as alterações antes de salvar. Reinicie o GT7 para usá-las.

Selecione **Compatibilidade** para ver recurso, estado e evidência. Volte por **Visão geral**. Reabra Explorar depois de alterar drivers, arquivos ou telas. A matriz usa o adaptador selecionado e lista o HDR do Windows por monitor. A extensão Vulkan, a preferência de HDR e a saída HDR são verificações diferentes. A presença das bibliotecas não confirma o funcionamento. Em caso de dependência ausente, confira os requisitos. Um adaptador incompatível não pode executar a tecnologia indicada. A matriz não instala nem ativa recursos.

As linhas da última execução usam a inicialização monitorada mais recente do GT7 no log local da Foundation. Render e Present indicam renderização e apresentação separadamente. Uma amostra pode corresponder a um menu ou transição. Uma consulta habilitada não comprova quantos quadros foram gerados. Falta de evidência, rotação de logs e uma nova partida em andamento podem deixar essas linhas sem confirmação. Feche o jogo e reabra Explorar.

### Predefinição salva (FEAT-RT-206)

Confira Gráficos → Renderização → Nitidez das texturas. O painel destaca as últimas mudanças nesta sessão do launcher. Equilibrado só ajusta a filtragem e pode coincidir com Qualidade nativa. Sua seleção vale para a sessão. Personalizado indica que nenhuma predefinição completa corresponde aos ajustes. Reinicie o GT7 para aplicar as mudanças. Após o encerramento monitorado, a última sessão mostra o LOD de textura informado pelo renderer. O LOD neutro pode ficar sem confirmação.

### Conferência do adaptador

O ponto marca o adaptador Vulkan selecionado. Se houver vários adaptadores no modo Automático, escolha um em Tela para obter recomendações. Vulkan 1.3 e suporte à cadeia de apresentação (swapchain) são pré-requisitos. O suporte a metadados HDR independe do modo de tela ativo no Windows. A espera de apresentação é opcional. Se a resolução atual de renderização superar a saída, o painel a preserva. Confira Tela antes de importar um perfil de outro monitor.

### Diagnóstico local

Na cópia Foundation-Quality, abra Configurações → Visão geral, selecione uma recomendação ou aplique um perfil salvo e confira as diferenças. Você pode cancelar. O launcher registra essas ações mesmo sem abrir o GT7. Consulte `logs/CUSA24769/foundation.log`. Cada ação tem um identificador. Um código local representa o nome do perfil. A releitura verifica as preferências salvas no arquivo.

- `cancelled`, `no_change` e `blocked` indicam cancelamento, ausência de mudanças e bloqueio.
- `saved_verified` indica que as chaves solicitadas foram conferidas após salvar. `readback_failed` indica divergência.
- Compare `settings` com a próxima partida para verificar as preferências cobertas. `requested` mostra a configuração solicitada. `observed` resume as evidências disponíveis após o encerramento monitorado do jogo. A última área de exibição nas primeiras 12 mil linhas do log pode corresponder a um menu ou transição. Um buffer pode ter tamanho diferente da cena.
- `unverified` indica evidência insuficiente. Uma mensagem de inicialização não comprova geração de quadros nem ganho de desempenho. O log gira a partir de 1 MiB, com até 20 arquivos anteriores. Revise o conteúdo antes de compartilhar.
