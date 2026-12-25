using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using MagicShoes.Core.Services;
using MagicShoes.Core.Session;
using MagicShoes.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace MagicShoes.UI.ViewModels;

public class ClientOption
{
    public int Id { get; init; }
    public string FullName { get; init; } = string.Empty;
}

public class OrderRowDto
{
    public int Id { get; init; }
    public DateTime? Date { get; init; }
    public string ClientFullName { get; init; } = string.Empty;
    public decimal TotalSum { get; init; }

    public string DateText => Date?.ToString("dd.MM.yyyy") ?? "—";
    public string TotalText => $"{TotalSum:F2} руб.";
}

public class CompositionRowDto
{
    public int ProductId { get; init; }
    public int SizeId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public string ManufactureName { get; init; } = string.Empty;
    public string SizeText { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal TotalPrice => UnitPrice * Quantity;

    public string HeaderText => $"{ManufactureName} | {ProductName}";
    public string SizeDisplay => $"Размер: {SizeText}";
    public string QuantityDisplay => $"Кол-во: {Quantity}";
    public string UnitPriceDisplay => $"Цена за ед.: {UnitPrice:F2} руб.";
    public string TotalDisplay => $"Сумма: {TotalPrice:F2} руб.";
}

public class NewOrderDraftItem
{
    public int ProductId { get; init; }
    public int SizeId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public string SizeText { get; init; } = string.Empty;
    public int Quantity { get; set; }
    public int MaxQuantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal TotalPrice => UnitPrice * Quantity;

    public string DisplayLine =>
        $"{ProductName} | Размер: {SizeText} | {Quantity} шт. × {UnitPrice:F2} = {TotalPrice:F2} руб.";
}

public class OrdersViewModel : INotifyPropertyChanged
{
    private OrderRowDto? _selectedOrder;
    private DateTime _newOrderDate = DateTime.Today;
    private DateTime? _editOrderDate;
    private ClientOption? _selectedNewClient;

    public ObservableCollection<OrderRowDto> Orders { get; } = new();
    public ObservableCollection<CompositionRowDto> Composition { get; } = new();
    public ObservableCollection<ClientOption> Clients { get; } = new();
    public ObservableCollection<NewOrderDraftItem> NewOrderItems { get; } = new();

    public bool IsAdmin => UserSession.CurrentUser?.RoleId == 1;
    public bool IsManagerOrAdmin => UserSession.CurrentUser?.RoleId is 1 or 2;
    public string UserFullName => UserSession.FullName;

    public OrderRowDto? SelectedOrder
    {
        get => _selectedOrder;
        set
        {
            _selectedOrder = value;
            OnPropertyChanged();
            if (value != null)
                EditOrderDate = value.Date;
            LoadComposition();
        }
    }

    public DateTime NewOrderDate
    {
        get => _newOrderDate;
        set { _newOrderDate = value; OnPropertyChanged(); }
    }

    public DateTime? EditOrderDate
    {
        get => _editOrderDate;
        set { _editOrderDate = value; OnPropertyChanged(); }
    }

    public ClientOption? SelectedNewClient
    {
        get => _selectedNewClient;
        set { _selectedNewClient = value; OnPropertyChanged(); }
    }

    public decimal SelectedOrderTotal => Composition.Sum(c => c.TotalPrice);

    public string SelectedOrderTotalText =>
        $"Итоговая сумма по заказу: {SelectedOrderTotal:F2} руб.";

    public decimal NewOrderDraftTotal => NewOrderItems.Sum(i => i.TotalPrice);

    public string NewOrderDraftTotalText =>
        $"Итого по новому заказу: {NewOrderDraftTotal:F2} руб.";

    public void LoadClients()
    {
        using var db = App.CreateContext();
        var users = db.Users.AsNoTracking().OrderBy(u => u.Surname).ToList();

        Clients.Clear();
        foreach (var u in users)
        {
            Clients.Add(new ClientOption
            {
                Id = u.Id,
                FullName = $"{u.Surname} {u.Name} {u.Patronymic}"
            });
        }

        SelectedNewClient = Clients.FirstOrDefault(c => c.Id == UserSession.CurrentUser?.Id)
                            ?? Clients.FirstOrDefault();
    }

