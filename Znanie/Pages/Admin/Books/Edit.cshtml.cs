using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages.Admin.Books;

[RequestFormLimits(MultipartBodyLengthLimit = 3 * 1024 * 1024)]
[RequestSizeLimit(3 * 1024 * 1024)]
public class EditModel(StoreDbContext db, IWebHostEnvironment environment) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Id { get; set; }

    [BindProperty]
    public BookInput Input { get; set; } = new();

    [BindProperty]
    public IFormFile? CoverUpload { get; set; }

    private const int MaxCoverSize = 2 * 1024 * 1024;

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

        var genre = Genres.FirstOrDefault(option => option.Id == Input.Genre);
        if (genre is null)
        {
            ModelState.AddModelError("Input.Genre", "Выберите жанр из списка.");
            return Page();
        }

        BookCoverFile? uploadedCover = null;
        if (CoverUpload is not null)
        {
            uploadedCover = await ReadCoverAsync(CoverUpload, HttpContext.RequestAborted);
            if (uploadedCover is null)
            {
                ModelState.AddModelError(nameof(CoverUpload), "Выберите изображение PNG или JPEG размером до 2 МБ.");
                return Page();
            }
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
                return EditConflict(existing);
            }

            book = existing;
        }

        book.Title = Input.Title.Trim();
        book.Author = Input.Author.Trim();
        book.Genre = Input.Genre;
        book.GenreLabel = genre.Label;
        book.Year = Input.Year;
        book.Price = Input.Price;
        book.OldPrice = Input.OldPrice;
        book.Description = Input.Description?.Trim() ?? "";
        book.Cover = string.IsNullOrWhiteSpace(Input.Cover) ? null : Input.Cover.Trim();
        book.Rating = Input.Rating;
        book.Pages = Input.Pages;
        book.CoverType = string.IsNullOrWhiteSpace(Input.CoverType) ? book.CoverType : Input.CoverType.Trim();
        book.UpdatedAt = DateTime.UtcNow;

        if (uploadedCover is not null)
        {
            var storedCover = IsNew ? null : await db.BookCoverFiles.FindAsync(book.Id);
            if (storedCover is null)
            {
                uploadedCover.BookId = book.Id;
                db.BookCoverFiles.Add(uploadedCover);
            }
            else
            {
                storedCover.MediaType = uploadedCover.MediaType;
                storedCover.Data = uploadedCover.Data;
            }
            book.Cover = $"uploads/books/{Uri.EscapeDataString(book.Id)}?v={book.UpdatedAt.Value.Ticks}";
        }

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            var current = await db.Books.AsNoTracking().SingleOrDefaultAsync(candidate => candidate.Id == book.Id);
            return current is null ? NotFound() : EditConflict(current);
        }
        return RedirectToPage("./Index");
    }

    private IActionResult EditConflict(Book book)
    {
        ModelState.Clear();
        ModelState.AddModelError(string.Empty,
            "Книгу уже изменил другой сотрудник. Проверьте свежие данные и внесите изменения повторно.");
        Input = BookInput.FromBook(book);
        Response.StatusCode = StatusCodes.Status409Conflict;
        return Page();
    }

    private static async Task<BookCoverFile?> ReadCoverAsync(IFormFile upload, CancellationToken cancellationToken)
    {
        if (upload.Length is < 16 or > MaxCoverSize)
        {
            return null;
        }

        using var buffer = new MemoryStream((int)upload.Length);
        await upload.CopyToAsync(buffer, cancellationToken);
        var data = buffer.ToArray();
        byte[] pngSignature = [137, 80, 78, 71, 13, 10, 26, 10, 0, 0, 0, 13];
        string? mediaType = null;
        if (data.Length >= 45 && data.AsSpan().StartsWith(pngSignature) && data.AsSpan(12).StartsWith("IHDR"u8))
        {
            mediaType = "image/png";
        }
        else if (data.Length >= 16 && data[0] == 255 && data[1] == 216 && data[2] == 255 &&
                 data[^2] == 255 && data[^1] == 217)
        {
            mediaType = "image/jpeg";
        }

        return mediaType is null ? null : new BookCoverFile { Data = data, MediaType = mediaType };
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
