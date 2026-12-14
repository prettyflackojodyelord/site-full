using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages.Admin.Content;

[RequestFormLimits(MultipartBodyLengthLimit = 3 * 1024 * 1024)]
[RequestSizeLimit(3 * 1024 * 1024)]
public class EditModel(StoreDbContext db) : PageModel
{
    public ContentBlock Block { get; private set; } = new();

    public IReadOnlyList<Book> Books { get; private set; } = [];

    [BindProperty]
    public EditInput Input { get; set; } = new();

    [BindProperty]
    public IFormFile? ImageUpload { get; set; }

    public async Task<IActionResult> OnGetAsync(string code, int id)
    {
        var block = await LoadBlockAsync(code);
        var item = await db.ContentItems
            .AsNoTracking()
            .Include(candidate => candidate.Properties)
            .FirstOrDefaultAsync(candidate => candidate.Id == id);

        if (block is null || item is null || item.ContentBlockId != block.Id)
        {
            return NotFound();
        }

        Block = block;
        await LoadBooksAsync();
        Input = new EditInput
        {
            Title = item.Title,
            BookId = PropertyValue(item, "BOOK_ID"),
            Link = PropertyValue(item, "LINK"),
            IconClass = PropertyValue(item, "ICON_CLASS"),
            ImagePath = item.ImagePath,
            PreviewText = item.PreviewText,
            SortOrder = item.SortOrder,
            IsActive = item.IsActive,
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string code, int id)
    {
        var block = await LoadBlockAsync(code);
        var item = await db.ContentItems
            .Include(candidate => candidate.Properties)
            .FirstOrDefaultAsync(candidate => candidate.Id == id);

        if (block is null || item is null || item.ContentBlockId != block.Id)
        {
            return NotFound();
        }

        Block = block;
        await LoadBooksAsync();
        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (code == "featured_banners" && string.IsNullOrWhiteSpace(Input.BookId)
            && !Znanie.Services.BannerLink.IsValid(Input.Link))
        {
            ModelState.AddModelError("Input.Link", "Укажите адрес сайта, начинающийся с /, или ссылку http/https.");
            return Page();
        }

        BookCoverFile? uploadedImage = null;
        if (ImageUpload is not null)
        {
            uploadedImage = await Znanie.Pages.Admin.Books.EditModel.ReadCoverAsync(ImageUpload, HttpContext.RequestAborted);
            if (uploadedImage is null)
            {
                ModelState.AddModelError(nameof(ImageUpload), "Выберите изображение PNG или JPEG размером до 2 МБ.");
                return Page();
            }
        }

        var previousBookId = PropertyValue(item, "BOOK_ID");
        var previousBookTitle = string.IsNullOrWhiteSpace(previousBookId)
            ? null
            : (await db.Books.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Id == previousBookId))?.Title;

        Book? selectedBook = null;
        if (!string.IsNullOrWhiteSpace(Input.BookId))
        {
            selectedBook = await db.Books
                .AsNoTracking()
                .FirstOrDefaultAsync(candidate => candidate.Id == Input.BookId);
        }

        var title = Input.Title.Trim();
        if (selectedBook is not null)
        {
            var titleWasOldBook = string.IsNullOrWhiteSpace(title)
                || (previousBookTitle is not null
                    && title.Contains(previousBookTitle, StringComparison.OrdinalIgnoreCase));

            if (titleWasOldBook)
            {
                title = selectedBook.Title;
            }
        }

        item.Title = title;
        item.PreviewText = Trim(Input.PreviewText);
        item.ImagePath = code == "featured_banners" ? Trim(Input.ImagePath) : selectedBook?.Cover ?? Trim(Input.ImagePath);
        if (uploadedImage is not null)
        {
            var storedImage = await db.ContentImages.FindAsync(item.Id);
            if (storedImage is null)
            {
                storedImage = new ContentImage { ContentItemId = item.Id };
                db.ContentImages.Add(storedImage);
            }
            storedImage.MediaType = uploadedImage.MediaType;
            storedImage.Data = uploadedImage.Data;
            item.ImagePath = $"/site/uploads/content/{item.Id}?v={DateTime.UtcNow.Ticks}";
        }
        item.SortOrder = Input.SortOrder;
        item.IsActive = Input.IsActive;

        SetProperty(item, "BOOK_ID", Input.BookId);
        SetProperty(item, "LINK", selectedBook is not null
            ? $"/site/product.html?id={Uri.EscapeDataString(selectedBook.Id)}"
            : Input.Link);
        SetProperty(item, "ICON_CLASS", Input.IconClass);

        await db.SaveChangesAsync();
        return RedirectToPage("./Block", new { code });
    }

    private Task<ContentBlock?> LoadBlockAsync(string code) =>
        db.ContentBlocks.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Code == code && candidate.Code != "home_banners");

    private async Task LoadBooksAsync() =>
        Books = await db.Books.AsNoTracking().OrderBy(book => book.Title).ToListAsync();

    private static string? PropertyValue(ContentItem item, string code) =>
        item.Properties
            .FirstOrDefault(property => string.Equals(property.Code, code, StringComparison.OrdinalIgnoreCase))
            ?.Value;

    private static void SetProperty(ContentItem item, string code, string? value)
    {
        var property = item.Properties
            .FirstOrDefault(candidate => string.Equals(candidate.Code, code, StringComparison.OrdinalIgnoreCase));

        if (string.IsNullOrWhiteSpace(value))
        {
            if (property is not null)
            {
                item.Properties.Remove(property);
            }

            return;
        }

        if (property is null)
        {
            item.Properties.Add(new ContentItemProperty { Code = code, Value = value.Trim() });
        }
        else
        {
            property.Value = value.Trim();
        }
    }

    private static string? Trim(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public sealed class EditInput
    {
        [Required(ErrorMessage = "Введите название.")]
        [Display(Name = "Название")]
        public string Title { get; set; } = "";

        [Display(Name = "Ссылка")]
        public string? Link { get; set; }

        [Display(Name = "Книга из каталога")]
        public string? BookId { get; set; }

        [Display(Name = "CSS-класс")]
        public string? IconClass { get; set; }

        [Display(Name = "Картинка")]
        public string? ImagePath { get; set; }

        [Display(Name = "Подпись")]
        public string? PreviewText { get; set; }

        [Display(Name = "Порядок")]
        public int SortOrder { get; set; }

        [Display(Name = "Элемент активен")]
        public bool IsActive { get; set; } = true;
    }
}
