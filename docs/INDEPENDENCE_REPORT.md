# Independência não comprovada

A suíte e o build parcial Linux rodaram em sandbox com rede restrita. Nenhum teste instrumentou todas as conexões do processo nem bloqueou seletivamente a infraestrutura antiga. O teste test_no_legacy_repository_in_active_build inspeciona a organização antiga nos workflows, .gitmodules e scripts do primeiro nível de ci. Não cobre bibliotecas carregadas em runtime.

Repita em Windows limpo com logs DNS e de saída, bloqueando os destinos de origem identificados inclusive caminhos de repositórios em hosts compartilhados. Preserve acesso às bibliotecas públicas necessárias. Resolva submódulos, compile, instale, inicie, carregue o jogo, teste recursos e atualize por ZIP. Registre tentativas bloqueadas e compare com uma execução de controle. Qualquer chamada indispensável impede aprovação.

## Ensaio Linux FEAT-RT-300

Os logs offline.log e offline2.log registram a negação de sockets IP e a execução das três suítes. Os filtros de ci/offline-run.c permitem sockets locais Unix. Ferramentas provisionadas antes do ensaio. O launcher também foi compilado sob o filtro. Essa evidência cobre apenas o escopo do build local e dos testes, sem validar provisionamento Windows, bibliotecas PRX ou tráfego do jogo. As rotas /rygt/p2p, /rygt/time e /rygt/invite têm manipuladores em server/Turismo7Server.cs. O prefixo legado por si só não identifica um servidor externo.
