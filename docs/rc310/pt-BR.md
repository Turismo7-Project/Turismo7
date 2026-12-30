# Turismo7 3.1.0 RC2 · Guia de homologação

**Uso local, Windows x64.** A versão pública continua em 3.0.0. Esta candidata ainda não está homologada.

## Instalação e recuperação

1. Extraia o pacote completo em pasta nova e gravável. Não mescle com outra instalação. Confira o SHA-256 do ZIP com Get-FileHash e compare com o arquivo externo.
2. Use Windows x64, driver atualizado com Vulkan 1.3 e suporte à apresentação. O relay local requer o runtime .NET 10 x64. O DLSS depende de uma GPU NVIDIA compatível e dos componentes disponíveis. Não há mínimo de VRAM ou taxa de quadros garantida.
3. Abra Turismo7.exe, selecione Português brasileiro e indique sua cópia legítima do GT7 em Instalação. Use a pasta do jogo compatível, aguarde o preparo e confira a versão detectada. A referência local é CUSA24769 1.73. O pacote não inclui jogo, credenciais, saves ou cache de outro usuário.
4. Para usar seu progresso, feche o jogo e os launchers. Guarde uma cópia externa de user/savedata. Copie somente o diretório do título correspondente para user/savedata nesta instalação vazia. Nunca substitua um progresso mais recente. Confira identidade, garagem e créditos. Restaure um backup apenas com o jogo fechado e após verificar a cópia.

## Configuração e imagem

Em Visão geral, comece em Automático. Máquinas com pouca margem podem testar Desempenho ou Equilibrado. Compare Qualidade, Ultra, Fidelidade e Fidelidade+ separadamente. Personalizado permite ajustes individuais. Confira a aba Imagem depois de aplicar. O perfil Fidelidade foi preservado. Fidelidade+ exige comparação visual e pode aumentar o uso de VRAM. Não há comprovação de ray tracing, equivalência com PS5 Pro ou um motor TGE independente.

Confira a resolução do monitor e a proporção. Em 2560 × 1080, teste a resolução nativa sem reconstrução, depois FSR e DLSS apenas onde compatíveis. Os menus podem usar um painel 16:9. Verifique texto, bordas, HUD, espelhos e retorno das recompensas. Compare altas luzes SDR em trechos ensolarados e túneis. Para HDR, verifique Windows, tela e jogo. Salve perfis de teclado, controle, volante e gráficos. Exporte Todas as configurações para JSON, altere um ajuste, importe e reinicie. Confira pedais, câmbio e eixos depois de reconectar o volante.

## Shaders, desempenho e Benchmark

Mantenha o cache automático. A primeira abertura pode compilar mais pipelines. O catálogo não garante cobertura de todos os carros e pistas. Não copie caches entre GPUs ou drivers. Registre a primeira execução e repita sem limpar o cache. Evite alterar mais de um parâmetro por vez. A tentativa experimental de traduzir leituras dinâmicas do shader 0xcc0cbf1a foi retirada após falhas de GPU. Ainda falta isolar a instrução responsável.

Inicie o monitor opcional antes do jogo com o comando abaixo. Use -Hardware para amostras adicionais de CPU e motores da GPU a cada três segundos, ou -Last depois de fechar para analisar o último CSV. Ctrl+C encerra o monitor. Os logs locais podem conter caminhos e identificadores. Remova dados privados antes de compartilhar.

O relatório em launcher/Benchmark mede quadros distintos do jogo, excluindo geração de quadros. Separe sessão completa e corrida. O asterisco indica possível demonstração. O monitor em logs/Homologacao calcula P50, P95, P99, 1% Low e 0,1% Low. Os dois últimos usam a média dos tempos mais lentos. Picos incluem pausas. VRAM é memória registrada pelo Vulkan, não utilização total da placa. Compare somente eventos, clima, câmera, hardware, piloto, driver e cache equivalentes.

## Online, conteúdo e suporte

Em Online, escolha Hospedar e gere um convite privado. O convidado deve usar a mesma RC e versão do jogo e selecionar Entrar por convite. Não compartilhe o código publicamente. Confirme conexão e latência, abra o lobby no jogo, crie uma sala e confira sua visibilidade no segundo PC. Remova filtros incompatíveis. Teste entrada, largada, tráfego, reconexão e encerramento. A conexão do launcher não confirma a sala. O teste real entre redes continua pendente.

A loja indisponível retorna cancelamento. Nenhuma compra, autorização ou crédito pago é gerado. Use o Power Pack somente com conteúdo autorizado. A Sophy requer arquivos próprios compatíveis. Sophy 3.0 e a progressão do Power Pack ainda precisam de validação. Se ocorrer tela preta, falha de shader ou perda de dispositivo, preserve stdout.log, stderr.log, setup.log e o CSV antes de reiniciar. Anote pista, carro, horário e última ação.

## Novidades e limites

Windows e convidado no mesmo pacote, perfis portáteis, melhorias de persistência, Benchmark, três idiomas e recuperação de sessão. A RC2 protege pastas de perfil, reduz a frequência de gravação da telemetria e inclui análise de picos. Jogos, serviços, periféricos físicos e desempenho ainda precisam de homologação. Consulte AUTHORS.md, LICENSE, THIRD_PARTY_NOTICES.md e licenses para créditos e licenças.

```powershell
powershell.exe -NoProfile -File .\tools\validation\Monitor-RC.ps1
```

## RC2

O perfil Automático limita os trabalhadores de pré-carga conforme CPU e memória local da GPU. O relatório inclui P50, P95, P99, 0,1% Low e picos acima de 100 ms. Com -Hardware, a memória dedicada do processo depende dos contadores do Windows. Campos vazios indicam que a medição não está disponível.
