using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using MagicShoes.Data.Models;

namespace MagicShoes.UI.ViewModels;

public class OrderSizeOption
{
    public StockItems StockItem { get; init; } = null!;
    public string Display => $"{StockItem.Size?.Size:0.#} (в наличии: {StockItem.AvailableQuantity})";
    public override string ToString() => Display;
}

public class OrderProductViewModel : INotifyPropertyChanged
{
    private readonly ProductCard _card;
    private OrderSizeOption? _selectedSize;
    private string _quantityText = "1";

    public OrderProductViewModel(ProductCard card)
    {
        _card = card;

        AvailableSizes = new ObservableCollection<OrderSizeOption>(
            card.Product.StockItems
                .Where(si => si.AvailableQuantity > 0)
                .OrderBy(si => si.Size?.Size)
                .Select(si => new OrderSizeOption { StockItem = si }));

        AllSizesText = string.Join(", ",
            card.Product.StockItems
                .OrderBy(si => si.Size?.Size)
                .Select(si => $"{si.Size?.Size:0.#}"));

        if (AvailableSizes.Count > 0)
            SelectedSize = AvailableSizes[0];
    }

    public string Name => _card.Name;
    public string ImageFile => _card.ImageFile;
    public string ManufactureName => _card.ManufactureName;
    public string CategoryName => _card.CategoryName;
    public string Composition => _card.Composition;
    public string Description => _card.Description;
    public decimal DiscountedPrice => _card.DiscountedPrice;
    public string AllSizesText { get; }

    public ObservableCollection<OrderSizeOption> AvailableSizes { get; }

    public OrderSizeOption? SelectedSize
    {
        get => _selectedSize;
        set { _selectedSize = value; OnPropertyChanged(); }
    }

    public string QuantityText
    {
        get => _quantityText;
        set { _quantityText = value; OnPropertyChanged(); }
    }

    public bool TryGetSelection(out int sizeId, out int quantity, out string error)
    {
        sizeId = 0;
        quantity = 0;
        error = string.Empty;

        if (SelectedSize is null)
        {
            error = "Выберите доступный размер.";
            return false;
        }

        if (!int.TryParse(QuantityText, out var qty) || qty <= 0)
        {
            error = "Введите корректное количество (целое число больше 0).";
            return false;
        }

        if (qty > SelectedSize.StockItem.AvailableQuantity)
        {
            error = $"Недостаточно товара. Доступно: {SelectedSize.StockItem.AvailableQuantity} шт.";
            return false;
        }

        sizeId = SelectedSize.StockItem.SizeId;
        quantity = qty;
        return true;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}