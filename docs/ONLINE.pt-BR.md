# Turismo7 3.1.0 · Online experimental

[Português](ONLINE.pt-BR.md) · [English](ONLINE.md) · [Español](ONLINE.es-ES.md) · [Docs](README.md) · [Windows x64](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.1.0)

[Instalação e saves](GUIA.md) · [Imagem e desempenho](DESEMPENHO.md) · [Shaders](SHADERS.pt-BR.md) · [Online experimental](ONLINE.pt-BR.md)

**Conectado no launcher não confirma uma sala no GT7. A validação entre redes continua pendente.**

1. Os dois jogadores devem usar 3.1.0, a mesma versão do GT7 e contas diferentes. Configure sua cópia legítima antes de hospedar. Nunca compartilhe arquivos de conta, tokens ou saves.
2. Em Online, escolha Hospedar e abra Diagnóstico de rede. A consulta NAT-PMP pede ao gateway IPv4 local apenas a leitura do endereço WAN. Se não responder, o resultado é indeterminado. Uma WAN 100.64.0.0/10 sugere CGNAT. Um endereço privado sugere NAT adicional. O firewall é consultado em modo de leitura. Ativo não significa bloqueado. O diagnóstico não testa todas as regras nem altera portas.
3. Use Internet automática se houver IPv6 compatível nas duas redes ou NAT-PMP com IPv4 público. Hospedar neste modo pode solicitar um mapeamento temporário após confirmação. O relay local é só para teste no mesmo computador. Se não houver rota, troque de anfitrião ou configure um relay compartilhado de confiança.
4. Gere um convite privado por pessoa. O convidado usa Entrar por convite, confirma em Conta e testa a conexão. O anfitrião cria uma sala aberta e visível no Lobby do GT7. O convidado limpa os filtros, atualiza a lista no jogo e repete Testar conexão dentro de 60 segundos, mantendo o jogo aberto.
5. Salas abertas mostra salas visíveis e não fechadas sobre o total ativo. Não garante vagas. A última busca mostra o número de salas na página enviada ao jogador pelo servidor. Não confirma a exibição na tela, uma sala específica ou a largada. Sem busca recente, atualize dentro do jogo. Se houver salas abertas e a busca retornar zero, confira versão, região, filtros e página. O estado de contato autenticado pode incluir uma sessão local. Para provar acesso externo, use um segundo PC em outra rede.
6. Se a sessão cair, tente recuperar a conexão e gere outro convite se necessário. Registre horário, versão, tipo de rota e contagens antes e depois. Nunca publique códigos de convite.

### Relay compartilhado opcional

O pacote inclui a implementação do Worker em tools/relay-worker. Nenhum serviço público é fornecido. O operador precisa de um Worker privado compatível com Durable Objects e WebSockets, configurado com o segredo ACCESS. A implantação é separada e pode ter custos. No anfitrião, importe com Configurar relay um arquivo Turismo7Relay.host fornecido por operador confiável. Linha 1 contém turismo7-pilot.SUBDOMINIO.workers.dev com o subdomínio real em minúsculas. Linha 2 contém o segredo de 32 a 128 caracteres alfanuméricos, hífen ou sublinhado. A cópia local é texto simples. Proteja a pasta, não distribua o arquivo, não o envie ao convidado e não inclua o segredo no Git. A indicação OK valida somente o formato. Selecione relay compartilhado e reinicie a hospedagem. A opção híbrida pode revelar endereços aos participantes que consentem. Use somente relay para evitar troca direta de endereços.
