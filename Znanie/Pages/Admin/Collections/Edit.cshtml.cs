using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages.Admin.Collections;

public class EditModel(StoreDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty]
    public CollectionInput Input { get; set; } = new();

    public IReadOnlyList<Book> AllBooks { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync()
    {
        var collection = await db.Collections
            .AsNoTracking()
            .Include(candidate => candidate.Books)
            .FirstOrDefaultAsync(candidate => candidate.Id == Id);

        if (collection is null)
        {
            return NotFound();
        }

        await LoadBooksAsync();
        Input = new CollectionInput
        {
            Slug = collection.Slug,
            Title = collection.Title,
            Description = collection.Description,
            SortOrder = collection.SortOrder,
            IsActive = collection.IsActive,
            SelectedBookIds = collection.Books
                .OrderBy(link => link.SortOrder)
                .Select(link => link.BookId)
                .ToList(),
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var collection = await db.Collections.FirstOrDefaultAsync(candidate => candidate.Id == Id);
        if (collection is null)
        {
            return NotFound();
        }

        await LoadBooksAsync();

        var slug = (Input.Slug ?? "").Trim().ToLowerInvariant();
        if (await db.Collections.AnyAsync(candidate => candidate.Slug == slug && candidate.Id != Id))
        {
            ModelState.AddModelError("Input.Slug", "Подборка с таким адресом уже есть.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        collection.Slug = slug;
        collection.Title = Input.Title.Trim();
        collection.Description = string.IsNullOrWhiteSpace(Input.Description) ? null : Input.Description.Trim();
        collection.SortOrder = Input.SortOrder;
        collection.IsActive = Input.IsActive;

        var existing = await db.CollectionBooks
            .Where(link => link.CollectionId == collection.Id)
            .ToListAsync();

        if (existing.Count > 0)
        {
            db.CollectionBooks.RemoveRange(existing);
            await db.SaveChangesAsync();
        }

        var selected = Input.SelectedBookIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var orderedIds = AllBooks
            .Where(book => selected.Contains(book.Id))
            .Select(book => book.Id)
            .ToList();

        for (var index = 0; index < orderedIds.Count; index++)
        {
            db.CollectionBooks.Add(new CollectionBook
            {
                CollectionId = collection.Id,
                BookId = orderedIds[index],
                SortOrder = (index + 1) * 10,
            });
        }

        await db.SaveChangesAsync();
        return RedirectToPage("./Index");
    }

    private async Task LoadBooksAsync()
    {
        AllBooks = await db.Books
            .AsNoTracking()
            .OrderBy(book => book.Title)
            .ToListAsync();
    }

    public sealed class CollectionInput
    {
        [Required(ErrorMessage = "Укажите адрес подборки.")]
        [RegularExpression("^[a-z0-9-]+$", ErrorMessage = "Только строчная латиница, цифры и дефис.")]
        [Display(Name = "Адрес")]
        public string Slug { get; set; } = "";

        [Required(ErrorMessage = "Введите название.")]
        [Display(Name = "Название")]
        public string Title { get; set; } = "";

        [Display(Name = "Описание")]
        public string? Description { get; set; }

        [Display(Name = "Порядок")]
        public int SortOrder { get; set; }

        [Display(Name = "Подборка активна")]
        public bool IsActive { get; set; } = true;

        public List<string> SelectedBookIds { get; set; } = [];
    }
}
