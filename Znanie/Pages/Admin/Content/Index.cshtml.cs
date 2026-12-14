using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages.Admin.Content;

public class IndexModel(StoreDbContext db) : PageModel
{
    public IReadOnlyList<BlockRow> Blocks { get; private set; } = [];

    [BindProperty]
    public NewBlockInput Input { get; set; } = new();

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostAddAsync()
    {
        var code = (Input.Code ?? "").Trim().ToLowerInvariant();
        if (code == "home_banners")
        {
            ModelState.AddModelError("Input.Code", "Этот код больше не используется.");
        }
        if (code.Length > 0)
        {
            var exists = await db.ContentBlocks.AnyAsync(block => block.Type == Input.Type && block.Code == code);
            if (exists)
            {
                ModelState.AddModelError("Input.Code", "Инфоблок с таким кодом уже существует.");
            }
        }

        if (!ModelState.IsValid)
        {
            await LoadAsync();
            return Page();
        }

        db.ContentBlocks.Add(new ContentBlock
        {
            Type = Input.Type.Trim(),
            Code = code,
            Name = Input.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(Input.Description) ? null : Input.Description.Trim(),
            SortOrder = Input.SortOrder,
            IsActive = true,
        });

        await db.SaveChangesAsync();
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var block = await db.ContentBlocks.FindAsync(id);
        if (block is not null)
        {
            db.ContentBlocks.Remove(block);
            await db.SaveChangesAsync();
        }

        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        Blocks = await db.ContentBlocks
            .AsNoTracking()
            .Where(block => block.Code != "home_banners")
            .OrderBy(block => block.SortOrder)
            .ThenBy(block => block.Name)
            .Select(block => new BlockRow(block, block.Items.Count))
            .ToListAsync();
    }

    public sealed record BlockRow(ContentBlock Block, int ItemCount);

    public sealed class NewBlockInput
    {
        [Required(ErrorMessage = "Укажите код инфоблока.")]
        [RegularExpression("^[a-z0-9_]+$", ErrorMessage = "Только строчная латиница, цифры и подчёркивание.")]
        [Display(Name = "Код")]
        public string Code { get; set; } = "";

        [Required(ErrorMessage = "Введите название.")]
        [Display(Name = "Название")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Укажите тип.")]
        [Display(Name = "Тип")]
        public string Type { get; set; } = "lab_content";

        [Display(Name = "Описание")]
        public string? Description { get; set; }

        [Display(Name = "Порядок")]
        public int SortOrder { get; set; } = 100;
    }
}
