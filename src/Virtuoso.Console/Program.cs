using Microsoft.Extensions.Configuration;
using Virtuoso.Core;
using Virtuoso.Core.Abstractions;
using Virtuoso.Core.Configuration;
using Virtuoso.Core.Models;

namespace Virtuoso.Console;

public static class Program
{
    public static int Main(string[] args)
    {
        PrintBanner();

        if (args.Length == 0)
        {
            // Scan current directory + subdirectories for .mid files
            var found = Directory.GetFiles(".", "*.mid", SearchOption.AllDirectories)
                .OrderBy(f => f).ToList();

            if (found.Count == 0)
            {
                PrintUsage();
                System.Console.WriteLine("  Nenhum arquivo .mid encontrado na pasta atual.\n");
                return 1;
            }

            System.Console.WriteLine($"  Arquivos MIDI encontrados ({found.Count}):\n");
            for (int i = 0; i < found.Count; i++)
                System.Console.WriteLine($"  {i + 1}) {found[i][2..]}");  // remove "./"

            if (found.Count > 1)
                System.Console.WriteLine($"  0) Tocar todas");

            System.Console.Write($"\n  Escolha o arquivo (1-{found.Count}{(found.Count > 1 ? ", 0=todas" : "")}): ");
            var fileInput = System.Console.ReadLine()?.Trim();

            if (!int.TryParse(fileInput, out int fileChoice) || fileChoice < 0 || fileChoice > found.Count)
            {
                System.Console.Error.WriteLine("  Opção inválida.");
                return 1;
            }

            if (fileChoice == 0 && found.Count > 1)
                args = [.. found];  // pass all files as args → will be treated as playlist
            else if (fileChoice == 0)
                args = [found[0]];
            else
                args = [found[fileChoice - 1]];
        }

        // --make-sample
        if (args[0] == "--make-sample")
        {
            string output = args.Length > 1 ? args[1] : "samples/brilha-brilha-estrelinha.mid";
            Directory.CreateDirectory(Path.GetDirectoryName(output) ?? ".");
            var midi = SampleGenerator.GenerateBrilhaBrilha();
            midi.Write(output, overwriteFile: true);
            System.Console.WriteLine($"Arquivo de exemplo gerado: {output}");
            return 0;
        }


        // Load config
        var configPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(configPath))
        {
            System.Console.Error.WriteLine($"Arquivo de configuração não encontrado: {configPath}");
            return 1;
        }

        var config = new ConfigurationBuilder()
            .AddJsonFile(configPath, optional: false)
            .Build();

        var playerOpts = new PlayerOptions();
        config.GetSection(PlayerOptions.SectionName).Bind(playerOpts);
        var hotkeyOpts = new HotkeyOptions();
        config.GetSection(HotkeyOptions.SectionName).Bind(hotkeyOpts);

        // Load instruments list (new format) or single instrument (legacy)
        var instruments = new List<InstrumentOptions>();
        var instrumentsSection = config.GetSection("Instruments");
        if (instrumentsSection.Exists())
        {
            foreach (var child in instrumentsSection.GetChildren())
            {
                var inst = new InstrumentOptions();
                child.Bind(inst);
                instruments.Add(inst);
            }
        }

        // Fallback: single "Instrument" section (backwards compat)
        if (instruments.Count == 0)
        {
            var single = new InstrumentOptions();
            config.GetSection(InstrumentOptions.SectionName).Bind(single);
            instruments.Add(single);
        }

        // Let user choose instrument
        InstrumentOptions instrumentOpts;
        if (instruments.Count > 1 && args[0] != "--list")
        {
            System.Console.WriteLine("\n  Instrumentos disponíveis:");
            for (int i = 0; i < instruments.Count; i++)
                System.Console.WriteLine($"  {i + 1}) {instruments[i].Name} ({instruments[i].Keys.Count} teclas)");

            System.Console.Write($"\n  Escolha o instrumento (1-{instruments.Count}, Enter={instruments.Count}): ");
            var instInput = System.Console.ReadLine()?.Trim();
            if (int.TryParse(instInput, out int instChoice) && instChoice >= 1 && instChoice <= instruments.Count)
                instrumentOpts = instruments[instChoice - 1];
            else
                instrumentOpts = instruments[^1];

            System.Console.WriteLine($"  → {instrumentOpts.Name}");
        }
        else
        {
            instrumentOpts = instruments[^1];
        }

        // Validate
        var errors = ConfigValidator.Validate(playerOpts, hotkeyOpts, instrumentOpts);
        if (errors.Count > 0)
        {
            System.Console.Error.WriteLine("Erros na configuração:");
            foreach (var e in errors)
                System.Console.Error.WriteLine($"  - {e}");
            return 1;
        }

