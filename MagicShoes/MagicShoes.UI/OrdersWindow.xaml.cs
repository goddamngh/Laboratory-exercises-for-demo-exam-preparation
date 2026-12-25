using System.Windows;
using MagicShoes.UI.ViewModels;

namespace MagicShoes.UI;

public partial class OrdersWindow : Window
{
    private readonly OrdersViewModel _viewModel = new();

    public OrdersWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;

        Loaded += (_, _) =>
        {
            _viewModel.LoadClients();
            _viewModel.LoadOrders();
        };
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void AddNewOrder_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedNewClient is null)
        {
            MessageBox.Show("Выберите клиента для нового заказа.",
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var selectWindow = new SelectProductWindow { Owner = this };
        if (selectWindow.ShowDialog() != true || selectWindow.SelectedProduct is null)
            return;

        var productWindow = new OrderProductWindow(selectWindow.SelectedProduct) { Owner = this };
        if (productWindow.ShowDialog() != true)
            return;

        if (!_viewModel.CreateNewOrderWithItem(
                _viewModel.SelectedNewClient.Id,
                _viewModel.NewOrderDate,
                selectWindow.SelectedProduct.Product.Id,
                productWindow.SelectedSizeId,
                productWindow.SelectedQuantity,
                out var error))
        {
            MessageBox.Show(error, "Ошибка создания заказа",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        MessageBox.Show("Заказ создан.", "Готово",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void AddPosition_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedOrder is null)
        {
            MessageBox.Show("Сначала выберите заказ в списке.",
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var selectWindow = new SelectProductWindow { Owner = this };
        if (selectWindow.ShowDialog() != true || selectWindow.SelectedProduct is null)
            return;

        var productWindow = new OrderProductWindow(selectWindow.SelectedProduct) { Owner = this };
        if (productWindow.ShowDialog() != true)
            return;

        if (!_viewModel.AddItemToSelectedOrder(
                selectWindow.SelectedProduct.Product.Id,
                productWindow.SelectedSizeId,
                productWindow.SelectedQuantity,
                out var error))
        {
            MessageBox.Show(error, "Ошибка добавления позиции",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        MessageBox.Show("Позиция добавлена в заказ.", "Готово",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void DeleteOrder_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedOrder is null)
        {
            MessageBox.Show("Выберите заказ для удаления.",
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var result = MessageBox.Show(
            $"Удалить заказ №{_viewModel.SelectedOrder.Id} от {_viewModel.SelectedOrder.DateText}?",
            "Подтверждение",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
            return;

        if (!_viewModel.DeleteSelectedOrder(out var error))
        {
            MessageBox.Show(error, "Ошибка удаления",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
    }

    private void DeleteCompositionItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is CompositionRowDto row)
        {
            var result = MessageBox.Show(
                $"Удалить позицию «{row.ProductName}» (размер {row.SizeText}) из заказа?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            if (!_viewModel.DeleteCompositionItem(row, out var error))
            {
                MessageBox.Show(error, "Ошибка удаления позиции",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void SaveDate_Click(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.SaveOrderDate(out var error))
        {
            MessageBox.Show(error, "Ошибка сохранения даты",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        MessageBox.Show("Дата заказа обновлена.", "Готово",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }
}