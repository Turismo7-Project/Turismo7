# Turismo7 · FEAT-RT-354

Base local [3.1.2](https://github.com/Turismo7-Project/Turismo7/tree/750a37d7347a625ccee8f0c2290f6e8bb3263f63), incluindo as mudanças da prévia FEAT-RT-353. Integração seletiva a partir de [RyGT development](https://github.com/RyGT-Team/RyGT/tree/6793381cb849985289890bf2bd45e0740e0085b1). A referência de sincronização geral não foi avançada.

## Decisões

- O Graphics+ oferece três threads para gravar comandos em GPUs NVIDIA compatíveis no monitor. Uma continua sendo o padrão. A configuração avançada explícita tem prioridade. O renderizador verifica se a opção é suportada. As estruturas de gravação, visualização de objetos e tratamento dos comandos são compartilhadas com o caminho de VR.
- O cache distingue shaders pelo conteúdo. Em GPUs AMD as bibliotecas mantêm os módulos vivos até a última utilização. A fila descarta trabalho obsoleto sem descartar uma compilação que um desenho ainda requisita. Os registros de memória e de computação ficam locais.
- O Turismo7 mantém sua interface, os perfis anteriores, a troca de idioma, os arquivos por jogo, a janela de descritores, o processamento de imagem e a identidade do produto. O perfil de volante aceita os 15 campos anteriores e inclui vibração, aderência e centralização nos novos arquivos. Foram mantidos o seletor automático e os perfis manuais.
- O GT7 americano 1.73 recebe a lista de idiomas na cópia intermediária verificada. Uma tabela desconhecida ou ambígua é mantida intacta. A leitura das funções dos botões consulta o registro de opções sem gravar no save.
- Sem alteração de servidor, autenticação, contas, salas, protocolos ou componentes de rede. A leitura local do modelo do carro e do raio das rodas usa o pacote já existente para o retorno de força. A serialização dos dados enviados permanece a original.
- As informações de autoria, licenças, IDs técnicos e nomes internos compatíveis foram mantidos. Os commits abaixo documentam as origens principais e não constituem uma sincronização de todas as mudanças do RyGT.

## Procedência

- [93c0181ce3](https://github.com/RyGT-Team/RyGT/commit/93c0181ce3a4347a5f62fc6fbc99509306613737) · xacidr4inx · FIX-SGT-604: shared shader libraries are keyed by the shader's words
- [835d65b988](https://github.com/RyGT-Team/RyGT/commit/835d65b988ae3290740c32bc1498377eaf063a14) · xacidr4inx · FIX-SGT-609: AMD's driver no longer reads shaders RyGT has unloaded
- [c4cec1f6ed](https://github.com/RyGT-Team/RyGT/commit/c4cec1f6edb2c1c1940ebaac514f0ffbf02ea425) · xacidr4inx · FIX-SGT-585: scrolling through many cars no longer piles up shader builds
- [7a04318549](https://github.com/RyGT-Team/RyGT/commit/7a04318549339d71bb0ca1baf8ce759febd58017) · xacidr4inx · FIX-SGT-572: unused shaders are unloaded when memory runs low
- [fa4c3e444b](https://github.com/RyGT-Team/RyGT/commit/fa4c3e444bcbc705850cf94497f0e4d3c14b24e8) · xacidr4inx · FIX-SGT-573: AMD cards get their work in smaller batches
- [f46453a2ef](https://github.com/RyGT-Team/RyGT/commit/f46453a2ef0a46801fd396e23beec9a9dfc3aa2d) · Sergey Samsonov · fix(renderer): FIX-SGT-587 check compile home policy on hybrid CPUs
- [ce0a0b84d8](https://github.com/RyGT-Team/RyGT/commit/ce0a0b84d8fd77ee79de62e26988410d6bda2855) · xacidr4inx · diag(renderer): DIAG-SGT-596 the memory in use before a crash is in the log
- [77614ce201](https://github.com/RyGT-Team/RyGT/commit/77614ce2010e84db96a99de67ee1ab1edbaf0f66) · xacidr4inx · diag(renderer): DIAG-SGT-601 skipped compute jobs are in the crash report
- [cc1143ab98](https://github.com/RyGT-Team/RyGT/commit/cc1143ab98d98ec7f4470ea8700bd5ddaeda2ab2) · Hugek12 · feat(renderer): DIAG-SGT-580 a page fault's address is named without the GPU markers
- [9fec35c941](https://github.com/RyGT-Team/RyGT/commit/9fec35c9416c8bce913acd2b302214550fafdc24) · xacidr4inx · perf(kernel): PERF-RT-186 a signal on a semaphore wakes only the threads that can go on
- [104bf89e3b](https://github.com/RyGT-Team/RyGT/commit/104bf89e3ba73bd5da2d9d0dbbe7e5a60bbc520a) · Miichi5 · perf(renderer): cache extended-range PictureSets under strict registry generation
- [939f70a8a6](https://github.com/RyGT-Team/RyGT/commit/939f70a8a6e2edca7d2aaffb5c03a4212b33f8fa) · Miichi5 · perf(renderer): skip BufferCache::NoteCpuChange page hashing in native mode
- [6c7e352555](https://github.com/RyGT-Team/RyGT/commit/6c7e352555bbadb72c6b734892fa0faf175de8ea) · xacidr4inx · feat: FEAT-GT7-1311 "Native (Multithreaded)" in the launcher's list of renderers, in both games
- [36e11da256](https://github.com/RyGT-Team/RyGT/commit/36e11da2568e2f892be2ef81adf9df28479c0adb) · xacidr4inx · feat(launcher): FEAT-GT7-1311 one recorder stays the default in both games
- [699f61d41f](https://github.com/RyGT-Team/RyGT/commit/699f61d41fb74de5a63bba5109b8ec5fcb24b1fb) · xacidr4inx · perf(renderer): PERF-SGT-575 the shared passes' draws have as much asked for ahead
- [2bb017ac8a](https://github.com/RyGT-Team/RyGT/commit/2bb017ac8aea798cf1f3c47169fcd2d5243ef3e2) · xacidr4inx · perf(renderer): PERF-SGT-577 what every draw asks and empties lies together
- [66c35fef83](https://github.com/RyGT-Team/RyGT/commit/66c35fef832b1a6da414b64fd5c9e59121ae3185) · xacidr4inx · perf(renderer): PERF-SGT-578 a draw walks its pictures twice less
- [bd0a968c6e](https://github.com/RyGT-Team/RyGT/commit/bd0a968c6e0b8a39922bb6bc3f61ffbefca9147a) · xacidr4inx · perf(renderer): PERF-SGT-579 the short way for draws of a shared pass with any state
- [e7434ebd80](https://github.com/RyGT-Team/RyGT/commit/e7434ebd80f92f9ddf4f227aef39fb52286ae638) · xacidr4inx · perf(renderer): PERF-SGT-583 the short way outside of shared passes too, behind SHADGT_REPEAT_DRAWS=3
- [4f19d48102](https://github.com/RyGT-Team/RyGT/commit/4f19d4810271e7c1f03e65262fde2b8b6695c960) · xup61069 · FEAT-GT7-1312: enable Chinese and Thai in GT7 1.73 language list during Set up
- [4cc0c5dee7](https://github.com/RyGT-Team/RyGT/commit/4cc0c5dee7ac16cfe257ac6aabc6fc23059a1cf8) · Wackyhcky · feat: FEAT-RT-177, FEAT-RT-183 MOZA FFB support and Wheel & FFB overlay
- [2d934db50e](https://github.com/RyGT-Team/RyGT/commit/2d934db50ee29aa68538b9bcd32d511d0e035e9a) · SimracingUnc · feat(wheel): FEAT-RT-189 the exact base in "Game sees", picked by itself, and its drawing in the launcher
- [a54ef5d27e](https://github.com/RyGT-Team/RyGT/commit/a54ef5d27efa825343a072e5223972d659390aeb) · SimracingUnc · feat(launcher): FEAT-RT-190 what each wheel button does in GT7, read from its save
- [e47c8b6285](https://github.com/RyGT-Team/RyGT/commit/e47c8b628514fed1c4cbeb26e6355b72912c09aa) · SimracingUnc · feat(wheel): FEAT-RT-187 GT7's vibration as a Fanatec GT DD Pro, and the CSL Elite, in "Game sees"
- [3814135d86](https://github.com/RyGT-Team/RyGT/commit/3814135d866895516986bc38b4d957b751d0b707) · flyingkangooroo · fix(wheel): FEAT-GT7-1102, FIX-GT7-1107 grip feel off by default, a switch for the menu spring
- [e94193853a](https://github.com/RyGT-Team/RyGT/commit/e94193853a74ee4cb2c0ddadabada1f44cfcabfb) · SimracingUnc · feat: FEAT-RT-176 the player picks the wheel, the pedals and the shifter, on the Rig page
- [eca62b78d3](https://github.com/RyGT-Team/RyGT/commit/eca62b78d3e21a3760e6cdb073a884cc8fa90030) · flyingkangooroo · feat(renderer): GT7 in a PC headset: more speed, frame generation, Direct3D 11 output
