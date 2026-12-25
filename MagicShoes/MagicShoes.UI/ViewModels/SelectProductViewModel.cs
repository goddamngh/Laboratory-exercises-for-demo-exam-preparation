using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using MagicShoes.Core.Services;
using MagicShoes.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace MagicShoes.UI.ViewModels;

public class SelectProductViewModel : INotifyPropertyChanged
{
    private List<ProductCard> _allProducts = new();
    private string _searchText = string.Empty;
    private ProductCard? _selectedProduct;

    public ObservableCollection<ProductCard> Products { get; } = new();

    public string SearchText
    {
        get => _searchText;
        set { _searchText = value; OnPropertyChanged(); ApplyFilter(); }
    }

    public ProductCard? SelectedProduct
    {
        get => _selectedProduct;
        set { _selectedProduct = value; OnPropertyChanged(); }
    }

    public void LoadProducts()
    {
        using var db = App.CreateContext();

        var products = db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Manufacture)
            .Include(p => p.StockItems)
                .ThenInclude(si => si.Size)
            .Include(p => p.OrderCompositions)
                .ThenInclude(oc => oc.Order)
            .OrderBy(p => p.Name)
            .ToList();

        _allProducts = products.Select(p => new ProductCard
        {
            Product = p,
            TotalQuantity = p.StockItems.Sum(si => si.AvailableQuantity),
            DiscountedPrice = DiscountService.CalculatePrice(
                p.Price, p.OrderCompositions, DateTime.Today)
        }).ToList();

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        IEnumerable<ProductCard> query = _allProducts;

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var text = SearchText.Trim();
            query = query.Where(p =>
                p.Name.Contains(text, StringComparison.OrdinalIgnoreCase));
        }

        Products.Clear();
        foreach (var item in query)
            Products.Add(item);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}