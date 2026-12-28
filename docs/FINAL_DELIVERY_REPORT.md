# Turismo7 — INCOMPLETO

[PR em rascunho](https://github.com/Turismo7-Project/Turismo7/pull/3) para main. Base v2.0.1 d38130f8777c22bd7073cd52d031d93886412018. Não existe commit final aprovado, tag ou release do relançamento.

| Commit remoto de implementação | Resultado |
|---|---|
| ba0ed4040ce2bb3c4c407dd6b1794e45d991e6c9 | Versão 1.0.0, manifesto, prevenção de downgrade e referência oficial de consulta |
| b64d6ed7903b76ce2ddc1b9cb65b45a345efa8d8 | Assinatura com identidade fornecida, testes de PR e rascunho |
| 40cf6fdae1b68f4e0c26b07436a9ecda34c22941 | Política isolada e testes de regressão |

Para reproduzir o inventário de arquivos criados e modificados, execute git diff --name-status v2.0.1...HEAD. Nenhum arquivo rastreado removido. Nenhuma biblioteca nativa substituída. Autoria e licença preservadas.

A [base](BASELINE_REPORT.md) tem backup local e restauração Git confirmada. A [compilação](BUILD_GUIDE.md) produziu o conversor Linux. Os [testes](QA_REPORT.md) cobrem CLI, scripts e política de versão. O zip de produção, instalador, sessão com jogo, migração, atualização e recuperação em Windows permanecem sem aprovação. Não há ganhos de desempenho comprovados ou evidência de assinatura válida.

A [auditoria](AUDIT_REPORT.md) e a [independência](INDEPENDENCE_REPORT.md) permanecem parciais. Consulte [segurança](SECURITY_REPORT.md), [licenças](LICENSE_AUDIT.md), [migração](MIGRATION_GUIDE.md), [rollback](ROLLBACK_GUIDE.md) e [pendências](TASK_TRACKER.md). Nenhuma aprovação final, publicação, remoção de release ou exclusão de tag.

## Nova rodada de desenvolvimento

| Revisão | Implementação |
|---|---|
| b1e505532 | Gatilho de desenvolvimento sem segredos de assinatura |
| cfae1d469 | Compilação e testes com filtro Linux de sockets |
| 06ee534be | Migração por cópia verificada e testes de conflito e recuperação |
| fa406119d | Validação sem rede no fluxo Linux do Actions |
| 6be8ba775 | Ferramentas de compilação cruzada e arquivo local de revisão |

O push e o disparo manual funcionaram após reconexão. As execuções [50987146274](https://github.com/Turismo7-Project/Turismo7/actions/runs/50987146274) e [50988314230](https://github.com/Turismo7-Project/Turismo7/actions/runs/50988314230) estavam na fila sem jobs durante esta rodada. A segunda usa fa406119d. A revisão seguinte acrescenta ferramentas de diagnóstico, sem alterar o launcher compilado. Ainda não existe evidência de pipeline aprovado.

### Resultados locais

- 67 testes Python, oito verificações de versão e nove testes CTest passaram com sockets IP bloqueados. O launcher compilou em C# 5 para Windows x64 com 30 fontes e 12 recursos. Metadados ProductVersion e FileVersion iguais a 1.0.0.
- Cinco cenários de cópia de dados passaram em duas execuções. A segunda usou o launcher antigo preservado e o novo compilado localmente. O manifesto de destino e os dados eram de teste. A execução real em Windows continua pendente.
- O backup em /workspace/Turismo7-backup reúne 48 arquivos das oito releases, metadados e histórico Git. Revalidados 16 ZIPs e 1.828 hashes internos. [Inventário e hashes](RELEASE_ASSETS.sha256). O armazenamento é temporário. Nenhum arquivo foi excluído do GitHub.

| Arquivo local de revisão | SHA-256 |
|---|---|
| Turismo7.exe | ef91ad65864b42fc1f3e168a8aa9da29654f3ac1b0f3309ecb8ef7c6f090e458 |
| review.zip de 6be8ba775 | 08c9e6fc9c0574f8442e4674c4c384318d30895c2dac1ed0bf043ddaf6415cfe |

O ZIP de revisão contém 52.941 entradas verificadas. Os 51 gitlinks foram conferidos com o manifesto histórico. Nenhum desses dois artefatos é um pacote de instalação aprovado. O executável não foi assinado. Permanecem os bloqueadores P0 e P1 descritos na auditoria. Não há autorização de publicação.

## Atualização de integridade — FIX-RT-303

A revisão 2f361cabe protege a cópia de perfis e saves contra arquivos parciais e verifica o backup antes de aplicar o ZIP. A revisão 8c55e279b inclui o teste isolado dos métodos C#. A bateria mais recente consta em [QA_REPORT.md](QA_REPORT.md). O launcher local de diagnóstico em rt303/Turismo7.exe tem SHA-256 a576c18bbc11f72a554059b9cf223b848538b51715cf79f165f28e6e86ca8eb8. Os hashes da rodada anterior são históricos. Os dois runs manuais anteriores não cobrem esta alteração. A validação da revisão atual em Windows continua obrigatória.
