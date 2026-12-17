# Turismo7 1.1.2

Atualização para Windows x64 com correções de acesso às salas online e melhorias de memória.

## Online e launcher

- O jogo lê o perfil `CUSA24769.Turismo7.ini` para encaminhar o pedido de entrada ao servidor de salas online. Perfis antigos continuam aceitos.
- O launcher só consulta a latência do servidor salvo depois que a janela está pronta. Isso corrige a falha que podia encerrar o Turismo7 ao abrir com uma conta online configurada.

## Memória e diagnóstico

- O runtime libera mapeamentos de memória em segundo plano com menos contenção e reaproveita o mesmo identificador do Windows para vários mapeamentos do mesmo bloco. A mudança atua no carregamento de dados da pista.
- A compilação de diagnóstico corrige a captura por Shift+F8 em builds otimizadas e reduz a sobrecarga de contadores e verificações de rastreamento.

## Instalação

Use **Configurações → Sobre → Atualizar por ZIP** a partir da versão 1.1.1, com o ZIP x64 e o arquivo de checksums da mesma versão. O launcher faz backup dos saves e perfis e oferece a volta para a versão anterior. [Manual de pista](GUIA.md#4-atualizar-e-preservar-o-progresso)

O servidor online aceitou o pedido de entrada em teste local, e a abertura com um perfil online salvo foi confirmada no PC do usuário. O efeito das mudanças de memória no tempo de quadro da RX 5500 XT ainda precisa ser medido em pista.
