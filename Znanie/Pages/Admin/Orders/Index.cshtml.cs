using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages.Admin.Orders;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class IndexModel(StoreDbContext db) : PageModel
{
    private const int PageSize = 25;

    [BindProperty(SupportsGet = true)]
    public int? Number { get; set; }
    [BindProperty(SupportsGet = true)]
    public OrderStatus? Status { get; set; }

    public int PageNumber { get; private set; }
    public bool HasNextPage { get; private set; }
    public List<Order> Orders { get; private set; } = [];

    public async Task OnGetAsync(int p, CancellationToken cancellationToken)
    {
        PageNumber = Math.Clamp(p, 1, int.MaxValue / PageSize);
        var query = db.Orders.AsNoTracking();
        if (Number is int number)
        {
            query = query.Where(order => order.Id == number);
        }
        if (Status is OrderStatus status)
        {
            query = query.Where(order => order.Status == status);
        }

        Orders = await query.OrderByDescending(order => order.Id).Skip((PageNumber - 1) * PageSize)
            .Take(PageSize + 1).ToListAsync(cancellationToken);
        HasNextPage = Orders.Count > PageSize;
        if (HasNextPage)
        {
            Orders.RemoveAt(PageSize);
        }
    }
}
