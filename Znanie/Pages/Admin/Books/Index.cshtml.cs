using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages.Admin.Books;

public class IndexModel(StoreDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Q { get; set; }

    public IReadOnlyList<Book> Books { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var books = await db.Books.AsNoTracking().OrderBy(book => book.Title).ToListAsync();

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var query = Q.Trim();
            books = books
                .Where(book => book.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || book.Author.Contains(query, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        Books = books;
    }

    public async Task<IActionResult> OnPostDeleteAsync(string id)
    {
        var book = await db.Books.FindAsync(id);
        if (book is not null)
        {
            db.Books.Remove(book);
            await db.SaveChangesAsync();
        }

        return RedirectToPage(new { Q });
    }
}
