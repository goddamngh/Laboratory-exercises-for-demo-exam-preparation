using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
            var window = new ProductWindow(card, _viewModel) { Owner = this };
            window.ShowDialog();
        }
    }

    private void RemoveDraftItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is DraftItem item)
        {
            _viewModel.RemoveDraftItem(item);
        }
    }

    private void CancelDraft_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.DraftItems.Count == 0)
        {
            return;
        }

        var result = MessageBox.Show(
            "Отменить текущий заказ?",
            "Подтверждение",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            _viewModel.CancelDraft();
        }
    }

    private void ConfirmOrder_Click(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.ConfirmOrder(out var error))
        {
            MessageBox.Show(error, "Ошибка оформления заказа",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        MessageBox.Show("Заказ успешно оформлен.",
            "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}