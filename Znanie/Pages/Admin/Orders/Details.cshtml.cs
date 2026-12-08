using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages.Admin.Orders;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DetailsModel(StoreDbContext db) : PageModel
{
    public Order Order { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking().Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.Id == id, cancellationToken);
        if (order is null)
        {
            return NotFound();
        }

        Order = order;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, OrderStatus? previousStatus, OrderStatus? status,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || previousStatus is not OrderStatus previous ||
            status is not OrderStatus next || !OrderFlow.Next(previous).Contains(next))
        {
            return BadRequest("Недопустимый статус заказа.");
        }

        var changed = await db.Orders.Where(order => order.Id == id && order.Status == previous)
            .ExecuteUpdateAsync(setters => setters.SetProperty(order => order.Status, next), cancellationToken);
        if (changed == 0)
        {
            var result = await OnGetAsync(id, cancellationToken);
            if (result is PageResult)
            {
                Response.StatusCode = StatusCodes.Status409Conflict;
                ModelState.AddModelError(string.Empty, "Статус уже изменился. Проверьте текущее состояние заказа.");
            }
            return result;
        }

        return RedirectToPage(new { id });
    }
}
