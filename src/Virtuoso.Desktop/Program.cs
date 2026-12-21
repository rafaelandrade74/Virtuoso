using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Photino.Blazor;
using Virtuoso.Core;
using Virtuoso.Core.Abstractions;
using Virtuoso.Core.Models;
using Virtuoso.UI.Services;

namespace Virtuoso.Desktop;

public static class Program
{
    private static Assembly? _winAssembly;
    private static PhotinoFilePicker? _filePicker;

    [STAThread]
    public static void Main(string[] args)
    {
        if (OperatingSystem.IsWindows())
            LoadWindowsAssembly();

        var builder = PhotinoBlazorAppBuilder.CreateDefault(args);

        builder.Services.AddLogging();
        builder.Services.AddMudServices();
        builder.Services.AddSingleton<IKeySender>(sp =>
        {
            if (_winAssembly != null)
            {
                var type = _winAssembly.GetType("Virtuoso.Windows.Win32KeySender");
                if (type != null)
                    return (IKeySender)Activator.CreateInstance(type)!;
            }
            return new FakeKeySender();
        });
        builder.Services.AddVirtuosoServices();
        builder.Services.AddSingleton<IFilePicker>(sp => _filePicker!);

        builder.RootComponents.Add<Virtuoso.UI.App>("app");

        var app = builder.Build();
        _filePicker = new PhotinoFilePicker(app.MainWindow);

        if (_winAssembly != null)
            StartHotkeys(app.Services);

        app.MainWindow
            .SetTitle("Virtuoso")
            .SetSize(1280, 720)
            .SetUseOsDefaultSize(false)
            .SetFileSystemAccessEnabled(true);

        app.Run();
    }

    private static void LoadWindowsAssembly()
    {
        var dir = AppContext.BaseDirectory;
        var dll = Path.Combine(dir, "Virtuoso.Windows.dll");
        if (File.Exists(dll))
            _winAssembly = Assembly.LoadFrom(dll);
    }

    private static void StartHotkeys(IServiceProvider sp)
    {
        var appState = sp.GetRequiredService<AppState>();
        var hotkeys = appState.Settings.Hotkeys;

        var type = _winAssembly!.GetType("Virtuoso.Windows.Win32HotkeySource");
        if (type == null) return;

        var source = (IHotkeySource)Activator.CreateInstance(type, hotkeys.PlayPause, hotkeys.Stop, hotkeys.Next)!;
        source.Pressed += cmd =>
        {
            var ctrl = appState.Controller;
            if (ctrl == null) return;
            switch (cmd)
            {
                case HotkeyCommand.PlayPause:
                    if (ctrl.State == PlaybackState.Idle)
                    {
                        ctrl.Arm();
                        ctrl.StartCountdown();
                    }
                    else
                    {
                        ctrl.TogglePlayPause();
                    }
                    break;
                case HotkeyCommand.Stop: ctrl.Stop(); break;
                case HotkeyCommand.Next: ctrl.Next(); break;
                case HotkeyCommand.Previous: ctrl.Previous(); break;
            }
        };
        source.Start();
    }
}
