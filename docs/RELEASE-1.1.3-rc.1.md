<p align="center"><img src="https://raw.githubusercontent.com/ms-fastt/Turismo7/v1.1.3-rc.1/assets/turismo7/wordmark.png" alt="Turismo7" width="460"></p>

# Turismo7 1.1.3-rc.1

**Windows x64 · Release candidate** · [Português (Brasil)](#português-brasil)

[1.1.2 remains the stable release](https://github.com/ms-fastt/Turismo7/releases/tag/v1.1.2). For testing, extract **Turismo7-1.1.3-rc.1-Windows-x64.zip** into a separate folder. Verify the ZIP against **Turismo7-SHA256.txt**. Use your own game files.

### Choose your weight unit

Open **Settings → Display → Weight unit**, just below Game language. Select **Kilograms (kg)**, **Pounds (lbs)** or **Automatic (game language)**. Restart GT7 through Turismo7. The game converts the displayed value and label together. The setting leaves vehicle physics and other units unchanged. It targets GT7 1.71 and falls back to automatic if the expected layout is unavailable.

### Check how frames reach the display

Set the log level to **Info** before starting the game. Search for `Graphics APIs` in `logs/CUSA24769/stdout.log`. The `render` field identifies Vulkan rendering. The `presentation` field shows Vulkan or DXGI for hybrid HDR10. The message repeats when the output is recreated. This diagnostic does not change HDR or frame generation.

When reporting an issue, include the screen, language and weight selection, or the relevant log line and HDR setting. Remove personal information first.

## Português (Brasil)

**Windows x64 · Versão candidata**. A [1.1.2 continua estável](https://github.com/ms-fastt/Turismo7/releases/tag/v1.1.2). Para testar, extraia **Turismo7-1.1.3-rc.1-Windows-x64.zip** em uma pasta separada. Confira o ZIP com **Turismo7-SHA256.txt** e use seus próprios arquivos do jogo.

### Escolha a unidade de peso

Acesse **Configurações → Tela → Unidade de peso**, logo abaixo de Idioma do jogo. Escolha **Quilogramas (kg)**, **Libras (lbs)** ou **Automático (idioma do jogo)**. Reinicie o GT7 pelo Turismo7. O jogo converte o valor exibido e o símbolo juntos, preservando a física e as demais unidades. O recurso foi desenvolvido para o GT7 1.71. Caso a estrutura esperada não seja encontrada, o jogo mantém a seleção automática.

### Confira como os quadros chegam à tela

Selecione o nível de log **Info** antes de iniciar o jogo. Procure `Graphics APIs` em `logs/CUSA24769/stdout.log`. O campo `render` indica a renderização em Vulkan. O campo `presentation` indica Vulkan ou DXGI no HDR10 híbrido. A mensagem se repete quando a saída é recriada. O diagnóstico preserva o HDR e a geração de quadros.

Ao relatar um problema, informe a tela, o idioma e a unidade escolhida ou envie a linha relevante do log e a configuração de HDR. Remova dados pessoais antes de compartilhar.
