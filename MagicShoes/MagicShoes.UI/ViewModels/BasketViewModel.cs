using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using MagicShoes.Core.Session;
using MagicShoes.Data.Models;

namespace MagicShoes.UI.ViewModels;

public class BasketViewModel : INotifyPropertyChanged
{
    public ObservableCollection<DraftItem> Items => CartSession.Items;

    public decimal Total => CartSession.Total;

    public void IncreaseQuantity(DraftItem item)
    {
        if (!CartSession.Increase(item))
        {
            OnPropertyChanged(nameof(Total));
            return;
        }
        OnPropertyChanged(nameof(Total));
    }

    public void DecreaseQuantity(DraftItem item)
    {
        if (!CartSession.Decrease(item))
        {
            OnPropertyChanged(nameof(Total));
            return;
        }
        OnPropertyChanged(nameof(Total));
    }

    public void RemoveItem(DraftItem item)
    {
        CartSession.Remove(item);
        OnPropertyChanged(nameof(Total));
    }

    public void ClearBasket()
    {
        CartSession.Clear();
        OnPropertyChanged(nameof(Total));
    }

    public bool ConfirmOrder(out string error)
    {
        error = string.Empty;

        if (CartSession.Items.Count == 0)
        {
            error = "Корзина пуста. Добавьте хотя бы одну товарную позицию.";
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

            foreach (var item in CartSession.Items)
            {
                var stock = db.StockItems.FirstOrDefault(si =>
                    si.ProductId == item.ProductId && si.SizeId == item.SizeId);

                if (stock is null || stock.AvailableQuantity < item.Quantity)
                {
                    transaction.Rollback();
                    error = $"Недостаточно товара «{item.ProductName}» размера {item.SizeText}. " +
                            $"Доступно: {stock?.AvailableQuantity ?? 0} шт.";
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

            CartSession.Clear();
            OnPropertyChanged(nameof(Total));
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