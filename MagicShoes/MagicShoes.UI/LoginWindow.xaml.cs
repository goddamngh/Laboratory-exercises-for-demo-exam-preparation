using System.Windows;
using MagicShoes.UI.ViewModels;

namespace MagicShoes.UI;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _viewModel = new();

    public LoginWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
    }

    private void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.TryLogin(out var error))
        {
            MessageBox.Show(error, "Ошибка авторизации",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        var mainWindow = new MainWindow();
        mainWindow.Show();
        Close();
    }
}