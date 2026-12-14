using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.ViewComponents;

/// <summary>
/// Аналог компонента bitrix:menu. Параметр type — это ROOT_MENU_TYPE:
/// он должен совпадать с типом меню, настроенным в админке.
/// </summary>
public sealed class MenuViewComponent(StoreDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(
        string type = "header_nav",
        int maxLevel = 1,
        string cssClass = "site-nav",
        string ariaLabel = "Основная навигация",
        string? id = null)
    {
        var items = await db.MenuItems
            .AsNoTracking()
            .Where(item => item.MenuType == type && item.IsActive)
            .OrderBy(item => item.SortOrder)
            .ThenBy(item => item.Id)
            .Select(item => new { item.Title, item.Url, item.CssClass })
            .ToListAsync();

        var currentPath = NormalizePath(HttpContext.Request.Path.Value);
        var links = items
            .Select(item => new MenuLink(
                item.Title,
                item.Url == "/site/index.html" ? "/catalog" : item.Url,
                IsCurrent: item.Url is "/site/index.html" or "/catalog" or "/catalog/"
                    ? HttpContext.Request.Path.StartsWithSegments("/catalog")
                    : NormalizePath(item.Url) == currentPath,
                item.CssClass))
            .ToList();

        // maxLevel оставлен для совместимости с MAX_LEVEL; вложенные пункты появятся позже.
        _ = maxLevel;

        return View(new MenuViewModel
        {
            MenuType = type,
            Id = id,
            CssClass = cssClass,
            AriaLabel = ariaLabel,
            Items = links,
        });
    }

    private static string NormalizePath(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return "/";
        }

        var path = url.Split('?', '#')[0];
        if (path.Length > 1)
        {
            path = path.TrimEnd('/');
        }

        return string.IsNullOrEmpty(path) ? "/" : path;
    }
}
