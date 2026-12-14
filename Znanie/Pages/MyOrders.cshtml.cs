using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[RequestSizeLimit(16 * 1024)]
public class MyOrdersModel(StoreDbContext db) : PageModel
{
    public async Task<IActionResult> OnPostAsync(string? tokens, CancellationToken cancellationToken)
    {
        List<Guid>? requestIds;
        try
        {
            requestIds = JsonSerializer.Deserialize<List<Guid>>(tokens ?? "");
        }
        catch (JsonException)
        {
            return BadRequest();
        }

        if (requestIds is null || requestIds.Count > 100 || requestIds.Contains(Guid.Empty))
            return BadRequest();

        var orders = await db.Orders.AsNoTracking().Include(order => order.Items)
            .Where(order => requestIds.Contains(order.RequestId))
            .OrderByDescending(order => order.Id)
            .ToListAsync(cancellationToken);

        return new JsonResult(orders.Select(order => new
        {
            number = order.Id,
            createdAt = order.CreatedAt.ToUniversalTime().ToString("O"),
            status = OrderFlow.Label(order.Status),
            subtotal = order.Subtotal,
            delivery = order.DeliveryCost,
            total = order.Total,
            items = order.Items.OrderBy(item => item.Id).Select(item => new
            {
                title = item.Title, quantity = item.Quantity, unitPrice = item.UnitPrice
            })
        }));
    }
}
