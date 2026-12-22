# Independência não comprovada

A suíte e o build parcial Linux rodaram em sandbox com rede restrita. Nenhum teste instrumentou todas as conexões do processo nem bloqueou seletivamente a infraestrutura antiga. O teste test_no_legacy_repository_in_active_build inspeciona a organização antiga nos workflows, .gitmodules e scripts do primeiro nível de ci. Não cobre bibliotecas carregadas em runtime.

Repita em Windows limpo com logs DNS e de saída, bloqueando os destinos de origem identificados inclusive caminhos de repositórios em hosts compartilhados. Preserve acesso às bibliotecas públicas necessárias. Resolva submódulos, compile, instale, inicie, carregue o jogo, teste recursos e atualize por ZIP. Registre tentativas bloqueadas e compare com uma execução de controle. Qualquer chamada indispensável impede aprovação.
