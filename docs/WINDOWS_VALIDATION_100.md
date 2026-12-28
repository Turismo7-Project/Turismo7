# Turismo7 1.0.0 — ensaio local de 22/12/2026

Pacote de desenvolvimento Windows x64, perfil Release, canal ci. Não publicar nem instalar sobre a 2.0.1. Use apenas uma pasta vazia e separada. O ZIP não contém o jogo.

A branch turismo7-independent deriva de v2.0.1 (d38130f8777c22bd7073cd52d031d93886412018). Launcher, runtime, renderizador e ferramentas foram compilados localmente na revisão 9eab02a8ebd079f50440fc34441828ed9fed8b5c. A ampliação dos testes de migração é local e não faz parte dessa revisão.

## Evidências

- ZIP de 183049842 bytes, 246 arquivos. Integridade ZIP e 245 hashes internos conferidos após extração.
- SHA-256 do ZIP ce59e116620ff4402aeb89696f2cb530d67a931c430d9fc6d96aa46775107af8
- Fontes de revisão interna com 52945 entradas verificadas. SHA-256 2458e7a5d8bd29abaee1965cdc2d05b52773632ed26a9d24e8510a3316d3902d.
- 611 verificações do launcher e 103 de configuração GT7 aprovadas. Testes de logs e escala aprovados. Python com 72 aprovações e um teste ignorado. Oito verificações de versão e testes de backup aprovados.
- 16 cenários de migração passaram com executáveis e manifestos extraídos da versão oficial e do ZIP de teste. Dados de jogador sintéticos. Os seis casos novos verificam alteração de cada executável e divergência de geração, versão, perfil e plataforma.
- A interface gerou capturas de início, gráficos, online e opções avançadas em modo snapshot. A captura online não exercita o multiplayer.
- Busca ASCII e UTF-16LE por rygt-team/, rygt.net, rygt.org, rygt.com, rygt.dev e rygt.github.io no ZIP só encontrou rygt-team/ em AUTHORS.md e THIRD_PARTY_NOTICES.md. Créditos preservados. Há scripts históricos no repositório com referências antigas.

## Antes de promover

Testar jogo e Vulkan com dados isolados, desempenho, LAN e multiplayer, restauração integral de perfis, atualização interrompida e rollback. Verificar conexões com bloqueio seletivo de serviços antigos. Concluir revisão dos scripts legados, licenças, assinatura, dependências e segurança. Revalidar a revisão final e os checks do PR 3. Não houve publicação, exclusão de versões ou alteração da instalação estável.

## FIX-RT-305 — Ensaio de atualização e execução

O proprietário relatou funcionamento normal. O hash do executável testado coincidiu com o launcher 9eab02a8. As duas sessões registraram retorno EBADF em leituras. O runtime prevê esse retorno para descritores abertos só para escrita, mas o modo de cada arquivo não foi verificado. O cache de pipeline inicialmente ausente foi criado. A sessão mais recente registrou fallback de Mailbox para FIFO, funções de captura incompletas, XML de troféus ausente e falha no cálculo de deslocamento do shader 0x40d317f7. Não houve indicação explícita de falha fatal nos logs examinados. Verificar troféus com arquivos próprios e reproduzir o shader antes da promoção. Não inferir FPS, HDR ou multiplayer a partir desses logs.

Em cópia isolada, o atualizador do launcher 9eab02a8 processou um ZIP local no formato de distribuição. Uma exceção simulada ao instalar BUILD_INFO.txt acionou recuperação. O reparo seguinte restaurou o arquivo do pacote. O rollback recuperou o conteúdo anterior sem apagar a alteração posterior do save sintético. Não foi simulado corte de energia.

A suíte Python passou em 73 testes e o teste de símbolos inicialmente ignorado passou separadamente com o GCC fixado. O validador de rascunho verificou o inventário do pacote CI e rejeitou conteúdo extra ou divergente. O executável local não tem assinatura Authenticode. Faltam execução sob bloqueio seletivo, revisão de licenças e dependências, validação online e build da revisão de publicação. Os pacotes locais não devem ser anexados à release.

Reexecução com GCC no PATH do processo de teste, 74 de 74 testes aprovados em uma única execução. O actionlint não apontou erros nos fluxos de compilação e rascunho.
