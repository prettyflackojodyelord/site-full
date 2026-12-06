using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages.Admin.Books;

public class EditModel(StoreDbContext db, IWebHostEnvironment environment) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Id { get; set; }

    [BindProperty]
    public BookInput Input { get; set; } = new();

    public IReadOnlyList<GenreOption> Genres { get; private set; } = [];

    public bool IsNew { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        Genres = await LoadGenresAsync();

        if (string.IsNullOrWhiteSpace(Id))
        {
            IsNew = true;
            Input = new BookInput
            {
                Year = DateTime.UtcNow.Year,
                Rating = 4.5,
                Pages = 300,
                CoverType = "Твёрдый переплёт",
            };
            return Page();
        }

        var book = await db.Books.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Id == Id);
        if (book is null)
        {
            return NotFound();
        }

        IsNew = false;
        Input = BookInput.FromBook(book);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        Genres = await LoadGenresAsync();
        IsNew = string.IsNullOrWhiteSpace(Id);

        if (!ModelState.IsValid)
        {
            return Page();
        }

        Book book;

        if (IsNew)
        {
            var newId = (Input.Id ?? "").Trim().ToLowerInvariant();
            if (!System.Text.RegularExpressions.Regex.IsMatch(newId, "^[a-z0-9-]+$"))
            {
                ModelState.AddModelError("Input.Id", "Только строчная латиница, цифры и дефис.");
                return Page();
            }

            if (await db.Books.AnyAsync(candidate => candidate.Id == newId))
            {
                ModelState.AddModelError("Input.Id", "Книга с таким идентификатором уже есть.");
                return Page();
            }

            book = new Book { Id = newId };
            db.Books.Add(book);
        }
        else
        {
            var existing = await db.Books.FirstOrDefaultAsync(candidate => candidate.Id == Id);
            if (existing is null)
            {
                return NotFound();
            }

            if ((existing.UpdatedAt?.Ticks ?? 0) != Input.Version)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Эту книгу уже изменил другой сотрудник. Ниже — свежие данные: проверьте их и сохраните снова.");
                Input = BookInput.FromBook(existing);
                return Page();
            }

            book = existing;
        }

        book.Title = Input.Title.Trim();
        book.Author = Input.Author.Trim();
        book.Genre = Input.Genre;
        book.GenreLabel = Genres.FirstOrDefault(genre => genre.Id == Input.Genre)?.Label ?? book.GenreLabel;
        book.Year = Input.Year;
        book.Price = Input.Price;
        book.OldPrice = Input.OldPrice;
        book.Description = Input.Description?.Trim() ?? "";
        book.Cover = string.IsNullOrWhiteSpace(Input.Cover) ? null : Input.Cover.Trim();
        book.Rating = Input.Rating;
        book.Pages = Input.Pages;
        book.CoverType = string.IsNullOrWhiteSpace(Input.CoverType) ? book.CoverType : Input.CoverType.Trim();
        book.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        return RedirectToPage("./Index");
    }

    private async Task<IReadOnlyList<GenreOption>> LoadGenresAsync()
    {
        var path = Path.Combine(environment.ContentRootPath, "Data", "genres.json");
        if (!System.IO.File.Exists(path))
        {
            return [];
        }

        await using var stream = System.IO.File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<List<GenreOption>>(
            stream, new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? [];
    }

    public sealed class GenreOption
    {
        public string Id { get; set; } = "";

        public string Label { get; set; } = "";
    }

    public sealed class BookInput
    {
        [Display(Name = "Идентификатор")]
        public string Id { get; set; } = "";

        [Required(ErrorMessage = "Введите название.")]
        [Display(Name = "Название")]
        public string Title { get; set; } = "";

        [Required(ErrorMessage = "Введите автора.")]
        [Display(Name = "Автор")]
        public string Author { get; set; } = "";

        [Required(ErrorMessage = "Выберите жанр.")]
        [Display(Name = "Жанр")]
        public string Genre { get; set; } = "";

        [Range(0, 2100, ErrorMessage = "Год должен быть от 0 до 2100.")]
        [Display(Name = "Год")]
        public int Year { get; set; }

        [Range(0, 1000000, ErrorMessage = "Цена должна быть неотрицательной.")]
        [Display(Name = "Цена")]
        public decimal Price { get; set; }

        [Range(0, 1000000, ErrorMessage = "Старая цена должна быть неотрицательной.")]
        [Display(Name = "Старая цена")]
        public decimal? OldPrice { get; set; }

        [Display(Name = "Описание")]
        public string? Description { get; set; }

        [Display(Name = "Обложка")]
        public string? Cover { get; set; }

        [Range(0, 5, ErrorMessage = "Рейтинг от 0 до 5.")]
        [Display(Name = "Рейтинг")]
        public double Rating { get; set; } = 4.5;

        [Range(0, 20000, ErrorMessage = "Некорректное число страниц.")]
        [Display(Name = "Страниц")]
        public int Pages { get; set; }

        [Display(Name = "Переплёт")]
        public string? CoverType { get; set; }

        public long Version { get; set; }

        public static BookInput FromBook(Book book) => new()
        {
            Id = book.Id,
            Title = book.Title,
            Author = book.Author,
            Genre = book.Genre,
            Year = book.Year,
            Price = book.Price,
            OldPrice = book.OldPrice,
            Description = book.Description,
            Cover = book.Cover,
            Rating = book.Rating,
            Pages = book.Pages,
            CoverType = book.CoverType,
            Version = book.UpdatedAt?.Ticks ?? 0,
        };
    }
}
