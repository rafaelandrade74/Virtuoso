using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
using Photino.Blazor;
using Virtuoso.Core;
using Virtuoso.Core.Abstractions;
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

        app.MainWindow
            .SetTitle("Virtuoso")
            .SetSize(1280, 720)
            .SetUseOsDefaultSize(false);

        app.Run();
    }
}
