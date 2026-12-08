using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[RequestSizeLimit(64 * 1024)]
public class CheckoutModel(StoreDbContext db) : PageModel
{
    [BindProperty]
    public OrderInput Input { get; set; } = new();

    public Guid RequestId { get; } = Guid.NewGuid();

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!Input.Consent || !ModelState.IsValid || Input.RequestId == Guid.Empty)
        {
            return Failure(422, "Проверьте имя, телефон, почту, адрес и согласие на обработку данных заказа.");
        }

        Dictionary<string, int>? cart;
        try
        {
            cart = JsonSerializer.Deserialize<Dictionary<string, int>>(Input.CartJson);
        }
        catch (JsonException)
        {
            return Failure(422, "Не удалось прочитать корзину. Обновите страницу.");
        }

        if (cart is null || cart.Count is < 1 or > 50 ||
            cart.Any(item => string.IsNullOrWhiteSpace(item.Key) || item.Key.Length > 120 || item.Value is < 1 or > 99))
        {
            return Failure(422, "Проверьте корзину. Доступно до 50 разных книг и до 99 экземпляров каждой.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var existingId = await db.Orders.Where(order => order.RequestId == Input.RequestId)
            .Select(order => (int?)order.Id).SingleOrDefaultAsync(cancellationToken);
        if (existingId is int number)
        {
            return new JsonResult(new { number });
        }

        var ids = cart.Keys.ToArray();
        var books = await db.Books.AsNoTracking().Where(book => ids.Contains(book.Id))
            .OrderBy(book => book.Title).ToListAsync(cancellationToken);
        if (books.Count != cart.Count)
        {
            return Failure(409, "Одна из книг больше не доступна. Проверьте корзину.");
        }

        var items = books.Select(book => new OrderItem
        {
            BookId = book.Id,
            Title = book.Title,
            UnitPrice = decimal.Round(book.Price, 2, MidpointRounding.AwayFromZero),
            Quantity = cart[book.Id],
        }).ToList();
        var subtotal = items.Sum(item => item.Total);
        var delivery = subtotal >= 2500 ? 0m : 290m;

        if (subtotal + delivery != Input.ExpectedTotal)
        {
            return Failure(409, "Стоимость заказа изменилась. Обновите страницу и проверьте новую сумму.");
        }

        var order = new Order
        {
            RequestId = Input.RequestId,
            Name = Input.Name.Trim(),
            Phone = Input.Phone.Trim(),
            Email = Input.Email.Trim(),
            Address = Input.Address.Trim(),
            Comment = Input.Comment?.Trim(),
            CreatedAt = DateTime.UtcNow,
            Subtotal = subtotal,
            DeliveryCost = delivery,
            Items = items,
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new JsonResult(new { number = order.Id });
    }

    private static JsonResult Failure(int status, string message) =>
        new(new { message }) { StatusCode = status };

    public sealed class OrderInput
    {
        [Display(Name = "Имя и фамилия"), Required, StringLength(100)]
        public string Name { get; set; } = "";

        [Display(Name = "Телефон"), Required, StringLength(32)]
        [RegularExpression(@"\+?(?:[ ()-]*[0-9]){10,15}[ ()-]*")]
        public string Phone { get; set; } = "";

        [Display(Name = "Электронная почта"), Required, EmailAddress, StringLength(254)]
        public string Email { get; set; } = "";

        [Display(Name = "Адрес"), Required, StringLength(350)]
        public string Address { get; set; } = "";

        [Display(Name = "Комментарий"), StringLength(1500)]
        public string? Comment { get; set; }

        public bool Consent { get; set; }
        public Guid RequestId { get; set; }
        [Required, StringLength(12000)]
        public string CartJson { get; set; } = "";
        public decimal ExpectedTotal { get; set; }
    }
}
