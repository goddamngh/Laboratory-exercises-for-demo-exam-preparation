using System.Windows;
using System.Windows.Input;
using MagicShoes.UI.ViewModels;

namespace MagicShoes.UI;

public partial class ProductWindow : Window
{
    private readonly ProductViewModel _viewModel;

    public ProductWindow(ProductCard card, MainViewModel mainViewModel)
    {
        InitializeComponent();
        _viewModel = new ProductViewModel(card, mainViewModel);
        DataContext = _viewModel;
    }

    private void QuantityTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = !e.Text.All(char.IsDigit);
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (!_viewModel.AddToOrder(out var error))
        {
            MessageBox.Show(error, "Ошибка добавления",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        MessageBox.Show("Товар добавлен в текущий заказ.",
            "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}