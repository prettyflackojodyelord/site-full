using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages.Admin.Content;

public class BlockModel(StoreDbContext db) : PageModel
{
    public ContentBlock Block { get; private set; } = new();

    public IReadOnlyList<ContentItem> Items { get; private set; } = [];

    public IReadOnlyList<Book> Books { get; private set; } = [];

    [BindProperty]
    public NewItemInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(string code) =>
        await LoadAsync(code) ? Page() : NotFound();

    public async Task<IActionResult> OnPostAddAsync(string code)
    {
        if (!await LoadAsync(code))
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (string.IsNullOrWhiteSpace(Input.Title) && string.IsNullOrWhiteSpace(Input.BookId))
        {
            ModelState.AddModelError("Input.Title", "Введите название или выберите книгу.");
            return Page();
        }

        if (code == "featured_banners" && string.IsNullOrWhiteSpace(Input.BookId)
            && !Znanie.Services.BannerLink.IsValid(Input.Link))
        {
            ModelState.AddModelError("Input.Link", "Укажите адрес сайта, начинающийся с /, или ссылку http/https.");
            return Page();
        }

        Book? book = null;
        if (!string.IsNullOrWhiteSpace(Input.BookId))
        {
            book = await db.Books
                .AsNoTracking()
                .FirstOrDefaultAsync(candidate => candidate.Id == Input.BookId);
        }

        var item = new ContentItem
        {
            ContentBlockId = Block.Id,
            Title = string.IsNullOrWhiteSpace(Input.Title) ? book?.Title ?? "" : Input.Title.Trim(),
            PreviewText = Trim(Input.PreviewText),
            ImagePath = book is not null ? book.Cover : Trim(Input.ImagePath),
            SortOrder = Input.SortOrder,
            IsActive = true,
        };

        AddProperty(item, "BOOK_ID", Input.BookId);
        AddProperty(item, "LINK", book is not null
            ? $"/site/product.html?id={Uri.EscapeDataString(book.Id)}"
            : Input.Link);
        AddProperty(item, "ICON_CLASS", Input.IconClass);

        db.ContentItems.Add(item);
        await db.SaveChangesAsync();
        return RedirectToPage("./Block", new { code });
    }

    public async Task<IActionResult> OnPostToggleAsync(string code, int id)
    {
        if (string.Equals(code, "home_banners", StringComparison.OrdinalIgnoreCase)) return NotFound();
        var item = await db.ContentItems.FindAsync(id);
        if (item is not null)
        {
            item.IsActive = !item.IsActive;
            await db.SaveChangesAsync();
        }

        return RedirectToPage("./Block", new { code });
    }

    public async Task<IActionResult> OnPostDeleteAsync(string code, int id)
    {
        if (string.Equals(code, "home_banners", StringComparison.OrdinalIgnoreCase)) return NotFound();
        var item = await db.ContentItems.FindAsync(id);
        if (item is not null)
        {
            db.ContentItems.Remove(item);
            await db.SaveChangesAsync();
        }

        return RedirectToPage("./Block", new { code });
    }

    public static string? PropertyValue(ContentItem item, string code) =>
        item.Properties
            .FirstOrDefault(property => string.Equals(property.Code, code, StringComparison.OrdinalIgnoreCase))
            ?.Value;

    private async Task<bool> LoadAsync(string code)
    {
        if (string.Equals(code, "home_banners", StringComparison.OrdinalIgnoreCase)) return false;
        var block = await db.ContentBlocks
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Code == code);

        if (block is null)
        {
            return false;
        }

        Block = block;
        Items = await db.ContentItems
            .AsNoTracking()
            .Include(item => item.Properties)
            .Where(item => item.ContentBlockId == block.Id)
            .OrderBy(item => item.SortOrder)
            .ThenBy(item => item.Id)
            .ToListAsync();

        Books = await db.Books
            .AsNoTracking()
            .OrderBy(book => book.Title)
            .ToListAsync();

        return true;
    }

    private static void AddProperty(ContentItem item, string code, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            item.Properties.Add(new ContentItemProperty { Code = code, Value = value.Trim() });
        }
    }

    private static string? Trim(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public sealed class NewItemInput
    {
        [Display(Name = "Название")]
        public string? Title { get; set; }

        [Display(Name = "Книга из каталога")]
        public string? BookId { get; set; }

        [Display(Name = "Ссылка")]
        public string? Link { get; set; }

        [Display(Name = "CSS-класс")]
        public string? IconClass { get; set; }

        [Display(Name = "Картинка")]
        public string? ImagePath { get; set; }

        [Display(Name = "Подпись")]
        public string? PreviewText { get; set; }

        [Display(Name = "Порядок")]
        public int SortOrder { get; set; } = 100;
    }
}
