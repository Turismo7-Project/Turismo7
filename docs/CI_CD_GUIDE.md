# Automação

O PR usa pr-compile.yml para testar o empacotamento, a política de versões e compilar as partes afetadas. A execução manual de ci-package-release.yml para turismo7-independent exige permissão de escrita em Actions. O erro 403 no disparo foi resolvido após reconexão. Os disparos manuais 50987146274 e 50988314230 foram aceitos. O gatilho automático por push ainda não foi confirmado.

Após aprovação da revisão, execute o build de produção no commit da tag e confira o run_id. publish-release.yml requer disparo manual, tag v1.0.0, repositório oficial, geração correta, manifesto e SHA-256. O comando de criação usa --draft. A validação do download de rascunho e a inclusão de todas as fontes correspondentes continuam pendentes. Não executar publicação nesta etapa.

## Compilação automática da branch (FEAT-RT-299)

Cada push em turismo7-independent aciona Turismo7 development. O workflow reutiliza ci-package-release.yml da mesma revisão com acesso de leitura, sem repassar credenciais de assinatura. Uma revisão mais recente cancela o processamento anterior. Confira Actions → Turismo7 development e o SHA do commit. Se todas as etapas passarem, baixe Turismo7-ci-<SHA> nos artefatos da execução em até sete dias. Este fluxo não cria tag nem publica release.

## Verificação de origem do rascunho (FIX-RT-302)

Antes de criar o rascunho, ci/verify_draft.py compara a resposta da API do GitHub com a revisão, a tag, o ID, o evento, o repositório de origem e o caminho de ci-package-release.yml. Exige execução manual concluída com sucesso. O checksum deve referenciar apenas o ZIP escolhido. O manifesto interno precisa ser idêntico ao externo. O launcher e o renderer são conferidos pelos hashes do manifesto. A rotina não substitui assinatura nem validação funcional.

O actionlint 1.7.7 passou nos cinco workflows. Os seis commits externos fixados foram resolvidos pela API. Na consulta, o GitHub listou quatro workflows próprios na branch padrão. independent.yml está apenas na branch de desenvolvimento. A ausência de checks do push não tem causa confirmada. A consulta administrativa de políticas retornou HTTP 403. O run 50988314230 estava em fila sem jobs nem implantação aguardando aprovação.
