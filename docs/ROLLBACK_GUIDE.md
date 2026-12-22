# Recuperação sem sobrescrever a instalação

No diretório de backup, execute em um diretório de destino ainda inexistente.

```sh
sha256sum -c SHA256SUMS &&
git clone --no-checkout base.bundle recuperado &&
git -C recuperado checkout --detach v2.0.1 &&
test "$(git -C recuperado rev-parse HEAD)" = d38130f8777c22bd7073cd52d031d93886412018
```

Compare também com os hashes de BASELINE_REPORT.md. A restauração Git foi verificada em clone bare. A restauração do programa no Windows continua pendente. Feche os processos e preserve a pasta defeituosa para diagnóstico. Extraia o ZIP Windows verificado em pasta vazia. Restaure somente os dados e configurações da cópia anterior correspondente à versão. Nunca sobrescreva saves mais recentes sem preservá-los. Compare hashes e abra o launcher para conferir perfis e caminhos.

Caso a release desapareça, confira tag e commit, use releases.json para reconstruir título, descrição e estado em rascunho, anexe os seis arquivos, baixe novamente e confira os hashes antes de solicitar publicação. Não houve restauração pública.
