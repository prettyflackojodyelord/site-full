using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages.Admin.Collections;

public class IndexModel(StoreDbContext db) : PageModel
{
    public IReadOnlyList<Row> Collections { get; private set; } = [];

    [BindProperty]
    public NewCollectionInput Input { get; set; } = new();

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostAddAsync()
    {
        var slug = (Input.Slug ?? "").Trim().ToLowerInvariant();
        if (slug.Length > 0)
        {
            var exists = await db.Collections.AnyAsync(collection => collection.Slug == slug);
            if (exists)
            {
                ModelState.AddModelError("Input.Slug", "Подборка с таким адресом уже есть.");
            }
        }

        if (!ModelState.IsValid)
        {
            await LoadAsync();
            return Page();
        }

        var collection = new Collection
        {
            Slug = slug,
            Title = Input.Title.Trim(),
            Description = string.IsNullOrWhiteSpace(Input.Description) ? null : Input.Description.Trim(),
            SortOrder = Input.SortOrder,
            IsActive = true,
        };

        db.Collections.Add(collection);
        await db.SaveChangesAsync();
        return RedirectToPage("./Edit", new { id = collection.Id });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var collection = await db.Collections.FindAsync(id);
        if (collection is not null)
        {
            db.Collections.Remove(collection);
            await db.SaveChangesAsync();
        }

        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        Collections = await db.Collections
            .AsNoTracking()
            .OrderBy(collection => collection.SortOrder)
            .ThenBy(collection => collection.Title)
            .Select(collection => new Row(collection, collection.Books.Count))
            .ToListAsync();
    }

    public sealed record Row(Collection Collection, int BookCount);

    public sealed class NewCollectionInput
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
        public int SortOrder { get; set; } = 100;
    }
}