        // --list
        if (args[0] == "--list")
        {
            if (args.Length < 2) { System.Console.Error.WriteLine("Uso: Virtuoso --list <arquivo.mid>"); return 1; }
            var midi = Melanchall.DryWetMidi.Core.MidiFile.Read(args[1]);
            var tracks = MidiReader.ListTracks(midi);
            System.Console.WriteLine($"Faixas em {Path.GetFileName(args[1])}:");
            System.Console.WriteLine($"{"Idx",-5} {"Nome",-25} {"Instrumento",-25} {"Notas",6}  {"",10}");
            foreach (var (idx, name, inst, count, isDrums) in tracks)
            {
                string tag = isDrums ? "(bateria)" : "";
                System.Console.WriteLine($"{idx,-5} {name,-25} {inst,-25} {count,6}  {tag}");
            }
            return 0;
        }

        // Force DryRun if not Windows
        bool isWindows = OperatingSystem.IsWindows();
        if (!isWindows && !playerOpts.DryRun)
        {
            playerOpts.DryRun = true;
            System.Console.WriteLine("(Fora do Windows: modo DryRun ativado automaticamente)");
        }

        // Build playlist
        List<string> playlist = [];
        foreach (var arg in args)
        {
            if (arg.StartsWith("--")) continue;
            if (Directory.Exists(arg))
                playlist.AddRange(Directory.GetFiles(arg, "*.mid", SearchOption.TopDirectoryOnly).OrderBy(f => f));
            else if (File.Exists(arg))
                playlist.Add(arg);
            else
            {
                System.Console.Error.WriteLine($"Arquivo ou pasta não encontrado: {arg}");
                return 1;
            }
        }

        if (playlist.Count == 0)
        {
            System.Console.Error.WriteLine("Nenhum arquivo .mid encontrado.");
            return 1;
        }

