using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages.Admin;

public class SiteTextModel(StoreDbContext db) : PageModel
{
    [BindProperty, Required(ErrorMessage = "Введите текст."), StringLength(1000)]
    public string Intro { get; set; } = "";

    [BindProperty, Required, StringLength(1000)]
    public string PreviousIntro { get; set; } = "";

    [TempData]
    public bool Saved { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Intro = await CurrentIntroAsync(cancellationToken);
        PreviousIntro = Intro;
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var intro = Intro.Trim();
        var changed = await db.SiteSettings.Where(setting => setting.Key == SiteText.AboutIntroKey && setting.Value == PreviousIntro)
            .ExecuteUpdateAsync(setters => setters.SetProperty(setting => setting.Value, intro), cancellationToken);

        if (changed == 0)
        {
            PreviousIntro = await CurrentIntroAsync(cancellationToken);
            ModelState.Remove(nameof(PreviousIntro));
            ModelState.AddModelError(string.Empty, "Текст уже изменил другой сотрудник. Сверьте его с версией на сайте. Нажмите «Сохранить» повторно, чтобы применить ваш вариант.");
            return Page();
        }

        Saved = true;
        return RedirectToPage();
    }

    private Task<string> CurrentIntroAsync(CancellationToken cancellationToken) =>
        db.SiteSettings.Where(setting => setting.Key == SiteText.AboutIntroKey)
            .Select(setting => setting.Value).SingleAsync(cancellationToken);
}
