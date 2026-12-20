namespace Virtuoso.Core;

using Virtuoso.Core.Configuration;

public static class ConfigValidator
{
    private static readonly HashSet<string> ValidKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "A","B","C","D","E","F","G","H","I","J","K","L","M","N","O","P","Q","R","S","T","U","V","W","X","Y","Z",
        "D0","D1","D2","D3","D4","D5","D6","D7","D8","D9",
        "F1","F2","F3","F4","F5","F6","F7","F8","F9","F10","F11","F12",
        "Space","Enter","Tab","Escape",
        "Up","Down","Left","Right",
        ",",".","/",";","'","[","]","\\","-","=","`"
    };

    public static List<string> Validate(PlayerOptions player, HotkeyOptions hotkeys, InstrumentOptions instrument)
    {
        var errors = new List<string>();

        if (player.TapDurationMs <= 0)
            errors.Add("TapDurationMs deve ser positivo.");
        if (player.Speed <= 0)
            errors.Add("Speed deve ser positivo.");
        if (player.ChordWindowMs < 0)
            errors.Add("ChordWindowMs não pode ser negativo.");

        if (!player.Transpose.Equals("auto", StringComparison.OrdinalIgnoreCase)
            && !int.TryParse(player.Transpose, out _))
            errors.Add($"Transpose inválido: '{player.Transpose}'. Use 'auto' ou um número inteiro.");

        // Validate instrument keys
        var noteKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (noteName, keyStr) in instrument.Keys)
        {
            if (!NoteHelper.IsValidNoteName(noteName))
                errors.Add($"Nome de nota inválido no instrumento: '{noteName}'.");
            if (!ValidKeys.Contains(keyStr))
                errors.Add($"Tecla inválida no instrumento: '{keyStr}' (nota {noteName}).");
            noteKeys.Add(keyStr.ToUpperInvariant());
        }

        // Validate hotkeys
        var hkValues = new Dictionary<string, string>
        {
            ["PlayPause"] = hotkeys.PlayPause,
            ["Stop"] = hotkeys.Stop,
            ["Next"] = hotkeys.Next
        };

        foreach (var (name, key) in hkValues)
        {
            if (!ValidKeys.Contains(key))
                errors.Add($"Hotkey inválida: {name} = '{key}'.");
            if (noteKeys.Contains(key.ToUpperInvariant()))
                errors.Add($"Hotkey '{name}' ({key}) conflita com uma tecla de nota do instrumento.");
        }

        if (instrument.Keys.Count == 0)
            errors.Add("O instrumento não tem teclas definidas.");

        return errors;
    }
}
