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
            PrintUsage();
            return 1;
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
        var instrumentOpts = new InstrumentOptions();
        config.GetSection(InstrumentOptions.SectionName).Bind(instrumentOpts);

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
            System.Console.WriteLine($"{"Idx",-5} {"Nome",-25} {"Instrumento",-25} {"Notas",6}");
            foreach (var (idx, name, inst, count) in tracks)
                System.Console.WriteLine($"{idx,-5} {name,-25} {inst,-25} {count,6}");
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
        var path = args[0];
        List<string> playlist;
        if (Directory.Exists(path))
            playlist = Directory.GetFiles(path, "*.mid", SearchOption.TopDirectoryOnly)
                .OrderBy(f => f).ToList();
        else if (File.Exists(path))
            playlist = [path];
        else
        {
            System.Console.Error.WriteLine($"Arquivo ou pasta não encontrado: {path}");
            return 1;
        }

        if (playlist.Count == 0)
        {
            System.Console.Error.WriteLine("Nenhum arquivo .mid encontrado.");
            return 1;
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
                    else
                    {
                        controller.TogglePause();
                        if (controller.State == PlaybackState.Playing)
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

        System.Console.WriteLine($"\nInstrumento: {instrumentOpts.Name}");
        System.Console.WriteLine($"Playlist: {playlist.Count} arquivo(s)");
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
                Thread.Sleep(100);
        }
        catch (OperationCanceledException) { }
        finally
        {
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
