using System.Globalization;

namespace Znanie.Data;

public class Order
{
    public int Id { get; set; }
    public Guid RequestId { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Address { get; set; } = "";
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.New;
    public decimal Subtotal { get; set; }
    public decimal DeliveryCost { get; set; }
    public List<OrderItem> Items { get; set; } = [];
    public decimal Total => Subtotal + DeliveryCost;

    public static string FormatMoney(decimal amount) =>
        amount.ToString("#,0.##", CultureInfo.GetCultureInfo("ru-RU")) + " ₽";
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    // A snapshot of the catalogue entry remains readable even after deletion.
    public string BookId { get; set; } = "";
    public string Title { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal Total => UnitPrice * Quantity;
}

public enum OrderStatus
{
    New,
    Ready,
    Completed,
    Cancelled
}

public static class OrderFlow
{
    public static string Label(OrderStatus status) => status switch
    {
        OrderStatus.New => "Новый",
        OrderStatus.Ready => "Готов к выдаче",
        OrderStatus.Completed => "Выдан",
        OrderStatus.Cancelled => "Отменён",
        _ => "Неизвестный"
    };

    public static IReadOnlyList<OrderStatus> Next(OrderStatus status) => status switch
    {
        OrderStatus.New => [OrderStatus.Ready, OrderStatus.Cancelled],
        OrderStatus.Ready => [OrderStatus.Completed, OrderStatus.Cancelled],
        _ => []
    };
}