    public void LoadOrders()
    {
        using var db = App.CreateContext();

        var products = db.Products
            .AsNoTracking()
            .Include(p => p.OrderCompositions)
                .ThenInclude(oc => oc.Order)
            .ToList();

        var priceMap = products.ToDictionary(
            p => p.Id,
            p => DiscountService.CalculatePrice(p.Price, p.OrderCompositions, DateTime.Today));

        var orders = db.Orders
            .AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.OrderCompositions)
                .ThenInclude(oc => oc.Product)
                    .ThenInclude(p => p.Manufacture)
            .Include(o => o.OrderCompositions)
                .ThenInclude(oc => oc.Size)
            .OrderByDescending(o => o.Date)
            .ToList();

        var selectedId = SelectedOrder?.Id;

        Orders.Clear();
        foreach (var o in orders)
        {
            var total = o.OrderCompositions.Sum(oc =>
                oc.Quantity * priceMap.GetValueOrDefault(oc.ProductId, oc.Product?.Price ?? 0m));

            Orders.Add(new OrderRowDto
            {
                Id = o.Id,
                Date = o.Date,
                ClientFullName = o.User is null
                    ? "—"
                    : $"{o.User.Surname} {o.User.Name} {o.User.Patronymic}",
                TotalSum = total
            });
        }

        SelectedOrder = Orders.FirstOrDefault(o => o.Id == selectedId) ?? Orders.FirstOrDefault();
        OnPropertyChanged(nameof(SelectedOrderTotalText));
    }

    public void LoadComposition()
    {
        Composition.Clear();

        if (SelectedOrder is null)
        {
            OnPropertyChanged(nameof(SelectedOrderTotal));
            OnPropertyChanged(nameof(SelectedOrderTotalText));
            return;
        }

        using var db = App.CreateContext();

        var products = db.Products
            .AsNoTracking()
            .Include(p => p.OrderCompositions)
                .ThenInclude(oc => oc.Order)
            .ToList();

        var priceMap = products.ToDictionary(
            p => p.Id,
            p => DiscountService.CalculatePrice(p.Price, p.OrderCompositions, DateTime.Today));

        var items = db.OrderCompositions
            .AsNoTracking()
            .Where(oc => oc.OrderId == SelectedOrder.Id)
            .Include(oc => oc.Product)
                .ThenInclude(p => p.Manufacture)
            .Include(oc => oc.Size)
            .ToList();

        foreach (var oc in items)
        {
            Composition.Add(new CompositionRowDto
            {
                ProductId = oc.ProductId,
                SizeId = oc.SizeId,
                ProductName = oc.Product?.Name ?? string.Empty,
                ManufactureName = oc.Product?.Manufacture?.Name ?? string.Empty,
                SizeText = $"{oc.Size?.Size:0.#}",
                Quantity = oc.Quantity,
                UnitPrice = priceMap.GetValueOrDefault(oc.ProductId, oc.Product?.Price ?? 0m)
            });
        }

        OnPropertyChanged(nameof(SelectedOrderTotal));
        OnPropertyChanged(nameof(SelectedOrderTotalText));
    }

    // ===== ЧЕРНОВИК НОВОГО ЗАКАЗА (доступен менеджеру и админу) =====

