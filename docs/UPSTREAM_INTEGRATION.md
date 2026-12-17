# Incorporar melhorias do upstream

O remoto `upstream` aponta para o [RyGT](https://github.com/RyGT-Team/RyGT) e serve para leitura. O remoto `origin` destina-se ao projeto Turismo7. Verifique que `git remote get-url --push upstream` retorna `disabled://upstream` antes de trabalhar com o repositório original.

1. Atualize a referência com `git fetch --no-tags --no-recurse-submodules upstream development`. Compare a build oficial com a última revisão integrada, registrada nas [notas da versão](RELEASE-1.1.2.md). Use `upstream-baseline-228` para identificar a origem inicial do projeto.
2. Leia o diff, a licença e os testes da alteração selecionada. Preserve nomes de arquivos de configuração, identificadores de serial, nomes de módulos, ABI, símbolos e formatos de dados.
3. Integre a alteração isoladamente, preserve autoria e procedência e adapte os textos apresentados ao jogador à identidade do Turismo7. Rode os testes correspondentes.
4. Registre a origem e o efeito sobre os componentes em `IMPLEMENTATION_STATUS.md` e `VALIDATION_REPORT.md`.

A `main` atual começa com um snapshot do código. Consulte o [histórico anterior](https://github.com/ms-fastt/Turismo7-arquivo/tree/codex/backup-main-before-owner-only-history)
para verificar a autoria e as alterações antigas. As tags publicadas apontam para as revisões usadas nas respectivas releases.
Para comparar a próxima atualização oficial, use `git log c999da42fd85df9a67bc023c27913c65e142bd62..upstream/development`.
Selecione as correções que interessam ao Turismo7, aplique cada patch à árvore atual e registre o autor original
e o link do commit no registro da integração. Atualize a revisão usada nessa comparação quando uma integração for concluída.

O renderer está no mesmo repositório e seus submódulos seguem os gitlinks do commit. As instruções históricas de desenvolvimento permanecem em [docs/dev](dev) e [renderer/AGENTS.md](../renderer/AGENTS.md).

Os identificadores técnicos fazem parte da compatibilidade. Preserve as rotas `/rygt/`, os cabeçalhos `X-RyGT-*`, o serviço de contas, a leitura de convites antigos, os nomes legados que o launcher reconhece e as variáveis `RYGT_*`, `SHADGT_*` e `SHARED_*`. Preserve também os símbolos e nomes de código usados por outros módulos e pelos patches do upstream. Os créditos e a procedência permanecem nos [avisos de terceiros](../THIRD_PARTY_NOTICES.md) e no histórico das integrações.

Os alvos `ryty` e `ryty-gui`, o caminho `renderer/ryty_gpu/`, a opção `--rytynet` e os arquivos `ryty-input.ini` e `ryty-wheel.ini` são usados pela compilação, pelos patches ou por perfis existentes. O pacote para Windows apresenta o conversor como `Turismo7Converter.exe` e distribui a ponte de rede como `libTurismo7Net.prx`. O site e o launcher compartilham o mesmo serviço e a mesma derivação de chave para que uma conta existente funcione nos dois clientes.

Ao integrar um patch que mexa nos caminhos abaixo, aplique a alteração ao caminho atual do Turismo7. Use o histórico do Git para localizar a renomeação.

| Caminho no upstream | Caminho no Turismo7 |
| --- | --- |
| `core/libs/prx/libRytyNet/` | `core/libs/prx/libTurismo7Net/` |
| `RytyNetBridge.cpp` e `RytyNetBridge.hpp` | `Turismo7NetBridge.cpp` e `Turismo7NetBridge.hpp` |
| `core/libs/metal/RytyMetal*.{h,m,mm}` | `core/libs/metal/Turismo7Metal*.{h,m,mm}` |
| `renderer/tests/test_ryty_app0.cpp` e `test_ryty_config.cpp` | `renderer/tests/test_turismo7_app0.cpp` e `test_turismo7_config.cpp` |

O alvo CMake `libRytyNet`, sua identidade para o cálculo de NIDs e os símbolos da ponte continuam com os nomes originais para que runtimes e módulos existentes possam conversar. O conversor continua procurando o executável `ryty` nas compilações de desenvolvimento, e o launcher aceita o nome antigo do utilitário de volante ao abrir uma instalação legada.

As referências a `RyGTS` encontradas após a limpeza têm usos específicos:

| Referência | Onde é usada |
| --- | --- |
| `RyGTS.exe` e `ProductName` igual a `RyGTS` | Identificação, migração e restauração do launcher legado em `OldLaunchers`. |
| Prefixo `RyGTS-` | Leitura de nomes de pacotes antigos e de seus manifestos. |
| Prefixo `RYGTSW1` | Metadados que o renderer grava e a aba Advanced lê. |
| Nomes nos guias e patches históricos | Proveniência das alterações e referência para futuras integrações. |

Nas mensagens e nos documentos atuais, use Turismo7 como nome do produto. No online, mantenha a identidade de protocolo do servidor, incluindo o valor `RyGTServer` em `/rygt/status`, as rotas, os cabeçalhos e o serviço de contas compartilhado.

## Histórico das correções publicadas

- Turismo7 1.1.0 — [build 232](https://github.com/RyGT-Team/RyGT/actions/runs/49852070940), com as correções de Miichi5 para [resolução interna](https://github.com/RyGT-Team/RyGT/pull/353), [histórico temporal](https://github.com/RyGT-Team/RyGT/pull/352) e [relógio de corrida](https://github.com/RyGT-Team/RyGT/pull/351).
- Turismo7 1.1.2 — [build 236](https://github.com/RyGT-Team/RyGT/actions/runs/49931572398), com as correções de [liberação de mapeamentos](https://github.com/RyGT-Team/RyGT/pull/310), [reuso de identificadores](https://github.com/RyGT-Team/RyGT/pull/311), [captura de diagnóstico](https://github.com/RyGT-Team/RyGT/pull/305) e [sobrecarga do rastreamento](https://github.com/RyGT-Team/RyGT/pull/303).
