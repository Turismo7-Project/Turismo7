# Incorporar melhorias do RyGT

O remoto `upstream` é a origem histórica de leitura. O remoto `origin` destina-se ao projeto Turismo7. Verifique que `git remote get-url --push upstream` retorna `disabled://upstream` antes de trabalhar com o repositório original.

1. Busque as referências do upstream e compare os commits com `upstream-baseline-228` e a branch atual.
2. Leia o diff, a licença e os testes da alteração selecionada. Preserve nomes de arquivos de configuração, identificadores de serial, nomes de módulos, ABI, símbolos e formatos de dados.
3. Integre a alteração isoladamente, adapte as superfícies públicas à identidade Turismo7 e rode os testes correspondentes.
4. Registre a origem e o efeito sobre os componentes em `IMPLEMENTATION_STATUS.md` e `VALIDATION_REPORT.md`.

O renderer está no mesmo repositório e seus submódulos seguem os gitlinks do commit. As instruções históricas de desenvolvimento permanecem em [docs/dev](dev) e [renderer/AGENTS.md](../renderer/AGENTS.md).
