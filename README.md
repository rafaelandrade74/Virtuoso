# Virtuoso

Toca arquivos MIDI em instrumentos de jogo enviando teclas simuladas. App desktop cross-platform (Windows + Linux) com interface Blazor via Photino, editor de notas integrado (Studio) e suporte offline completo.

## Estrutura do projeto

```
src/
  Virtuoso.Core/        # Lógica principal: PlaybackController, MidiAnalyzer, KeyCatalog, persistência
  Virtuoso.Windows/     # Win32 SendInput/GetAsyncKeyState (só compila no Windows)
  Virtuoso.UI/          # Razor Class Library: páginas Blazor + MudBlazor + Studio offline
  Virtuoso.Desktop/     # App desktop Photino.Blazor (cross-platform)
  Virtuoso.DevHost/     # Blazor Server para desenvolvimento rápido
  Virtuoso.Console/     # CLI legado
tests/
  Virtuoso.Core.Tests/  # 33 testes (xUnit)
docs/
  index.html            # Studio web (GitHub Pages)
```

## Pré-requisitos

- .NET 10 SDK
- **Linux**: pacotes `libwebkit2gtk-4.0` e `libgtk-3` para o Photino
- **Windows**: WebView2 Runtime (incluído no Windows 10+)

## Desktop (Photino)

### Build para Windows (a partir do Linux)

```bash
dotnet publish src/Virtuoso.Desktop -c Release -r win-x64 --self-contained
```

### Build para Linux

```bash
dotnet publish src/Virtuoso.Desktop -c Release -r linux-x64 --self-contained
```

O executável estará em `src/Virtuoso.Desktop/bin/Release/net10.0/<rid>/publish/`.

## DevHost (desenvolvimento)

```bash
dotnet run --project src/Virtuoso.DevHost
```

Abre no navegador em `https://localhost:5001`. Usa `FakeKeySender` (não envia teclas reais).

## Console (legado)

```bash
# Gerar o MIDI de exemplo
dotnet run --project src/Virtuoso.Console -- --make-sample samples/brilha-brilha-estrelinha.mid

# Tocar (DryRun automático fora do Windows)
dotnet run --project src/Virtuoso.Console -- samples/brilha-brilha-estrelinha.mid

# Listar faixas
dotnet run --project src/Virtuoso.Console -- --list samples/brilha-brilha-estrelinha.mid
```

## Configuração

Arquivos JSON salvos em `AppData/Virtuoso/` (Windows) ou `~/.local/share/Virtuoso/` (Linux):

- **settings.json**: modo de toque (Tap/Sustain), velocidade, transposição, hotkeys
- **profiles.json**: perfis de instrumentos (mapeamento nota MIDI → tecla)
- **library.json**: biblioteca de MIDIs importados

### Mapeando um instrumento

Cada perfil associa notas MIDI a teclas do teclado. Exemplo para flauta de 8 teclas:

```json
{
  "Name": "Flauta (8 teclas)",
  "Keys": {
    "C4": "A", "D4": "S", "E4": "D", "F4": "F",
    "G4": "G", "A4": "H", "B4": "J", "C5": "K"
  }
}
```

A transposição automática ajusta a melodia para encaixar no intervalo do instrumento.

## Studio

Editor visual de notas integrado ao app. Permite compor e editar melodias com piano virtual e exportar as notas para o player via postMessage bridge. Funciona 100% offline com samples do Salamander Grand Piano.

Também disponível standalone em `docs/index.html` (GitHub Pages).

## Hotkeys (durante reprodução)

| Tecla | Ação           |
|-------|----------------|
| F9    | Play / Pause   |
| F8    | Parar          |
| F10   | Próxima música |
| F7    | Música anterior|

No Windows, as hotkeys funcionam mesmo com o jogo em foco (hook global).

## Testes

```bash
dotnet test
```

33 testes cobrindo PlaybackController, KeyCatalog, MidiAnalyzer e persistência.
