using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Znanie.Services;

namespace Znanie.Pages.Admin.Templates;

public class IndexModel(TemplateRegistry registry, TemplateService templates) : PageModel
{
    public IReadOnlyList<TemplateInfo> Templates => registry.All;

    public string ActiveId { get; private set; } = "";

    public async Task OnGetAsync() => ActiveId = (await templates.GetActiveAsync()).Id;

    public async Task<IActionResult> OnPostActivateAsync(string id)
    {
        if (registry.Find(id) is null)
        {
            return NotFound();
        }

        await templates.SetActiveAsync(id);
        return RedirectToPage();
    }
}
