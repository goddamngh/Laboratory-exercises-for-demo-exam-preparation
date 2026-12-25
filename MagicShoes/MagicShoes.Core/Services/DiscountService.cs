using MagicShoes.Data.Models;

namespace MagicShoes.Core.Services;

public static class DiscountService
{
    public static decimal CalculatePrice(
        decimal basePrice,
        IEnumerable<OrderCompositions> orderCompositions,
        DateTime? calculationDate = null)
    {
        var date = (calculationDate ?? DateTime.Today).Date;
        var firstCurrentMonth = new DateTime(date.Year, date.Month, 1);
        var firstPrevMonth = firstCurrentMonth.AddMonths(-1);

        var hasOrdersPrevMonth = orderCompositions.Any(oc =>
            oc.Order?.Date is DateTime d &&
            d >= firstPrevMonth &&
            d < firstCurrentMonth);

        return hasOrdersPrevMonth
            ? basePrice
            : Math.Round(basePrice * 0.75m, 2, MidpointRounding.AwayFromZero);
    }
}