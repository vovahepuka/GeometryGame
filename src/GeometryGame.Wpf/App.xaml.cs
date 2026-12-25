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

        string logPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "GeometryGame_startup_error.log");
        AppDomain.CurrentDomain.UnhandledException += (_, exArgs) =>
        {
            try { System.IO.File.AppendAllText(logPath, $"[Unhandled] {exArgs.ExceptionObject}\n\n"); } catch { }
        };
        DispatcherUnhandledException += (_, exArgs) =>
        {
            try { System.IO.File.AppendAllText(logPath, $"[Dispatcher] {exArgs.Exception}\n\n"); } catch { }
            MessageBox.Show($"Ошибка запуска:\n{exArgs.Exception.Message}\n\nЛог: {logPath}", "Игра «Геометрия»", MessageBoxButton.OK, MessageBoxImage.Error);
            exArgs.Handled = true;
            Shutdown(1);
        };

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

        try
        {
            var launchOptions = CliCommandHandler.ParseGuiOptions(e.Args);
            var mainWindow = new Views.MainWindow(repository, settingsStore, launchOptions);
            MainWindow = mainWindow;
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            try { System.IO.File.AppendAllText(logPath, $"[Startup] {ex}\n\n"); } catch { }
            MessageBox.Show($"Не удалось запустить окно:\n{ex.Message}\n\nПодробности: {logPath}", "Игра «Геометрия»", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
