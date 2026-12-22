# Base estável

A [release v2.0.1](https://github.com/Turismo7-Project/Turismo7/releases/tag/v2.0.1) e origin/main apontavam para d38130f8777c22bd7073cd52d031d93886412018. Nenhum diff. A main aparecia sem proteção na API. A candidata v2.0.2-rc.1 difere em cinco arquivos, incluindo o cache Vulkan. Não foi incorporada sem teste de GPU.

O manifesto registra Windows x64, Release otimizado, launcher 2.0.1 e renderer no mesmo commit. A cópia local restrita em /workspace/Turismo7-backup inclui releases.json, bundle Git e estes arquivos verificados contra os digests do GitHub.

```text
d5c26966be0aebd37c44d28f84b9be0aa71176750c7cd299052e0572397122b9  Turismo7-2.0.1-Source.zip
519739799e626fe2f79d96502d53b0a826321f6008208f0ec62251f5e6680c78  Turismo7-2.0.1-Windows-x64.zip
e3dbeeeaa6b39cf4d479ecb31407cdd3303ee87712f1893fec8f64abcdf2f8d0  Turismo7-BuildManifest.json
6b309e78ff17a8317b1e79c488a2647e7d02e6c2866fa2c8948d0c312b4d6f0f  Turismo7-ReleaseNotes.md
b2a259324d07e4f578097fc6eda857b3cca3d011640ed28d26f31504ce286fed  Turismo7-SHA256.txt
16c7e687cba68290974d54839074d10852fe8248ffe2cc9faf37d981a233ac54  Turismo7-Source-SHA256.txt
```

Ambos os ZIPs passaram em unzip -tq. Os 243 hashes internos do ZIP Windows coincidiram. git fsck --full, git bundle verify e clonagem bare confirmaram a base. O bundle inclui referências do repositório principal, sem históricos internos dos submódulos. O ZIP de fontes foi preservado separadamente. O workspace não garante retenção permanente.
