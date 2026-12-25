using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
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

    public string StockText => TotalQuantity > 5 ? "много" : "мало";
    public bool IsLowStock => TotalQuantity <= 3;
}

public class DraftItem
{
    public int ProductId { get; init; }
    public int SizeId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public string SizeText { get; init; } = string.Empty;
    public decimal UnitPrice { get; init; }
    public int Quantity { get; init; }
    public decimal TotalPrice => UnitPrice * Quantity;
}

public class MainViewModel : INotifyPropertyChanged
{
    private List<ProductCard> _allProducts = new();
    private string _searchText = string.Empty;
    private string _selectedCategory = "Все категории";
    private string _selectedSort = "Без сортировки";

    public ObservableCollection<ProductCard> Products { get; } = new();
    public ObservableCollection<DraftItem> DraftItems { get; } = new();
    public List<string> Categories { get; private set; } = new();
    public List<string> SortOptions { get; } = new()
    {
        "Без сортировки",
        "Цена по возрастанию",
        "Цена по убыванию"
    };

    public string UserFullName => UserSession.FullName;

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

    public decimal DraftTotal => DraftItems.Sum(i => i.TotalPrice);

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
        {
            Products.Add(item);
        }
    }

    public bool AddToDraft(ProductCard card, StockItems stockItem, int quantity)
    {
        var existing = DraftItems.FirstOrDefault(d =>
            d.ProductId == card.Product.Id && d.SizeId == stockItem.SizeId);

        if (existing != null)
        {
            var newQty = existing.Quantity + quantity;
            if (newQty > stockItem.AvailableQuantity)
            {
                return false;
            }

            var index = DraftItems.IndexOf(existing);
            DraftItems[index] = new DraftItem
            {
                ProductId = existing.ProductId,
                SizeId = existing.SizeId,
                ProductName = existing.ProductName,
                SizeText = existing.SizeText,
                UnitPrice = existing.UnitPrice,
                Quantity = newQty
            };
        }
        else
        {
            DraftItems.Add(new DraftItem
            {
                ProductId = card.Product.Id,
                SizeId = stockItem.SizeId,
                ProductName = card.Name,
                SizeText = $"{stockItem.Size?.Size:0.#}",
                UnitPrice = card.DiscountedPrice,
                Quantity = quantity
            });
        }

        OnPropertyChanged(nameof(DraftTotal));
        return true;
    }

    public void RemoveDraftItem(DraftItem item)
    {
        DraftItems.Remove(item);
        OnPropertyChanged(nameof(DraftTotal));
    }

    public void CancelDraft()
    {
        DraftItems.Clear();
        OnPropertyChanged(nameof(DraftTotal));
    }

    public bool ConfirmOrder(out string error)
    {
        error = string.Empty;

        if (DraftItems.Count == 0)
        {
            error = "Добавьте хотя бы одну товарную позицию в заказ.";
            return false;
        }

        if (UserSession.CurrentUser is null)
        {
            error = "Пользователь не авторизован.";
            return false;
        }

        try
        {
            using var db = App.CreateContext();
            using var transaction = db.Database.BeginTransaction();

            var order = new Orders
            {
                Date = DateTime.Now,
                UserId = UserSession.CurrentUser.Id
            };

            db.Orders.Add(order);
            db.SaveChanges();

            foreach (var item in DraftItems)
            {
                var stock = db.StockItems.FirstOrDefault(si =>
                    si.ProductId == item.ProductId && si.SizeId == item.SizeId);

                if (stock is null || stock.AvailableQuantity < item.Quantity)
                {
                    transaction.Rollback();
                    error = $"Недостаточно товара «{item.ProductName}» размера {item.SizeText}.";
                    return false;
                }

                db.OrderCompositions.Add(new OrderCompositions
                {
                    OrderId = order.Id,
                    ProductId = item.ProductId,
                    SizeId = item.SizeId,
                    Quantity = item.Quantity
                });

                stock.AvailableQuantity -= item.Quantity;
            }

            db.SaveChanges();
            transaction.Commit();

            DraftItems.Clear();
            OnPropertyChanged(nameof(DraftTotal));
            LoadCatalog();
            return true;
        }
        catch (Exception ex)
        {
            error = $"Ошибка оформления заказа: {ex.Message}";
            return false;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}