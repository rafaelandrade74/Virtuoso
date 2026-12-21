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
    [STAThread]
    public static void Main(string[] args)
    {
        var builder = PhotinoBlazorAppBuilder.CreateDefault(args);

        builder.Services.AddLogging();
        builder.Services.AddMudServices();
        builder.Services.AddSingleton<IKeySender>(sp =>
        {
            if (OperatingSystem.IsWindows())
            {
                var type = Type.GetType("Virtuoso.Windows.Win32KeySender, Virtuoso.Windows");
                if (type != null)
                    return (IKeySender)Activator.CreateInstance(type)!;
            }
            return new FakeKeySender();
        });
        builder.Services.AddVirtuosoServices();

        builder.RootComponents.Add<Virtuoso.UI.App>("app");

        var app = builder.Build();

        if (OperatingSystem.IsWindows())
            StartHotkeys(app.Services);

        app.MainWindow
            .SetTitle("Virtuoso")
            .SetSize(1280, 720)
            .SetUseOsDefaultSize(false);

        app.Run();
    }

    private static void StartHotkeys(IServiceProvider sp)
    {
        var appState = sp.GetRequiredService<AppState>();
        var hotkeys = appState.Settings.Hotkeys;

        var type = Type.GetType("Virtuoso.Windows.Win32HotkeySource, Virtuoso.Windows");
        if (type == null) return;

        var source = (IHotkeySource)Activator.CreateInstance(type, hotkeys.PlayPause, hotkeys.Stop, hotkeys.Next)!;
        source.Pressed += cmd =>
        {
            var ctrl = appState.Controller;
            if (ctrl == null) return;
            switch (cmd)
            {
                case HotkeyCommand.PlayPause: ctrl.TogglePlayPause(); break;
                case HotkeyCommand.Stop: ctrl.Stop(); break;
                case HotkeyCommand.Next: ctrl.Next(); break;
                case HotkeyCommand.Previous: ctrl.Previous(); break;
            }
        };
        source.Start();
    }
}
