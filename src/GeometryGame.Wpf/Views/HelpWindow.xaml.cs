using System.Windows;
using System.Windows.Input;
using GeometryGame.Core.Services;

namespace GeometryGame.Wpf.Views;

public partial class HelpWindow : Window
{
    public HelpWindow()
    {
        InitializeComponent();
        CliHelpTextBox.Text = CliCommandHandler.GetHelpText();
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) Close();
        };
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
