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

    // ===== Новый заказ (черновик) =====

    private void AddDraftItem_Click(object sender, RoutedEventArgs e)
    {
        var selectWindow = new SelectProductWindow { Owner = this };
        if (selectWindow.ShowDialog() != true || selectWindow.SelectedProduct is null)
            return;

        var productWindow = new OrderProductWindow(selectWindow.SelectedProduct) { Owner = this };
        if (productWindow.ShowDialog() != true)
            return;

        var card = selectWindow.SelectedProduct;
        var stock = card.Product.StockItems.FirstOrDefault(si => si.SizeId == productWindow.SelectedSizeId);
        var sizeText = $"{stock?.Size?.Size:0.#}";

        if (!_viewModel.AddToNewOrderDraft(
                card.Product.Id,
                productWindow.SelectedSizeId,
                card.Name,
                sizeText,
                card.DiscountedPrice,
                productWindow.SelectedQuantity,
                stock?.AvailableQuantity ?? 0,
                out var error))
        {
            MessageBox.Show(error, "Ошибка добавления",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RemoveDraftItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is NewOrderDraftItem item)
        {
            _viewModel.RemoveFromNewOrderDraft(item);
        }
    }

    private void CreateNewOrder_Click(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.CreateNewOrderFromDraft(out var error))
        {
            MessageBox.Show(error, "Ошибка создания заказа",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        MessageBox.Show("Заказ создан.", "Готово",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // ===== Редактирование существующего заказа (админ) =====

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