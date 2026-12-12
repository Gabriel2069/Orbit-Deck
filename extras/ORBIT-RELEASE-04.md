# Orbit Desk · revisão 0.4 e canal conjunto

A revisão consolida as sete páginas existentes. O preset atualizado é opcional: não reimportar por cima de configurações personalizadas sem exportá-las primeiro. O visual é inspirado na Apple, não é um produto Apple. O tema padrão Orbit permanece limitado às páginas identificadas pelo pacote.

## Publicação controlada
O workflow Orbit Desk Mac and Android release agora exige os checks relevantes de build.yml (Android, UI, macOS ARM64, metadados e artefatos) e gera, para a mesma versão, APK, DMG ARM64 e SHA256SUMS. Assinaturas permanentes distintas para Mac e Android. Não publicar antes dos checks. O certificado macOS é próprio, não notarizado; nenhuma conta Apple Developer paga. Não desabilitar Gatekeeper globalmente. A instalação inicial pode precisar de aprovação manual em Privacidade e Segurança, e de renovar Acessibilidade.

## Primeira migração
1. Preserve a instalação atual e exporte as páginas/configurações do agente. Não use o ativador antigo.
2. Após CI aprovado e integração, gere ou recupere a chave Android usando extras/provision-orbit-signing.sh. Gere/recupere o certificado Mac com tools/make-macos-signing-cert.sh. Guarde ambos privadamente; não substitua secrets existentes. Cadastre MACOS_SIGNING_P12_BASE64 e MACOS_SIGNING_P12_PASSWORD com gh secret set -R Gabriel2069/phonebox, por stdin.
3. Dispare o workflow manualmente na main, versão 0.11.2 e versionCode 77, se ainda não existirem releases mais recentes. Verifique a execução e o checksum de ambos os arquivos. Só instale depois da publicação estável.
4. Encerre PhoneBox no Mac. Instale o novo DMG em ~/Applications, mantendo a cópia anterior para rollback, sem executar dois agentes. Reabra e confira os três modos no menu. Gaming encerra o agente; reabrir volta a Desk/Eco. Se houver launchd separado, deve ser desativado para garantir ausência do processo.
5. Encerre o agente e execute extras/select-orbit-channel.py; reabra. O script preserva o config.json e deixa updates.auto=false. Em General > Updates, Check now. Depois de validar uma atualização real e assinatura compatível, pode optar por Install new releases automatically. O Galaxy ainda exige confirmação nativa quando aplicável.
6. No Galaxy, instale o APK assinado. Se a assinatura debug antiga não for compatível, faça backup e desinstale o antigo apenas quando o novo estiver disponível. Pareie novamente se necessário.

## Pendências verificáveis
CI obrigatório da revisão, build assinado com os secrets reais, instalação, atualização entre duas releases e medição física no Mac/A10s. Nenhum deles é considerado concluído apenas por criar o workflow.

## Revisão Midnight
A atmosfera Orbit utiliza azul meia-noite, ardósia e azul-aço; o cobre do StandBy e as cores semânticas de status permanecem. Presets novos não substituem preferências já gravadas. O CI automático do fork limita o agente a macOS ARM64; Windows/Linux continuam disponíveis por execução manual do build e iOS por execução manual do workflow ios. O teste de rejeição de DMG foi mantido e a geração da imagem de teste passou a verificar o resultado e usar HFS+ com tamanho explícito. A aprovação depende da nova execução real.
