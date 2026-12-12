# Orbit Desk · canal de atualização Android

O agente original do Mac suporta consultar outro repositório e servir APKs por Wi-Fi com SHA-256. Este fluxo não substitui o agente macOS nem desativa a validação de assinatura Android.

## Ativação inicial

1. Preserve o APK e a chave de assinatura usados na instalação atual, se disponíveis. Se a instalação veio de uma release oficial ou de um build debug efêmero, a chave correspondente pode não estar acessível. Não tente extrair a chave de um APK. Será necessária uma migração única para o APK do novo canal; a desinstalação apaga dados locais do app, portanto faça backup/exportação no Mac e só desinstale depois de ter o novo APK assinado em mãos.
2. No Mac, com GitHub CLI autenticado como Gabriel2069 e JDK com keytool, execute `bash extras/provision-orbit-signing.sh --existing-key` se tiver a chave original, ou `--new-key` para gerar uma nova. A chave e a senha novas ficam em ~/.orbit-desk-signing (privado). Nunca compartilhe a chave ou a senha no chat ou em commits. O script envia os valores diretamente aos secrets criptografados e recusa sobrescrever secrets existentes. Se uma operação falhar após cadastrar parte dos secrets, revise os nomes existentes e complete apenas os faltantes; não gere outra chave.
3. Depois de revisar e integrar a branch na main, habilite Actions caso o fork solicite. Abra Actions > Orbit Desk Android release > Run workflow. Use versão 0.11.2 e versionCode 77 na primeira publicação, ou números maiores se já houver uma versão nova. O workflow valida a versão, roda lint e testes unitários, compila com assinatura, verifica o APK, cria SHA256SUMS e publica os dois arquivos na release. O repositório é público; runners padrão do Actions não exigem runner pago. Não habilite cobrança.
4. Quando a release existir, instale o APK no Galaxy. Se Android recusar por assinatura, preserve as configurações no Mac; só então desinstale o app antigo e instale o novo, pareando novamente se necessário. Nunca desinstale automaticamente.
5. Feche completamente o PhoneBox no Mac, execute `python3 extras/select-orbit-channel.py` e reabra. O script altera apenas updates.repo e updates.auto, preserva o restante do JSON e cria um backup privado. A instalação automática do agente/USB fica desativada; o aviso Wi-Fi continua utilizável.
6. Em General > Updates, pressione Check now. As próximas releases assinadas com a mesma chave e com versão/versionCode maiores podem ser instaladas pelo aviso do painel, usando o pareamento existente e a confirmação do Android.

## Evolução

A cada versão visual, revisar e integrar mudanças, rodar o workflow manualmente com números crescentes. O Mac permanece no agente atual: a release contém apenas APK e checksum, não DMG/ZIP. Se precisar atualizar o agente, revisar compatibilidade e fazer isso separadamente. Para reverter o canal, feche o agente e restaure somente as chaves updates.repo/updates.auto ou o backup se nenhuma outra configuração mudou desde a cópia.

## Estado

Fluxo e scripts adicionados. A execução do workflow, assinatura real, instalação no Galaxy e atualização Wi-Fi ainda não foram verificadas. A proteção do Android impede atualizações de chave diferente por projeto.
