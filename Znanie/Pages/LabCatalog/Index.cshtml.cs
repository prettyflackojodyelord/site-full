using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages.LabCatalog;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class IndexModel(StoreDbContext db) : PageModel
{
    // Учебный каталог показывает пять изданий основного каталога через два раздела.
    public IReadOnlyList<CatalogSection> Sections { get; } =
    [
        new("russian-classics", "Русская классика", ["master-i-margarita", "crime-and-punishment"]),
        new("world-classics", "Зарубежная классика", ["one-hundred-years", "colonel", "love-cholera"]),
    ];

    public CatalogSection? Section { get; private set; }
    public Book? Book { get; private set; }
    public List<Book> Books { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(string? sectionCode, string? bookId, CancellationToken cancellationToken)
    {
        if (sectionCode is null)
        {
            return Page();
        }

        Section = Sections.FirstOrDefault(section => section.Code == sectionCode);
        if (Section is null)
        {
            return NotFound();
        }

        var ids = Section.BookIds;
        var query = db.Books.AsNoTracking().Where(book => book.Genre == sectionCode && ids.Contains(book.Id));
        if (bookId is null)
        {
            Books = await query.OrderBy(book => book.Title).Take(12).ToListAsync(cancellationToken);
            return Page();
        }

        Book = await query.FirstOrDefaultAsync(book => book.Id == bookId, cancellationToken);
        return Book is null ? NotFound() : Page();
    }

    public sealed record CatalogSection(string Code, string Title, string[] BookIds);
}
