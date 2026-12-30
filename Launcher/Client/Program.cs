using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace CubeRift.Launcher;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        try
        {
            var app=AppBuilder.Configure<App>().UsePlatformDetect();
            return app.WithInterFont().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            App.Session?.Log("Ошибка окна. "+ex);
            Console.Error.WriteLine(ex);
            return 1;
        }
    }
}

public sealed partial class App : Application
{
    internal static Runtime? Session { get; private set; }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            string[] args=desktop.Args ?? [];
            string bundle=Runtime.Value(args,"--bundle") ?? throw new InvalidOperationException("Откройте CubeRift Launcher.");
            string neighbor=Runtime.Value(args,"--neighbor") ?? throw new InvalidOperationException();
            string? ticket=Runtime.Value(args,"--ticket");
            if (!Guid.TryParseExact(ticket,"N",out _)) throw new InvalidDataException("Нет билета запуска.");
            var session=Session=new Runtime(bundle,neighbor,Runtime.Value(args,"--isolated"));
            long revision=long.Parse(Runtime.Value(args,"--revision") ?? "1");
            var hub=new GameHub(session,Trust.Embedded(),revision);
            var view=new MainWindow(hub, Runtime.Value(args,"--version") ?? "1.0.0", ticket!, desktop);
            desktop.MainWindow=view;
        }
        base.OnFrameworkInitializationCompleted();
    }
}
