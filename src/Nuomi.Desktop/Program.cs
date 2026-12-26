using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using Avalonia.Platform;
using Avalonia.Threading;

namespace Nuomi;

internal sealed class Program : Application
{
    static Instance gate;
    static string dir;
    [STAThread]
    public static int Main(string[] args)
    {
        dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NuomiCalico");
#if NUOMI_PROBE
        dir=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../checks/live"));
#endif
        using (gate = new Instance(dir))
        {
            if (!gate.Owner)
                return 0;
            var builder = AppBuilder.Configure<Program>().UsePlatformDetect();
            if (OperatingSystem.IsMacOS())
                builder.With(new MacOSPlatformOptions { ShowInDock = false });
            return builder.StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
        }
    }
    public override void Initialize()
    {
        Name = "悄悄来";
        Styles.Add(new FluentTheme());
    }
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime life)
        {
            var shell = new Shell(life, gate, Path.Combine(dir, "settings.json"), Desktop.Create());
            life.Exit += (_, _) => shell.Dispose();
            shell.Run();
            if (this.TryGetFeature<IActivatableLifetime>() is { } activation)
                activation.Activated += (_, e) =>
                {
                    if (e.Kind == ActivationKind.Reopen)
                        Dispatcher.UIThread.Post(shell.Recover);
                };
            if (life.Args?.Contains("--show") == true)
                Dispatcher.UIThread.Post(shell.Recover);
#if NUOMI_PROBE
            LiveProbe.Run(shell,life,dir);
#endif
        }
        base.OnFrameworkInitializationCompleted();
    }
}
