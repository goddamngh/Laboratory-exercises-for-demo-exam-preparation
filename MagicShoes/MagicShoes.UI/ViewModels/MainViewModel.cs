using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using MagicShoes.Core.Services;
using MagicShoes.Core.Session;
using MagicShoes.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace MagicShoes.UI.ViewModels;

public class ProductCard
{
    public Products Product { get; init; } = null!;
    public decimal DiscountedPrice { get; init; }
    public int TotalQuantity { get; init; }

    public string Name => Product.Name;
    public string ImageFile => Product.Image;
    public string CategoryName => Product.Category?.Name ?? string.Empty;
    public string ManufactureName => Product.Manufacture?.Name ?? string.Empty;
    public string Composition => Product.Composition;
    public string Description => Product.Description;

    public string HeaderText => $"{ManufactureName} | {Name}";
    public string CategoryText => $"Категория: {CategoryName}";
    public string QuantityText => TotalQuantity > 5 ? "Количество: много" : "Количество: мало";
    public string CompositionText => $"Состав: {Composition}";
    public string PriceText => $"{DiscountedPrice:F2} руб.";

    public bool IsLowStock => TotalQuantity <= 3;
}

public class MainViewModel : INotifyPropertyChanged
{
    private List<ProductCard> _allProducts = new();
    private string _searchText = string.Empty;
    private string _selectedCategory = "Все категории";
    private string _selectedSort = "Без сортировки";

    public ObservableCollection<ProductCard> Products { get; } = new();
    public List<string> Categories { get; private set; } = new();
    public List<string> SortOptions { get; } = new()
    {
        "Без сортировки",
        "Цена по возрастанию",
        "Цена по убыванию"
    };

    public string UserFullName => UserSession.FullName;
    public string BasketButtonText => $"Корзина ({CartSession.Items.Count})";

    public Visibility OrdersButtonVisibility =>
        UserSession.CurrentUser?.RoleId is 1 or 2
            ? Visibility.Visible
            : Visibility.Collapsed;

    public string SearchText
    {
        get => _searchText;
        set { _searchText = value; OnPropertyChanged(); ApplyFilter(); }
    }

    public string SelectedCategory
    {
        get => _selectedCategory;
        set { _selectedCategory = value; OnPropertyChanged(); ApplyFilter(); }
    }

    public string SelectedSort
    {
        get => _selectedSort;
        set { _selectedSort = value; OnPropertyChanged(); ApplyFilter(); }
    }

    public void LoadCatalog()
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

        Categories = _allProducts
            .Select(p => p.CategoryName)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct()
            .OrderBy(c => c)
            .ToList();

        Categories.Insert(0, "Все категории");
        OnPropertyChanged(nameof(Categories));

        _selectedCategory = "Все категории";
        OnPropertyChanged(nameof(SelectedCategory));
        OnPropertyChanged(nameof(BasketButtonText));

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        IEnumerable<ProductCard> query = _allProducts;

        if (!string.IsNullOrWhiteSpace(SelectedCategory) &&
            SelectedCategory != "Все категории")
        {
            query = query.Where(p => p.CategoryName == SelectedCategory);
        }

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var text = SearchText.Trim();
            query = query.Where(p =>
                p.Name.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                p.Description.Contains(text, StringComparison.OrdinalIgnoreCase));
        }

        query = SelectedSort switch
        {
            "Цена по возрастанию" => query.OrderBy(p => p.DiscountedPrice),
            "Цена по убыванию" => query.OrderByDescending(p => p.DiscountedPrice),
            _ => query.OrderBy(p => p.Name)
        };

        Products.Clear();
        foreach (var item in query)
            Products.Add(item);
    }

    public void RefreshBasketInfo() => OnPropertyChanged(nameof(BasketButtonText));

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}