# Turismo7 2.0.0

## English

The redesigned launcher brings setup, controls and graphics together. Choose kg or lb separately from the game language. This release also adjusts keyboard reopening and texture filtering on supported surfaces.

**Update safely.** Close the game and server. Back up your installation and profiles, then use the Windows x64 ZIP with the updater or extract it into a separate writable folder. Keep your previous copy for rollback. You supply the game files. Keep the entire user/accounts folder private and together when backing up. Local accounts belong to that installation.

**Experimental multiplayer.** Start with up to four players. The host creates the lobby and sends a separate invitation privately to each guest. Copy the first code and use New code for each additional guest. Guests use a separate installation with an empty file named Turismo7-LAN-Guest.txt beside Turismo7.exe and enter their invitation. Use trusted players only. Direct UDP exposes your IP address to peers. Hybrid mode still uses Cloudflare for coordination and relays traffic when necessary. Open Online → Network monitor to check latency and route.

The shared relay requires a host configuration supplied by the operator. No private access or analytics credentials are included. Operators can configure their own account ID and read-only analytics token on separate lines in user/cloudflare-analytics.txt. Missing usage data does not mean zero consumption. The optional local relay requires .NET 10. Simulated sessions do not establish reliability between homes or at the 16-player limit.

## Português brasileiro

O launcher renovado reúne configuração inicial, controles e gráficos. Escolha kg ou lb independentemente do idioma do jogo. A versão também ajusta a reabertura do teclado e a filtragem de texturas em superfícies compatíveis.

**Atualização segura.** Feche o jogo e o servidor. Faça uma cópia da instalação e dos perfis. Use o ZIP para Windows x64 no atualizador ou extraia em outra pasta com permissão de escrita. Guarde a cópia anterior para voltar de versão. Os arquivos do jogo ficam por sua conta. Preserve a pasta user/accounts inteira em um backup privado. As contas locais pertencem àquela instalação.

**Multiplayer experimental.** Comece com até quatro jogadores. O anfitrião cria a sala e envia um convite privado por convidado. Copie o primeiro código e use Novo código para cada convidado adicional. Cada convidado usa uma instalação separada com um arquivo vazio chamado Turismo7-LAN-Guest.txt ao lado de Turismo7.exe e insere o convite. Jogue com pessoas de confiança. A conexão UDP direta revela seu IP aos participantes. O modo híbrido ainda usa a Cloudflare para coordenar a sessão e retransmitir dados quando necessário. Consulte a latência e a rota em Online → Monitor de rede.

O relay compartilhado exige configuração do anfitrião fornecida pelo operador. O pacote não inclui credenciais privadas de acesso ou de análise. O operador pode informar o ID da própria conta e um token de leitura de métricas em linhas separadas em user/cloudflare-analytics.txt. A ausência de dados não significa consumo zero. O relay local opcional requer .NET 10. Os testes simulados não garantem estabilidade entre residências ou no limite de 16 jogadores.
