using System.Runtime.InteropServices;
using System.Windows;
using GeometryGame.Core.Services;

namespace GeometryGame.Wpf;

public partial class App : Application
{
    private const int AttachParentProcess = -1;

    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(int dwProcessId);

    [DllImport("kernel32.dll")]
    private static extern bool FreeConsole();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var repository = new JsonShapeRepository();
        var settingsStore = new JsonSettingsStore();

        if (CliCommandHandler.IsHeadlessCommand(e.Args))
        {
            AttachConsole(AttachParentProcess);
            var handler = new CliCommandHandler(repository, settingsStore);
            var (exitCode, output) = handler.Execute(e.Args);
            Console.WriteLine(output);
            FreeConsole();
            Shutdown(exitCode);
            return;
        }

        var launchOptions = CliCommandHandler.ParseGuiOptions(e.Args);
        var mainWindow = new Views.MainWindow(repository, settingsStore, launchOptions);
        MainWindow = mainWindow;
        mainWindow.Show();
    }
}
