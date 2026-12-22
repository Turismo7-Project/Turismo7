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

Para incluir também as referências remotas do bundle no clone de recuperação, use na raiz do backup:

```sh
git -C restore.git fetch ../base.bundle 'refs/remotes/origin/*:refs/remotes/origin/*'
git -C restore.git fsck --full
git -C restore.git rev-parse v2.0.1
```

O primeiro fsck do clone bare indicou dois commits sem referência local. Após importar as referências remotas, o fsck terminou sem mensagens e a revisão da tag coincidiu com d38130f8777c22bd7073cd52d031d93886412018. Para as demais versões, consulte RELEASE_ASSETS.sha256 e releases.json. Os pacotes estão em archive/<tag>/ exceto os da base, mantidos na raiz.
