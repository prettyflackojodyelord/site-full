using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages.Admin.Menu;

public class EditModel(StoreDbContext db) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var item = await db.MenuItems.AsNoTracking().FirstOrDefaultAsync(candidate => candidate.Id == id);
        if (item is null)
        {
            return NotFound();
        }

        Input = new InputModel
        {
            Id = item.Id,
            MenuType = item.MenuType,
            Title = item.Title,
            Url = item.Url,
            SortOrder = item.SortOrder,
            IsActive = item.IsActive,
            CssClass = item.CssClass,
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var item = await db.MenuItems.FindAsync(Input.Id);
        if (item is null)
        {
            return NotFound();
        }

        item.MenuType = Input.MenuType.Trim();
        item.Title = Input.Title.Trim();
        item.Url = Input.Url.Trim();
        item.SortOrder = Input.SortOrder;
        item.IsActive = Input.IsActive;
        item.CssClass = string.IsNullOrWhiteSpace(Input.CssClass) ? null : Input.CssClass.Trim();

        await db.SaveChangesAsync();
        return RedirectToPage("./Index");
    }

    public sealed class InputModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Укажите тип меню.")]
        [RegularExpression("^[a-z0-9_]+$", ErrorMessage = "Только строчная латиница, цифры и подчёркивание.")]
        [Display(Name = "Тип меню")]
        public string MenuType { get; set; } = "";

        [Required(ErrorMessage = "Введите название пункта.")]
        [Display(Name = "Название")]
        public string Title { get; set; } = "";

        [Required(ErrorMessage = "Укажите ссылку.")]
        [Display(Name = "Ссылка")]
        public string Url { get; set; } = "";

        [Display(Name = "Порядок")]
        public int SortOrder { get; set; }

        [Display(Name = "Пункт активен")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "CSS-класс")]
        public string? CssClass { get; set; }
    }
}
