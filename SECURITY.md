# Segurança

CCChaos é um projeto em desenvolvimento, com material original sob The Unlicense ([`LICENSE`](LICENSE)), em preparação para publicação. Não trate este repositório como um serviço em produção nem como promessa de suporte contínuo.

## Relatar uma vulnerabilidade

**Não abra uma issue pública com detalhes exploráveis, credenciais, chaves, tokens, saves, dados pessoais ou logs não sanitizados.**

Antes de tornar o repositório público, o proprietário deve habilitar um canal privado no GitHub, preferencialmente **Private Vulnerability Reporting** em *Security → Advisories*. Enquanto esse canal não estiver configurado, não há um endereço de segurança público aprovado; combine o envio por um canal privado diretamente com o proprietário. Não publique detalhes sensíveis para chamar atenção.

Inclua, quando possível:

- versão, commit e sistema operacional;
- componente afetado (Engine, Game, conteúdo, save ou pipeline);
- passos de reprodução mínimos e impacto observado;
- se o problema expõe dados de outras pessoas ou permite execução não autorizada;
- logs ou capturas **sanitizados**, sem caminhos pessoais, perfis, tokens ou chaves.

Não há bounty, SLA, programa de recompensas ou endereço de e-mail de segurança inventado por este documento. O recebimento, a correção e a divulgação dependem do proprietário e do canal que for configurado.

## Segredos e dados locais

- Nunca faça commit de `.env`, credenciais, chaves privadas, tokens do GitHub, `NuGet.Config` autenticado ou URLs com credenciais.
- Saves, perfis e preferências são dados locais do jogador. Não os anexe a issues, PRs, capturas de tela ou artefatos de CI.
- Use diretórios temporários isolados em qualquer teste que possa gravar estado.
- Remover um arquivo do commit atual não o remove do histórico. Se um segredo real for exposto, revogue/rotacione a credencial primeiro e trate a remoção do histórico como uma operação separada e autorizada.

## Escopo

O projeto não oferece garantia de segurança para builds de terceiros, servidores externos, mods, saves editados ou distribuições não oficiais. O pipeline local não assina criptograficamente os pacotes; as somas SHA-256 verificam integridade, não autoria.
