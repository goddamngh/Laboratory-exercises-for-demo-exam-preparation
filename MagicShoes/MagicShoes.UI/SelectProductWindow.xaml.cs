using System.Windows;
using System.Windows.Input;
using MagicShoes.UI.ViewModels;

namespace MagicShoes.UI;

public partial class SelectProductWindow : Window
{
    private readonly SelectProductViewModel _viewModel = new();

    public ProductCard? SelectedProduct => _viewModel.SelectedProduct;

    public SelectProductWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
        Loaded += (_, _) => _viewModel.LoadProducts();
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Select_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedProduct is null)
        {
            MessageBox.Show("Выберите товар из списка.",
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
        Close();
    }

    private void ListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (_viewModel.SelectedProduct != null)
        {
            DialogResult = true;
            Close();
        }
    }
}