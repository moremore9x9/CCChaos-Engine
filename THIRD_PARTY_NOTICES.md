# Avisos de terceiros e proveniência

Este documento resume dependências e assets de terceiros. Ele **não substitui** os textos legais originais: [`DEPENDENCY-NOTICES.txt`](DEPENDENCY-NOTICES.txt) contém os avisos completos de MonoGame, SDL, OpenAL Soft, NVorbis e componentes associados.

## Licença do projeto

O material original de CCChaos que o proprietário tem direito de licenciar — código, testes, documentação, mapas, dados, scripts, textos, arte e áudio originais, incluindo arte provisória original registrada como `provisional` — é disponibilizado sob **The Unlicense** (`SPDX-License-Identifier: Unlicense`); o texto integral está em [`LICENSE`](LICENSE). A Unlicense dispensa atribuição e não impõe copyleft, mas **não relicencia** componentes de terceiros nem concede direitos sobre marcas, patentes ou material de terceiros. As dependências, o runtime .NET, a fonte DejaVu Sans e seus textos legais mantêm suas próprias licenças e devem ser preservados em redistribuições. A auditoria de autoria, conteúdo assistido por IA/agentes, proveniência e verificação está em [`docs/phases/33/PHASE33_LICENSE_REPORT.md`](docs/phases/33/PHASE33_LICENSE_REPORT.md).

## Dependências

| Componente | Versão | Uso | Licença/aviso |
|---|---:|---|---|
| MonoGame.Framework.DesktopGL | 3.8.6 | execução, conteúdo e entrada | Ms-PL, com porções MIT; texto completo em `DEPENDENCY-NOTICES.txt` |
| MonoGame.Library.SDL | 2.32.10.2 | backend nativo DesktopGL | zlib; texto completo em `DEPENDENCY-NOTICES.txt` |
| MonoGame.Library.OpenAL | conforme pacote 3.8.6 | áudio nativo | avisos em `DEPENDENCY-NOTICES.txt` |
| OpenAL Soft | conforme pacote MonoGame | implementação de áudio | LGPL e avisos adicionais em `DEPENDENCY-NOTICES.txt` |
| NVorbis | 0.10.4 | suporte a áudio Ogg/Vorbis | MIT; texto completo em `DEPENDENCY-NOTICES.txt` |
| xunit.v3 | 4.0.2 | testes | Apache-2.0; metadados e licença disponíveis no pacote NuGet |
| Microsoft.Testing.Platform | fornecido pelo SDK | execução de testes | licença do .NET; não é redistribuído pelo jogo |
| runtime .NET | 10.0.14 nos pacotes 0.3.2 | runtime autocontido | `DOTNET-LICENSE.txt` e `DOTNET-NOTICES.txt` são copiados para cada pacote |

Os componentes são obtidos dos pacotes NuGet oficiais referenciados pelos projetos. Este documento não afirma que a lista de pacotes esgote todas as obrigações de redistribuição; os textos originais devem acompanhar qualquer distribuição.

## Assets originais

Os mapas, texturas, atlas de título e menu, ícones, efeitos sonoros e músicas de CCChaos foram produzidos para o projeto ou gerados por scripts locais, incluindo os scripts de fase usados para arte provisória original sob autorização explícita (por exemplo, [`docs/phases/30/art/generate_fishing_icons.py`](docs/phases/30/art/generate_fishing_icons.py) e [`docs/phases/31/art/generate_foraging_art.py`](docs/phases/31/art/generate_foraging_art.py); ver [`docs/ART_PRODUCTION.md`](docs/ART_PRODUCTION.md)). Os manifestos e comentários dos geradores registram a origem local. Não há sprites, tilesets, músicas, diálogos ou outros assets copiados de Stardew Valley.

Os SHAs e as descrições dos assets originais estão preservados no histórico de [`docs/PROGRESS.md`](docs/PROGRESS.md), nos manifestos de [`docs/art`](docs/art/), em [`docs/ART_PRODUCTION.md`](docs/ART_PRODUCTION.md) e em [`src/CCChaos.Game/Content/Manifests/assets.json`](src/CCChaos.Game/Content/Manifests/assets.json) (com estado `provisional` onde aplicável). A revisão estética continua sob responsabilidade do proprietário (`OWNER_VISUAL_REVIEW = NOT VERIFIED`); a confirmação formal de titularidade de conteúdo assistido por IA/agentes e as lacunas de proveniência estão registradas como `BLOCKED_OWNER_CONFIRMATION`/`NOT VERIFIED` no relatório de licença da Fase 33, sem alterar estes assets.

