using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using MagicShoes.Core.Session;
using MagicShoes.Data.Models;

namespace MagicShoes.UI.ViewModels;

public class SizeOption
{
    public StockItems StockItem { get; init; } = null!;
    public string Display => $"{StockItem.Size?.Size:0.#} (в наличии: {StockItem.AvailableQuantity})";
    public override string ToString() => Display;
}

public class ProductViewModel : INotifyPropertyChanged
{
    private readonly ProductCard _card;
    private SizeOption? _selectedSize;
    private string _quantityText = "1";

    public ProductViewModel(ProductCard card)
    {
        _card = card;

        AvailableSizes = new ObservableCollection<SizeOption>(
            card.Product.StockItems
                .Where(si => si.AvailableQuantity > 0)
                .OrderBy(si => si.Size?.Size)
                .Select(si => new SizeOption { StockItem = si }));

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

    public ObservableCollection<SizeOption> AvailableSizes { get; }

    public SizeOption? SelectedSize
    {
        get => _selectedSize;
        set { _selectedSize = value; OnPropertyChanged(); }
    }

    public string QuantityText
    {
        get => _quantityText;
        set { _quantityText = value; OnPropertyChanged(); }
    }

    public bool AddToOrder(out string error)
    {
        error = string.Empty;

        if (SelectedSize is null)
        {
            error = "Выберите размер из доступных.";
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

        var sizeText = $"{SelectedSize.StockItem.Size?.Size:0.#}";

        if (!CartSession.AddOrUpdate(
                _card.Product.Id,
                SelectedSize.StockItem.SizeId,
                _card.Name,
                sizeText,
                _card.DiscountedPrice,
                qty,
                SelectedSize.StockItem.AvailableQuantity))
        {
            error = "В корзине уже есть эта позиция в максимальном доступном количестве.";
            return false;
        }

        return true;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}