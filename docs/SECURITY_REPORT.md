# Segurança da distribuição

O script principal de assinatura permitia certificado descartável e imprimia metadados do PFX e comprimento da senha. A revisão exige material fornecido, usa chave efêmera em memória e verifica assinatura, identidade e carimbo de tempo. Não houve assinatura real. Validar a compatibilidade da chave efêmera com Authenticode no runner.

A comparação de geração impede aceitar por engano pacotes antigos sem marcador. Um marcador editável e um checksum de origem desconhecida não autenticam o publicador. Obtenha o hash em canal oficial confiável. A análise de segredos no histórico, advisories transitivos, executáveis incorporados e permissões de todos os serviços permanece aberta.