## DejaVu Sans

Arquivo `src/CCChaos.Game/Content/Fonts/DejaVuSans.ttf`, copiado sem alteração do pacote `ttf-dejavu 2.37+18+g9b5d1b2f-8`. SHA-256: `6038a160b491e121c1f12c7bccb4a9c8730296e3adc1086a059404ed84b7451c`.

```text
Fonts are (c) Bitstream (see below). DejaVu changes are in public domain.
Glyphs imported from Arev fonts are (c) Tavmjong Bah (see below)


Bitstream Vera Fonts Copyright
------------------------------

Copyright (c) 2003 by Bitstream, Inc. All Rights Reserved. Bitstream Vera is
a trademark of Bitstream, Inc.

Permission is hereby granted, free of charge, to any person obtaining a copy
of the fonts accompanying this license ("Fonts") and associated
documentation files (the "Font Software"), to reproduce and distribute the
Font Software, including without limitation the rights to use, copy, merge,
publish, distribute, and/or sell copies of the Font Software, and to permit
persons to whom the Font Software is furnished to do so, subject to the
following conditions:

The above copyright and trademark notices and this permission notice shall
be included in all copies of one or more of the Font Software typefaces.

The Font Software may be modified, altered, or added to, and in particular
the designs of glyphs or characters in the Fonts may be modified and
additional glyphs or characters may be added to the Fonts, only if the fonts
are renamed to names not containing either the words "Bitstream" or the word
"Vera".

This License becomes null and void to the extent applicable to Fonts or Font
Software that has been modified and is distributed under the "Bitstream
Vera" names.

The Font Software may be sold as part of a larger software package but no
copy of one or more of the Font Software typefaces may be sold by itself.

THE FONT SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS
OR IMPLIED, INCLUDING BUT NOT LIMITED TO ANY WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT OF COPYRIGHT, PATENT,
TRADEMARK, OR OTHER RIGHT. IN NO EVENT SHALL BITSTREAM OR THE GNOME
FOUNDATION BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, INCLUDING
ANY GENERAL, SPECIAL, INDIRECT, INCIDENTAL, OR CONSEQUENTIAL DAMAGES,
WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF
THE USE OR INABILITY TO USE THE FONT SOFTWARE OR FROM OTHER DEALINGS IN THE
FONT SOFTWARE.

Except as contained in this notice, the names of Gnome, the Gnome
Foundation, and Bitstream Inc., shall not be used in advertising or
otherwise to promote the sale, use or other dealings in this Font Software
without prior written authorization from the Gnome Foundation or Bitstream
Inc., respectively. For further information, contact: fonts at gnome dot
org.

Arev Fonts Copyright
------------------------------

Copyright (c) 2006 by Tavmjong Bah. All Rights Reserved.

Permission is hereby granted, free of charge, to any person obtaining
a copy of the fonts accompanying this license ("Fonts") and
associated documentation files (the "Font Software"), to reproduce
and distribute the modifications to the Bitstream Vera Font Software,
including without limitation the rights to use, copy, merge, publish,
distribute, and/or sell copies of the Font Software, and to permit
persons to whom the Font Software is furnished to do so, subject to
the following conditions:

The above copyright and trademark notices and this permission notice
shall be included in all copies of one or more of the Font Software
typefaces.

The Font Software may be modified, altered, or added to, and in
particular the designs of glyphs or characters in the Fonts may be
modified and additional glyphs or characters may be added to the
Fonts, only if the fonts are renamed to names not containing either
the words "Tavmjong Bah" or the word "Arev".

This License becomes null and void to the extent applicable to Fonts
or Font Software that has been modified and is distributed under the
"Tavmjong Bah Arev" names.

The Font Software may be sold as part of a larger software package but
no copy of one or more of the Font Software typefaces may be sold by
itself.

THE FONT SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO ANY WARRANTIES OF
MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT
OF COPYRIGHT, PATENT, TRADEMARK, OR OTHER RIGHT. IN NO EVENT SHALL
TAVMJONG BAH BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY,
INCLUDING ANY GENERAL, SPECIAL, INDIRECT, INCIDENTAL, OR CONSEQUENTIAL
DAMAGES, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
FROM, OUT OF THE USE OR INABILITY TO USE THE FONT SOFTWARE OR FROM
OTHER DEALINGS IN THE FONT SOFTWARE.

Except as contained in this notice, the name of Tavmjong Bah shall not
be used in advertising or otherwise to promote the sale, use or other
dealings in this Font Software without prior written authorization
from Tavmjong Bah. For further information, contact: tavmjong @ free
. fr.
```
