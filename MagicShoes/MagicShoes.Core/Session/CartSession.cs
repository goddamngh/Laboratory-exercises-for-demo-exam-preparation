using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;

namespace MagicShoes.Core.Session;

public class DraftItem : INotifyPropertyChanged
{
    private int _quantity;

    public int ProductId { get; init; }
    public int SizeId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public string SizeText { get; init; } = string.Empty;
    public decimal UnitPrice { get; init; }
    public int MaxQuantity { get; init; }

    public int Quantity
    {
        get => _quantity;
        set
        {
            _quantity = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(TotalPrice));
        }
    }

    public decimal TotalPrice => UnitPrice * Quantity;

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public static class CartSession
{
    public static ObservableCollection<DraftItem> Items { get; } = new();

    public static decimal Total => Items.Sum(i => i.TotalPrice);

    public static bool AddOrUpdate(
        int productId, int sizeId, string productName, string sizeText,
        decimal unitPrice, int quantity, int maxQuantity)
    {
        var existing = Items.FirstOrDefault(i => i.ProductId == productId && i.SizeId == sizeId);
        if (existing != null)
        {
            var newQty = existing.Quantity + quantity;
            if (newQty > existing.MaxQuantity)
                return false;

            existing.Quantity = newQty;
            return true;
        }

        if (quantity > maxQuantity)
            return false;

        Items.Add(new DraftItem
        {
            ProductId = productId,
            SizeId = sizeId,
            ProductName = productName,
            SizeText = sizeText,
            UnitPrice = unitPrice,
            Quantity = quantity,
            MaxQuantity = maxQuantity
        });
        return true;
    }

    public static bool Increase(DraftItem item)
    {
        if (item.Quantity >= item.MaxQuantity)
            return false;
        item.Quantity++;
        return true;
    }

    public static bool Decrease(DraftItem item)
    {
        if (item.Quantity <= 1)
            return false;
        item.Quantity--;
        return true;
    }

    public static void Remove(DraftItem item) => Items.Remove(item);

    public static void Clear() => Items.Clear();
}