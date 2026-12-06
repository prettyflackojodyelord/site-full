using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages.Admin.Menu;

public class IndexModel(StoreDbContext db) : PageModel
{
    public IReadOnlyList<MenuItem> Items { get; private set; } = [];

    public IReadOnlyList<string> Types { get; private set; } = [];

    [BindProperty]
    public NewMenuItem Input { get; set; } = new();

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostAddAsync()
    {
        if (!ModelState.IsValid)
        {
            await LoadAsync();
            return Page();
        }

        db.MenuItems.Add(new MenuItem
        {
            MenuType = Input.MenuType.Trim(),
            Title = Input.Title.Trim(),
            Url = Input.Url.Trim(),
            SortOrder = Input.SortOrder,
            IsActive = true,
        });

        await db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleAsync(int id)
    {
        var item = await db.MenuItems.FindAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        item.IsActive = !item.IsActive;
        await db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var item = await db.MenuItems.FindAsync(id);
        if (item is not null)
        {
            db.MenuItems.Remove(item);
            await db.SaveChangesAsync();
        }

        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        Items = await db.MenuItems
            .AsNoTracking()
            .OrderBy(item => item.MenuType)
            .ThenBy(item => item.SortOrder)
            .ThenBy(item => item.Id)
            .ToListAsync();

        Types = await db.MenuItems
            .AsNoTracking()
            .Select(item => item.MenuType)
            .Distinct()
            .OrderBy(type => type)
            .ToListAsync();
    }

    public sealed class NewMenuItem
    {
        [Required(ErrorMessage = "Укажите тип меню.")]
        [RegularExpression("^[a-z0-9_]+$", ErrorMessage = "Только строчная латиница, цифры и подчёркивание.")]
        [Display(Name = "Тип меню")]
        public string MenuType { get; set; } = "header_nav";

        [Required(ErrorMessage = "Введите название пункта.")]
        [Display(Name = "Название")]
        public string Title { get; set; } = "";

        [Required(ErrorMessage = "Укажите ссылку.")]
        [Display(Name = "Ссылка")]
        public string Url { get; set; } = "/";

        [Display(Name = "Порядок")]
        public int SortOrder { get; set; } = 100;
    }
}
