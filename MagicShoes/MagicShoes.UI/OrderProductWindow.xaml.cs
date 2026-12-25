using System.Windows;
using System.Windows.Input;
using MagicShoes.UI.ViewModels;

namespace MagicShoes.UI;

public partial class OrderProductWindow : Window
{
    private readonly OrderProductViewModel _viewModel;

    public int SelectedSizeId { get; private set; }
    public int SelectedQuantity { get; private set; }

    public OrderProductWindow(ProductCard card)
    {
        InitializeComponent();
        _viewModel = new OrderProductViewModel(card);
        DataContext = _viewModel;
    }

    private void QuantityTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = !e.Text.All(char.IsDigit);
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.TryGetSelection(out var sizeId, out var qty, out var error))
        {
            MessageBox.Show(error, "Ошибка выбора",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        SelectedSizeId = sizeId;
        SelectedQuantity = qty;
        DialogResult = true;
        Close();
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}