    public bool AddToNewOrderDraft(
        int productId, int sizeId, string productName, string sizeText,
        decimal unitPrice, int quantity, int maxQuantity, out string error)
    {
        error = string.Empty;

        var existing = NewOrderItems.FirstOrDefault(i =>
            i.ProductId == productId && i.SizeId == sizeId);

        if (existing != null)
        {
            if (existing.Quantity + quantity > maxQuantity)
            {
                error = $"Недостаточно товара. Доступно: {maxQuantity} шт., уже в черновике: {existing.Quantity} шт.";
                return false;
            }

            existing.Quantity += quantity;
        }
        else
        {
            if (quantity > maxQuantity)
            {
                error = $"Недостаточно товара. Доступно: {maxQuantity} шт.";
                return false;
            }

            NewOrderItems.Add(new NewOrderDraftItem
            {
                ProductId = productId,
                SizeId = sizeId,
                ProductName = productName,
                SizeText = sizeText,
                UnitPrice = unitPrice,
                Quantity = quantity,
                MaxQuantity = maxQuantity
            });
        }

        OnPropertyChanged(nameof(NewOrderDraftTotal));
        OnPropertyChanged(nameof(NewOrderDraftTotalText));
        return true;
    }

    public void RemoveFromNewOrderDraft(NewOrderDraftItem item)
    {
        NewOrderItems.Remove(item);
        OnPropertyChanged(nameof(NewOrderDraftTotal));
        OnPropertyChanged(nameof(NewOrderDraftTotalText));
    }

    public void ClearNewOrderDraft()
    {
        NewOrderItems.Clear();
        OnPropertyChanged(nameof(NewOrderDraftTotal));
        OnPropertyChanged(nameof(NewOrderDraftTotalText));
    }

