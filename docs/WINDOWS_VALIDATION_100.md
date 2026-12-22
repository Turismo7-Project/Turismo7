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
