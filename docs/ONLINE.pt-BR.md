# Turismo7 3.0.0 · Online experimental do GT7

[Português](GUIA.md) · [English](GUIDE.md) · [Downloads](https://github.com/Turismo7-Project/Turismo7/releases/tag/v3.0.0)

**O convite conecta ao servidor. A sala é criada dentro do GT7.** Use o mesmo Turismo7 3.0.0 e a mesma atualização do jogo nos dois PCs. Mantenha os dois launchers abertos. A partida completa entre redes diferentes ainda precisa de validação.

**Qual ZIP baixar?** Para jogar sozinho ou criar uma sala, use o pacote principal. O Guest é uma instalação separada para quem recebe o convite. O arquivo vazio `Turismo7-LAN-Guest.txt` identifica o modo convidado. Deixe-o ao lado do executável. O código vai na aba **Conta**. Cada jogador precisa dos próprios arquivos do GT7.

## Anfitrião · pacote principal

1. Configure **Conta** e inicie a hospedagem em **Online**. Para redes diferentes, use **Internet automática** ou um relay compartilhado configurado. Um relay de teste local só verifica o ambiente local.
2. Copie e envie um convite privado novo para cada convidado. Não publique códigos em capturas ou relatórios.
3. Inicie o GT7 pelo launcher. Em **Multijogador → Lobby**, crie uma sala aberta e visível. Confira pista, vagas e restrições. Informe o nome da sala ao convidado.

## Convidado · pacote Guest

1. Extraia o ZIP Guest em uma pasta separada. Confira se `Turismo7-LAN-Guest.txt` está ao lado de `Turismo7.exe`.
2. Cole o convite em **Conta**. Em **Online**, selecione **Testar conexão**.
3. Abra o GT7 pelo launcher, entre no mesmo lobby, remova os filtros, atualize a lista e selecione a sala do anfitrião.

## Onde a conexão parou?

| Sintoma | Próximo passo |
| --- | --- |
| Convite recusado ou sessão encerrada | Confirme a hospedagem e solicite um novo convite. |
| Sem resposta UDP | Confira o modo de conexão e as permissões do aplicativo no firewall dos dois PCs. Mantenha o firewall ativo. |
| Conectado, mas sem sala | Verifique se o anfitrião já criou a sala, se ela está aberta, visível e com vagas. Limpe os filtros nos dois PCs. |
| Sala visível, mas sem largada | Registre separadamente a entrada na sala e o início da corrida. Informe versões, horário, tipo de rede e mensagens dos dois PCs, ocultando dados privados. |

O **Guia do online** também está disponível dentro do launcher.