    /// <summary>
    /// Сохранение нового заказа из черновика (менеджер или админ).
    /// </summary>
    public bool CreateNewOrderFromDraft(out string error)
    {
        error = string.Empty;

        if (!IsManagerOrAdmin)
        {
            error = "Создание заказов доступно только менеджеру и администратору.";
            return false;
        }

        if (SelectedNewClient is null)
        {
            error = "Выберите клиента для нового заказа.";
            return false;
        }

        if (NewOrderItems.Count == 0)
        {
            error = "Добавьте хотя бы одну позицию в новый заказ.";
            return false;
        }

        try
        {
            using var db = App.CreateContext();
            using var transaction = db.Database.BeginTransaction();

            var order = new Orders
            {
                Date = NewOrderDate,
                UserId = SelectedNewClient.Id
            };
            db.Orders.Add(order);
            db.SaveChanges();

            foreach (var item in NewOrderItems)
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

                stock.AvailableQuantity -= item.Quantity;

                db.OrderCompositions.Add(new OrderCompositions
                {
                    OrderId = order.Id,
                    ProductId = item.ProductId,
                    SizeId = item.SizeId,
                    Quantity = item.Quantity
                });
            }

            db.SaveChanges();
            transaction.Commit();

            var newId = order.Id;
            ClearNewOrderDraft();
            LoadOrders();
            SelectedOrder = Orders.FirstOrDefault(o => o.Id == newId);
            return true;
        }
        catch (Exception ex)
        {
            error = $"Ошибка создания заказа: {ex.Message}";
            return false;
        }
    }

    // ===== РЕДАКТИРОВАНИЕ СУЩЕСТВУЮЩИХ ЗАКАЗОВ (ТОЛЬКО АДМИН) =====

    public bool DeleteSelectedOrder(out string error)
    {
        error = string.Empty;

        if (!IsManagerOrAdmin)
        {
            error = "Удаление заказов доступно только менеджеру и администратору.";
            return false;
        }

        if (SelectedOrder is null)
        {
            error = "Выберите заказ для удаления.";
            return false;
        }

        try
        {
            using var db = App.CreateContext();
            using var transaction = db.Database.BeginTransaction();

            var order = db.Orders
                .Include(o => o.OrderCompositions)
                .FirstOrDefault(o => o.Id == SelectedOrder.Id);

            if (order is null)
            {
                error = "Заказ не найден в базе данных.";
                return false;
            }

            foreach (var oc in order.OrderCompositions.ToList())
            {
                var stock = db.StockItems.FirstOrDefault(si =>
                    si.ProductId == oc.ProductId && si.SizeId == oc.SizeId);
                if (stock != null)
                    stock.AvailableQuantity += oc.Quantity;

                db.OrderCompositions.Remove(oc);
            }

            db.Orders.Remove(order);
            db.SaveChanges();
            transaction.Commit();

            LoadOrders();
            return true;
        }
        catch (Exception ex)
        {
            error = $"Ошибка удаления заказа: {ex.Message}";
            return false;
        }
    }

    public bool DeleteCompositionItem(CompositionRowDto row, out string error)
    {
        error = string.Empty;

        if (!IsAdmin)
        {
            error = "Удаление позиций из существующего заказа доступно только администратору.";
            return false;
        }

        if (SelectedOrder is null)
        {
            error = "Заказ не выбран.";
            return false;
        }

        try
        {
            using var db = App.CreateContext();
            using var transaction = db.Database.BeginTransaction();

            var item = db.OrderCompositions.FirstOrDefault(oc =>
                oc.OrderId == SelectedOrder.Id &&
                oc.ProductId == row.ProductId &&
                oc.SizeId == row.SizeId);

            if (item is null)
            {
                error = "Позиция заказа не найдена.";
                return false;
            }

            var stock = db.StockItems.FirstOrDefault(si =>
                si.ProductId == row.ProductId && si.SizeId == row.SizeId);
            if (stock != null)
                stock.AvailableQuantity += item.Quantity;

            db.OrderCompositions.Remove(item);
            db.SaveChanges();
            transaction.Commit();

            LoadOrders();
            return true;
        }
        catch (Exception ex)
        {
            error = $"Ошибка удаления позиции: {ex.Message}";
            return false;
        }
    }

    public bool SaveOrderDate(out string error)
    {
        error = string.Empty;

        if (!IsAdmin)
        {
            error = "Изменение даты заказа доступно только администратору.";
            return false;
        }

        if (SelectedOrder is null || EditOrderDate is null)
        {
            error = "Выберите заказ и укажите дату.";
            return false;
        }

        try
        {
            using var db = App.CreateContext();
            var order = db.Orders.FirstOrDefault(o => o.Id == SelectedOrder.Id);
            if (order is null)
            {
                error = "Заказ не найден.";
                return false;
            }

            order.Date = EditOrderDate;
            db.SaveChanges();

            LoadOrders();
            return true;
        }
        catch (Exception ex)
        {
            error = $"Ошибка сохранения даты: {ex.Message}";
            return false;
        }
    }

    public bool AddItemToSelectedOrder(
        int productId, int sizeId, int quantity, out string error)
    {
        error = string.Empty;

        if (!IsAdmin)
        {
            error = "Добавление позиций в существующий заказ доступно только администратору.";
            return false;
        }

        if (SelectedOrder is null)
        {
            error = "Сначала выберите заказ.";
            return false;
        }

        try
        {
            using var db = App.CreateContext();
            using var transaction = db.Database.BeginTransaction();

            var stock = db.StockItems.FirstOrDefault(si =>
                si.ProductId == productId && si.SizeId == sizeId);
            if (stock is null || stock.AvailableQuantity < quantity)
            {
                error = $"Недостаточно товара на складе. Доступно: {stock?.AvailableQuantity ?? 0} шт.";
                return false;
            }

            stock.AvailableQuantity -= quantity;

            var existing = db.OrderCompositions.FirstOrDefault(oc =>
                oc.OrderId == SelectedOrder.Id &&
                oc.ProductId == productId &&
                oc.SizeId == sizeId);

            if (existing != null)
            {
                existing.Quantity += quantity;
            }
            else
            {
                db.OrderCompositions.Add(new OrderCompositions
                {
                    OrderId = SelectedOrder.Id,
                    ProductId = productId,
                    SizeId = sizeId,
                    Quantity = quantity
                });
            }

            db.SaveChanges();
            transaction.Commit();

            var currentId = SelectedOrder.Id;
            LoadOrders();
            SelectedOrder = Orders.FirstOrDefault(o => o.Id == currentId);
            return true;
        }
        catch (Exception ex)
        {
            error = $"Ошибка добавления позиции: {ex.Message}";
            return false;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}