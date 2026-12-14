using System.Text.Json;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages;

public class IndexModel : PageModel
{
    private static readonly string[] EditorPickIds =
        ["little-prince", "dune", "three-comrades", "name-of-the-rose"];

    private readonly StoreDbContext _db;
    private readonly IWebHostEnvironment _environment;

    public IndexModel(StoreDbContext db, IWebHostEnvironment environment)
    {
        _db = db;
        _environment = environment;
    }

    public int BookCount { get; private set; }

    public IReadOnlyList<Book> Popular { get; private set; } = [];

    public IReadOnlyList<Book> Newest { get; private set; } = [];

    public IReadOnlyList<Book> EditorPicks { get; private set; } = [];

    public IReadOnlyList<GenreInfo> Genres { get; private set; } = [];

    public IReadOnlyList<CollectionCard> Collections { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var books = await _db.Books.AsNoTracking().ToListAsync();

        Popular = books
            .Where(book => book.Rating >= 4.8)
            .OrderByDescending(book => book.Rating)
            .ThenBy(book => book.Title)
            .Take(9)
            .ToList();

        Newest = books
            .OrderByDescending(book => book.Year)
            .ThenBy(book => book.Title)
            .Take(9)
            .ToList();

        EditorPicks = books
            .Where(book => EditorPickIds.Contains(book.Id))
            .OrderBy(book => Array.IndexOf(EditorPickIds, book.Id))
            .ToList();

        Genres = await GenreInfo.LoadAsync(_environment);
        BookCount = books.Count;

        Collections = await _db.Collections
            .AsNoTracking()
            .Where(collection => collection.IsActive)
            .OrderBy(collection => collection.SortOrder)
            .ThenBy(collection => collection.Title)
            .Select(collection => new CollectionCard(
                collection.Slug,
                collection.Title,
                collection.Description,
                collection.Books.Count))
            .ToListAsync();

        ViewData["Title"] = "Знание — книжный магазин";
        ViewData["Description"] = "Книжный магазин Знание — классика, фантастика и книги для вдумчивого чтения.";
        ViewData["Page"] = "home";
    }

}

public sealed class GenreInfo
{
    public static async Task<List<GenreInfo>> LoadAsync(IWebHostEnvironment environment)
    {
        var path = Path.Combine(environment.ContentRootPath, "Data", "genres.json");
        if (!System.IO.File.Exists(path))
        {
            return [];
        }

        await using var stream = System.IO.File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<List<GenreInfo>>(
            stream, new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? [];
    }

    public string Id { get; set; } = "";

    public string Label { get; set; } = "";

    public string Description { get; set; } = "";
}

public sealed record CollectionCard(string Slug, string Title, string? Description, int BookCount);
