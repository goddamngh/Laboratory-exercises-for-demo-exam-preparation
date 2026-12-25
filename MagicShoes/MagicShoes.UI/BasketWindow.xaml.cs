using System.Windows;
using System.Windows.Controls;
using MagicShoes.Core.Session;
using MagicShoes.UI.ViewModels;

namespace MagicShoes.UI;

public partial class BasketWindow : Window
{
    private readonly BasketViewModel _viewModel = new();

    public BasketWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
    }

    private void Increase_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is DraftItem item)
        {
            _viewModel.IncreaseQuantity(item);
        }
    }

    private void Decrease_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is DraftItem item)
        {
            _viewModel.DecreaseQuantity(item);
        }
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is DraftItem item)
        {
            _viewModel.RemoveItem(item);
        }
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        if (CartSession.Items.Count == 0)
            return;

        var result = MessageBox.Show(
            "Очистить корзину?",
            "Подтверждение",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
            _viewModel.ClearBasket();
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.ConfirmOrder(out var error))
        {
            MessageBox.Show(error, "Ошибка оформления заказа",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        MessageBox.Show("Заказ успешно оформлен.",
            "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        Close();
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}