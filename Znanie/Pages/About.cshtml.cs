using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Pages;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AboutModel(StoreDbContext db) : PageModel
{
    public string Intro { get; private set; } = SiteText.DefaultAboutIntro;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Intro = await db.SiteSettings.Where(setting => setting.Key == SiteText.AboutIntroKey)
            .Select(setting => setting.Value).SingleOrDefaultAsync(cancellationToken) ?? SiteText.DefaultAboutIntro;
    }
}
