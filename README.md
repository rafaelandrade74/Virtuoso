# Virtuoso

Toca arquivos MIDI em um instrumento de jogo enviando teclas simuladas.

## Pré-requisitos

- .NET 10 SDK

## Uso rápido (Linux — modo DryRun)

```bash
# Gerar o MIDI de exemplo
dotnet run --project src/Virtuoso.Console -- --make-sample samples/brilha-brilha-estrelinha.mid

# Tocar (DryRun automático fora do Windows)
dotnet run --project src/Virtuoso.Console -- samples/brilha-brilha-estrelinha.mid

# Listar faixas
dotnet run --project src/Virtuoso.Console -- --list samples/brilha-brilha-estrelinha.mid
```

## Build para Windows

```bash
dotnet publish src/Virtuoso.Console -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
```

O executável `Virtuoso.exe` estará em `src/Virtuoso.Console/bin/Release/net10.0/win-x64/publish/`.
Copie o `appsettings.json` para o mesmo diretório do `.exe`.

## Configuração (`appsettings.json`)

O arquivo `appsettings.json` deve ficar ao lado do executável. Ele define:

- **Player**: modo de toque (Tap/Sustain), velocidade, transposição, política de acidentes
- **Hotkeys**: teclas para controlar a reprodução (Play/Pause, Stop, Próxima)
- **Instrument**: mapeamento de notas MIDI para teclas do teclado

### Mapeando outro instrumento

Edite a seção `Instrument.Keys`. Cada entrada associa uma nota MIDI (ex: `C4`, `D#5`) a uma tecla do teclado (ex: `A`, `Q`, `F1`).

Exemplo para um instrumento de 8 teclas:
```json
{
  "Instrument": {
    "Name": "Flauta (8 teclas)",
    "Keys": {
      "C4": "A", "D4": "S", "E4": "D", "F4": "F",
      "G4": "G", "A4": "H", "B4": "J", "C5": "K"
    }
  }
}
```

A transposição automática (`"Transpose": "auto"`) ajusta a melodia para encaixar no intervalo do instrumento.

## Testes

```bash
dotnet test
```

## Hotkeys durante a reprodução

| Tecla | Ação |
|-------|------|
| F9    | Play / Pause |
| F8    | Parar |
| F10   | Próxima música |

No Windows, as hotkeys funcionam mesmo com o jogo em foco. No Linux, use as teclas correspondentes no console.
