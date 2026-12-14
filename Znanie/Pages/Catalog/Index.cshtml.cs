using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages.Catalog;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class IndexModel(StoreDbContext db, IWebHostEnvironment environment) : PageModel
{
    public IReadOnlyList<GenreInfo> Genres { get; private set; } = [];
    public GenreInfo? Genre { get; private set; }
    public Book? Book { get; private set; }
    public IReadOnlyList<Book> Books { get; private set; } = [];
    public IReadOnlyList<Book> Related { get; private set; } = [];

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public int? YearFrom { get; set; }
    [BindProperty(SupportsGet = true)] public int? YearTo { get; set; }
    [BindProperty(SupportsGet = true)] public decimal? PriceFrom { get; set; }
    [BindProperty(SupportsGet = true)] public decimal? PriceTo { get; set; }
    [BindProperty(SupportsGet = true)] public string Sort { get; set; } = "rating-desc";

    public string SectionUrl(string? genre) => Url.Page("/Catalog/Index", new
    {
        sectionCode = genre, bookId = (string?)null, q = Q, yearFrom = YearFrom,
        yearTo = YearTo, priceFrom = PriceFrom, priceTo = PriceTo,
        sort = Sort == "rating-desc" ? null : Sort
    })!;

    public async Task<IActionResult> OnGetAsync(
        [FromRoute] string? sectionCode, [FromRoute] string? bookId, CancellationToken token)
    {
        Genres = await GenreInfo.LoadAsync(environment);
        IQueryable<Book> query = db.Books.AsNoTracking();
        if (sectionCode != null)
        {
            Genre = Genres.FirstOrDefault(g => g.Id == sectionCode);
            if (Genre == null) return NotFound();
            query = query.Where(b => b.Genre == sectionCode);
        }

        if (bookId != null)
        {
            var book = await query.FirstOrDefaultAsync(b => b.Id == bookId, token);
            if (book == null) return NotFound();
            Book = book;
            Related = await db.Books.AsNoTracking()
                .Where(b => b.Id != book.Id && (b.Author == book.Author || b.Genre == book.Genre))
                .OrderByDescending(b => b.Author == book.Author).ThenByDescending(b => b.Rating)
                .ThenBy(b => b.Id).Take(4).ToListAsync(token);
            return Page();
        }

        if (YearFrom is int start) query = query.Where(b => b.Year >= start);
        if (YearTo is int end) query = query.Where(b => b.Year <= end);
        if (PriceFrom is decimal min) query = query.Where(b => b.Price >= min);
        if (PriceTo is decimal max) query = query.Where(b => b.Price <= max);

        // SQLite не учитывает регистр кириллицы в NOCASE. Поиск и сортировку
        // русских названий выполняем после отбора по жанру, году и цене.
        IEnumerable<Book> matches = await query.ToListAsync(token);
        Q = Q?.Trim();
        if (!string.IsNullOrEmpty(Q))
            matches = matches.Where(b => $"{b.Title} {b.Author} {b.GenreLabel}"
                .Contains(Q, StringComparison.OrdinalIgnoreCase));

        var titles = StringComparer.Create(CultureInfo.GetCultureInfo("ru-RU"), true);
        var ordered = Sort switch
        {
            "price-asc" => matches.OrderBy(b => b.Price),
            "price-desc" => matches.OrderByDescending(b => b.Price),
            "year-asc" => matches.OrderBy(b => b.Year),
            "year-desc" => matches.OrderByDescending(b => b.Year),
            "title-asc" => matches.OrderBy(b => b.Title, titles),
            _ => matches.OrderByDescending(b => b.Rating)
        };
        Books = ordered.ThenBy(b => b.Title, titles).ThenBy(b => b.Id).ToList();
        if (Request.Headers["X-Catalog-Results"] == "1") return Partial("_Results", this);
        return Page();
    }
}
