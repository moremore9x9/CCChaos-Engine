# CCChaos Engine e Game — versão de desenvolvimento

Extraia a pasta inteira e execute `CCChaos.Game` no Linux ou `CCChaos.Game.exe` no Windows x64. A versão da distribuição e sua origem estão em `release.json`. Use `--version` para consultar a identidade e `--validate-content` para validar o conteúdo. As somas SHA-256 verificam integridade e não constituem assinatura.

O pacote traz seu próprio runtime .NET. Linux exige x64 com glibc, bibliotecas de sistema compatíveis com .NET 10 e sessão gráfica com OpenGL. Windows exige x64, uma versão suportada por .NET 10 e driver OpenGL. SDL2 e OpenAL acompanham o jogo. A saída de áudio depende do host. Veja os avisos em `DEPENDENCY-NOTICES.txt`, `THIRD_PARTY_NOTICES.md` e `README.md`, e as licenças do runtime em `DOTNET-LICENSE.txt` e `DOTNET-NOTICES.txt`.

Os dados ficam em `$XDG_DATA_HOME/CCChaos/Demo` (fallback no Linux `~/.local/share/CCChaos/Demo`) ou `%LOCALAPPDATA%\CCChaos\Demo` no Windows. Use `--data-root` para mostrar a raiz padrão, `--save-root` para um catálogo de teste ou `--save-directory` para um único slot. Rode uma instância por vez.

Feche o jogo, faça backup da raiz de dados completa e extraia novas versões em pastas separadas. Guarde o backup anterior junto da instalação anterior se precisar retornar. Versões futuras podem requerer migração de saves. Misturar DLLs ou abrir um schema novo no binário anterior pode falhar.
