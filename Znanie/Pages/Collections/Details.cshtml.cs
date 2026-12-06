using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages.Collections;

public class DetailsModel(StoreDbContext db) : PageModel
{
    public Collection Collection { get; private set; } = new();

    public IReadOnlyList<Book> Books { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(string slug)
    {
        var collection = await db.Collections
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Slug == slug && candidate.IsActive);

        if (collection is null)
        {
            return NotFound();
        }

        Collection = collection;
        Books = await db.CollectionBooks
            .AsNoTracking()
            .Where(link => link.CollectionId == collection.Id)
            .OrderBy(link => link.SortOrder)
            .Select(link => link.Book!)
            .ToListAsync();

        ViewData["Title"] = $"{collection.Title} — Знание";
        ViewData["Description"] = collection.Description;
        ViewData["Page"] = "collections";

        return Page();
    }
}
