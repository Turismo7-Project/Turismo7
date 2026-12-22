# Automação

O PR usa pr-compile.yml para testar o empacotamento, a política de versões e compilar as partes afetadas. A execução manual de ci-package-release.yml para turismo7-independent exige permissão de escrita em Actions. O terminal recebeu HTTP 403 no dispatch. Nenhum check foi informado para a primeira revisão do PR.

Após aprovação da revisão, execute o build de produção no commit da tag e confira o run_id. publish-release.yml requer disparo manual, tag v1.0.0, repositório oficial, geração correta, manifesto e SHA-256. O comando de criação usa --draft. A validação do download de rascunho e a inclusão de todas as fontes correspondentes continuam pendentes. Não executar publicação nesta etapa.
