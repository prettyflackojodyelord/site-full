using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages.Admin.Feedback;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class IndexModel(StoreDbContext db) : PageModel
{
    private const int PageSize = 25;
    public List<FeedbackEntry> Entries { get; private set; } = [];
    public int PageNumber { get; private set; }
    public bool HasNextPage { get; private set; }

    public async Task OnGetAsync(int p, CancellationToken cancellationToken)
    {
        PageNumber = Math.Clamp(p, 1, int.MaxValue / PageSize);
        Entries = await db.FeedbackEntries.AsNoTracking().OrderByDescending(entry => entry.Id)
            .Skip((PageNumber - 1) * PageSize).Take(PageSize + 1).ToListAsync(cancellationToken);
        HasNextPage = Entries.Count > PageSize;
        if (HasNextPage)
        {
            Entries.RemoveAt(PageSize);
        }
    }
}
