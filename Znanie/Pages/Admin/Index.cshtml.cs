using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Znanie.Pages.Admin;

public class IndexModel : PageModel
{
    public void OnGet()
    {
        ViewData["Title"] = "Обзор";
    }
}