        // Interactive track and transpose selection
        var midiToKey = Transposer.BuildMidiToKeyMap(instrumentOpts.Keys);
        {
            var firstMidi = Melanchall.DryWetMidi.Core.MidiFile.Read(playlist[0]);

            // Show tracks and let user choose
            var tracks = MidiReader.ListTracks(firstMidi);
            var tracksWithNotes = tracks.Where(t => t.NoteCount > 0).ToList();

            if (tracksWithNotes.Count > 1 && playerOpts.Tracks.Length == 0)
            {
                System.Console.WriteLine($"\n  Faixas em {Path.GetFileName(playlist[0])}:");
                System.Console.WriteLine($"  {"#",-4} {"Nome",-30} {"Instrumento",-20} {"Notas",6}");
                System.Console.WriteLine($"  {"─",-4} {"────",-30} {"───────────",-20} {"─────",6}");

                foreach (var (idx, name, inst, count, isDrums) in tracksWithNotes)
                {
                    string tag = isDrums ? " (bateria)" : "";
                    System.Console.WriteLine($"  {idx,-4} {name,-30} {inst,-20} {count,6}{tag}");
                }

                System.Console.Write("\n  Faixas para tocar (ex: 2,3 ou Enter=todas): ");
                var trackInput = System.Console.ReadLine()?.Trim();

                if (!string.IsNullOrEmpty(trackInput))
                {
                    var selected = trackInput.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .Select(s => int.TryParse(s, out int v) ? v : -1)
                        .Where(v => v >= 0)
                        .ToArray();
                    if (selected.Length > 0)
                    {
                        playerOpts.Tracks = selected;
                        var names = selected.Select(i => tracks.FirstOrDefault(t => t.Index == i).Name ?? $"#{i}");
                        System.Console.WriteLine($"  → Faixas selecionadas: {string.Join(", ", names)}");
                    }
                }
            }

            var firstNotes = MidiReader.ReadNotes(firstMidi, playerOpts.Tracks);

            if (firstNotes.Count == 0)
            {
                System.Console.WriteLine("\n  AVISO: 0 notas encontradas nas faixas selecionadas.");
                System.Console.WriteLine("  Possíveis causas:");
                System.Console.WriteLine("    - Faixa de bateria (canal 10, filtrada automaticamente)");
                System.Console.WriteLine("    - Faixa sem notas (metadados, letra, etc.)");
                System.Console.WriteLine("  Tente selecionar outra faixa (ex: Voice, Guitar, Piano).\n");
            }

            if (firstNotes.Count > 0 && playerOpts.Transpose.Equals("auto", StringComparison.OrdinalIgnoreCase))
            {
                var options = Transposer.GetTopTransposeOptions(firstNotes, midiToKey, 5);

                System.Console.WriteLine($"\n  Analisando: {Path.GetFileName(playlist[0])}");
                System.Console.WriteLine($"  Total de notas: {firstNotes.Count}\n");
                System.Console.WriteLine("  Opções de transposição:");
                System.Console.WriteLine($"  {"#",-4} {"Semitons",10} {"Cobertura",12} {"Notas",8}");
                System.Console.WriteLine($"  {"─",-4} {"────────",10} {"─────────",12} {"─────",8}");

                for (int i = 0; i < options.Count; i++)
                {
                    var o = options[i];
                    string marker = i == 0 ? " ★" : "";
                    string sign = o.Semitones >= 0 ? $"+{o.Semitones}" : $"{o.Semitones}";
                    System.Console.WriteLine(
                        $"  {i + 1})  {sign,10} {o.CoveragePercent,10:F1}% {o.MappedNotes,8}{marker}");
                }

                System.Console.WriteLine($"\n  Política de acidentes atual: {playerOpts.AccidentalPolicy}");
                System.Console.WriteLine("    S = Skip (pular notas sem tecla)");
                System.Console.WriteLine("    N = Nearest (usar nota mais próxima)");

                System.Console.Write("\n  Escolha a opção (1-5) ou Enter para a recomendada (★): ");
                var input = System.Console.ReadLine()?.Trim();

                if (!string.IsNullOrEmpty(input))
                {
                    // Check for policy change
                    if (input.Equals("S", StringComparison.OrdinalIgnoreCase))
                    {
                        playerOpts.AccidentalPolicy = AccidentalPolicy.Skip;
                        playerOpts.Transpose = options[0].Semitones.ToString();
                    }
                    else if (input.Equals("N", StringComparison.OrdinalIgnoreCase))
                    {
                        playerOpts.AccidentalPolicy = AccidentalPolicy.Nearest;
                        playerOpts.Transpose = options[0].Semitones.ToString();
                    }
                    else if (int.TryParse(input, out int choice) && choice >= 1 && choice <= options.Count)
                    {
                        playerOpts.Transpose = options[choice - 1].Semitones.ToString();
                    }
                    else
                    {
                        playerOpts.Transpose = options[0].Semitones.ToString();
                    }
                }
                else
                {
                    playerOpts.Transpose = options[0].Semitones.ToString();
                }

                // Ask for policy if not already chosen
                if (!input?.Equals("S", StringComparison.OrdinalIgnoreCase) == true
                    && !input?.Equals("N", StringComparison.OrdinalIgnoreCase) == true)
                {
                    System.Console.Write("  Política de acidentes? (S=Skip / N=Nearest, Enter=manter): ");
                    var policyInput = System.Console.ReadLine()?.Trim();
                    if (policyInput?.Equals("S", StringComparison.OrdinalIgnoreCase) == true)
                        playerOpts.AccidentalPolicy = AccidentalPolicy.Skip;
                    else if (policyInput?.Equals("N", StringComparison.OrdinalIgnoreCase) == true)
                        playerOpts.AccidentalPolicy = AccidentalPolicy.Nearest;
                }

                System.Console.WriteLine($"\n  → Transposição: {playerOpts.Transpose} semitons | Política: {playerOpts.AccidentalPolicy}");
            }
        }

        // Setup sender and hotkeys
        IKeySender sender = playerOpts.DryRun || !isWindows
            ? new FakeKeySender()
            : CreateWin32Sender();

        IHotkeySource hotkeys = isWindows && !playerOpts.DryRun
            ? CreateWin32HotkeySource(hotkeyOpts)
            : new ConsoleHotkeySource(hotkeyOpts.PlayPause, hotkeyOpts.Stop, hotkeyOpts.Next);

        // Setup timer resolution on Windows
        if (isWindows)
            SetTimerResolution(true);

        var controller = new PlaybackController(sender, playerOpts, instrumentOpts);
        var cts = new CancellationTokenSource();

        controller.Log += msg => System.Console.WriteLine($"  {msg}");
        controller.TrackChanged += () =>
        {
            System.Console.WriteLine($"\n♪ {Path.GetFileName(controller.CurrentFile)}");
            System.Console.WriteLine($"  Duração: {controller.TotalDuration:mm\\:ss\\.f}");
        };

        controller.LoadPlaylist(playlist);

        System.Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            controller.Stop();
            cts.Cancel();
        };

        hotkeys.Pressed += cmd =>
        {
            switch (cmd)
            {
                case HotkeyCommand.PlayPause:
                    if (controller.State == PlaybackState.Idle)
                    {
                        System.Console.WriteLine($"  Iniciando em {playerOpts.StartDelaySeconds}s...");
                        for (int i = playerOpts.StartDelaySeconds; i > 0; i--)
                        {
                            System.Console.Write($"\r  {i}... ");
                            Thread.Sleep(1000);
                        }
                        System.Console.WriteLine("\r  Tocando!    ");
                        _ = Task.Run(() => controller.Play(cts.Token));
                    }
                    else if (controller.State == PlaybackState.Playing)
                    {
                        controller.Pause();
                    }
                    else if (controller.State == PlaybackState.Paused)
                    {
                        controller.Resume();
                        _ = Task.Run(() => controller.Play(cts.Token));
                    }
                    break;
                case HotkeyCommand.Stop:
                    controller.Stop();
                    cts.Cancel();
                    break;
                case HotkeyCommand.Next:
                    controller.Next();
                    break;
            }
        };

        // Ask about loop
        System.Console.Write("\n  Repetir em loop? (S/N, Enter=N): ");
        var loopInput = System.Console.ReadLine()?.Trim();
        controller.Loop = loopInput?.Equals("S", StringComparison.OrdinalIgnoreCase) == true;

        System.Console.WriteLine($"\nInstrumento: {instrumentOpts.Name}");
        System.Console.WriteLine($"Playlist: {playlist.Count} arquivo(s){(controller.Loop ? " 🔁 Loop" : "")}");
        System.Console.WriteLine($"\nHotkeys: {hotkeyOpts.PlayPause}=Play/Pause | {hotkeyOpts.Stop}=Parar | {hotkeyOpts.Next}=Próxima");
        if (!isWindows)
            System.Console.WriteLine("(Use as teclas correspondentes no console)");
        else
            System.Console.WriteLine("Clique na janela do jogo e aperte a hotkey de Play.");
        System.Console.WriteLine();

        hotkeys.Start();

        try
        {
            while (!cts.Token.IsCancellationRequested)
            {
                if (controller.State == PlaybackState.Playing && controller.TotalDuration > TimeSpan.Zero)
                    DrawProgress(controller.CurrentTime, controller.TotalDuration);
                else if (controller.State == PlaybackState.Paused && controller.TotalDuration > TimeSpan.Zero)
                    DrawProgress(controller.CurrentTime, controller.TotalDuration, paused: true);

                Thread.Sleep(200);
            }
        }
        catch (OperationCanceledException) { }
        finally
        {
            System.Console.Write("\r" + new string(' ', System.Console.BufferWidth > 0 ? System.Console.BufferWidth - 1 : 80) + "\r");
            hotkeys.Stop();
            sender.ReleaseAll();
            if (isWindows)
                SetTimerResolution(false);
        }

        return 0;
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static IKeySender CreateWin32Sender() => new Win32KeySender();

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static IHotkeySource CreateWin32HotkeySource(HotkeyOptions opts) =>
        new Win32HotkeySource(opts.PlayPause, opts.Stop, opts.Next);

    private static void SetTimerResolution(bool begin)
    {
        if (!OperatingSystem.IsWindows()) return;
        try
        {
            if (begin)
                NativeMethods.TimeBeginPeriod(1);
            else
                NativeMethods.TimeEndPeriod(1);
        }
        catch { }
    }

    private static void DrawProgress(TimeSpan current, TimeSpan total, bool paused = false)
    {
        if (current > total) current = total;
        double pct = total.TotalSeconds > 0 ? current.TotalSeconds / total.TotalSeconds : 0;
        var remaining = total - current;
        if (remaining < TimeSpan.Zero) remaining = TimeSpan.Zero;

        int barWidth = 30;
        int filled = (int)(pct * barWidth);
        string bar = new string('█', filled) + new string('░', barWidth - filled);
        string status = paused ? " ⏸" : " ♪";

        System.Console.Write(
            $"\r  {current:mm\\:ss} [{bar}] {total:mm\\:ss}  -{remaining:mm\\:ss}{status}  ");
    }

    private static void PrintBanner()
    {
        System.Console.WriteLine("""

        ╔═══════════════════════════╗
        ║       ♪  VIRTUOSO  ♪      ║
        ║   MIDI → Game Key Player  ║
        ╚═══════════════════════════╝
        """);
    }

    private static void PrintUsage()
    {
        System.Console.WriteLine("""
        Uso:
          Virtuoso                             Busca .mid na pasta atual
          Virtuoso <arquivo.mid | pasta>       Toca o arquivo ou playlist
          Virtuoso --list <arquivo.mid>        Lista as faixas do MIDI
          Virtuoso --make-sample [saida.mid]   Gera o MIDI de exemplo
        """);
    }
}

internal static partial class NativeMethods
{
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    [System.Runtime.InteropServices.LibraryImport("winmm.dll")]
    internal static partial uint TimeBeginPeriod(uint uPeriod);

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    [System.Runtime.InteropServices.LibraryImport("winmm.dll")]
    internal static partial uint TimeEndPeriod(uint uPeriod);
}
