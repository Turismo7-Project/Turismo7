# Turismo7 1.1

Release estável para **Windows x64**, focada em **Gran Turismo 7 1.71 (CUSA24769)**. O launcher mantém a identidade do Turismo7, o inglês dos Estados Unidos como padrão e a opção de Português (Brasil).

## Mudanças

A integração da [build oficial #232 do RyGT](https://github.com/RyGT-Team/RyGT/actions/runs/49852070940) incorpora três correções de Miichi5 para o GT7.

- **FIX-GT7-274:** adia a mudança de resolução interna até a sessão de pista abrir, evitando o zoom temporário do menu ao usar um upscaler. [PR #353](https://github.com/RyGT-Team/RyGT/pull/353)
- **FIX-GT7-273:** corrige os dados de profundidade e câmera usados pelo FSR 3.1 e reinicia o histórico temporal em cortes de câmera e mudanças bruscas de cena. [PR #352](https://github.com/RyGT-Team/RyGT/pull/352)
- **FIX-GT7-271:** corrige casos em que o relógio da corrida avançava devagar com a geração de quadros do FSR em telas a 60 Hz. [PR #351](https://github.com/RyGT-Team/RyGT/pull/351)

## Instalação e validação

Extraia o ZIP para uma pasta gravável e abra **Turismo7.exe**. Use a aba de instalação para configurar sua própria cópia do jogo. Se for atualizar uma instalação, faça o backup dos seus saves e perfis antes de copiar os arquivos. [Manual de pista](https://github.com/ms-fastt/Turismo7/blob/v1.1.0/docs/GUIA.md)

O usuário verificou as transições em **2560 × 1080** na **RX 5500 XT** com o perfil habitual, que mantinha FSR e geração de quadros desligados. Os testes do FSR citados acima são os dos autores das correções. A compilação e os hashes dos arquivos distribuídos são identificados no manifesto. Código-fonte, licenças e avisos de terceiros acompanham a release.
