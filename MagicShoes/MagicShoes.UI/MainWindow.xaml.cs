using System.Windows;
using System.Windows.Input;
using MagicShoes.Core.Session;
using MagicShoes.UI.ViewModels;

namespace MagicShoes.UI;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
        Loaded += (_, _) => _viewModel.LoadCatalog();
    }

    private void ProductCard_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is ProductCard card)
        {
            var window = new ProductWindow(card) { Owner = this };
            window.ShowDialog();
            _viewModel.RefreshBasketInfo();
        }
    }

    private void OpenBasket_Click(object sender, RoutedEventArgs e)
    {
        var window = new BasketWindow { Owner = this };
        window.ShowDialog();
        _viewModel.LoadCatalog();
        _viewModel.RefreshBasketInfo();
    }

    private void OpenOrders_Click(object sender, RoutedEventArgs e)
    {
        var window = new OrdersWindow { Owner = this };
        window.ShowDialog();
        _viewModel.LoadCatalog();
        _viewModel.RefreshBasketInfo();
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        UserSession.CurrentUser = null;
        CartSession.Clear();

        var login = new LoginWindow();
        login.Show();
        Close();
    }
}