# Turismo7 1.1.1

Release estável para **Windows x64**, com atualização local do launcher por ZIP.

- **Atualizar por ZIP** em **Configurações → Sobre → Atualizações** confere o ZIP, seu SHA-256 e o manifesto antes de trocar os arquivos.
- O launcher copia os saves e perfis para `update/zip-…/player-data/`. A opção **Voltar à versão anterior** restaura os arquivos do programa e preserva as configurações e o progresso atuais.
- Se a instalação for interrompida ou o launcher anterior não oferecer o botão, abra `update/Turismo7-Recovery.exe` na pasta da instalação.

Para instalar a partir da 1.1, feche o jogo e o launcher, faça uma cópia de segurança e siga os passos de atualização manual do [Manual de pista](https://github.com/ms-fastt/Turismo7/blob/v1.1.1/docs/GUIA.md#4-atualizar-e-preservar-o-progresso). A partir da 1.1.1, baixe o ZIP x64 e o arquivo `Turismo7-SHA256.txt` da mesma release para usar o atualizador local.

O usuário validou a atualização por ZIP e a volta à versão anterior. Os testes também cobriram checksum incorreto, interrupção durante a instalação e preservação de um save mais recente depois de voltar à versão anterior. O renderer conserva as correções oficiais do RyGT #232 da [versão 1.1](https://github.com/ms-fastt/Turismo7/releases/tag/v1.1.0).
