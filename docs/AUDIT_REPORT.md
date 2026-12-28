# Auditoria parcial

Inventário inicial de 3.377 entradas Git. C++ e CMake no conversor, runtime e renderer, C# no launcher, PowerShell e Python na distribuição. O servidor inclui binários e scripts de rede. O histórico de todas as dependências e os recursos embutidos ainda não foram auditados integralmente.

| Prioridade | Evidência | Ação necessária |
|---|---|---|
| P0 | Sem produção Windows x64 validada ou sessão com Vulkan | Executar build e ensaios em equipamento compatível |
| P0 | Scripts de origem ainda contêm APIs externas | Isolar seus consumidores e validar execução com bloqueio |
| P1 | Redistribuição de DLLs, recursos e fontes sem revisão completa | Conferir procedência e obrigações antes de distribuir |
| P1 | ZIP local confia no hash fornecido pelo usuário | Verificar origem e assinatura no Windows |
| P2 | Há documentação antiga de automação externa | Conciliar exemplos com a arquitetura vigente |
