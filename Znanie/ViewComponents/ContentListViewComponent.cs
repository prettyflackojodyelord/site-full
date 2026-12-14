using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Znanie.Data;
using Znanie.Services;

namespace Znanie.ViewComponents;

/// <summary>
/// Аналог bitrix:news.list. Параметры повторяют привычные из лабы:
/// type — тип инфоблока, code — символьный код, count — сколько вывести,
/// sortBy/order — сортировка, template — имя шаблона компонента.
/// </summary>
public sealed class ContentListViewComponent(StoreDbContext db, CoverResolver covers) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(
        string type = "lab_content",
        string code = "",
        string template = "Default",
        int count = 10,
        string sortBy = "sort",
        string order = "asc")
    {
        var block = await db.ContentBlocks
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate =>
                candidate.Type == type && candidate.Code == code && candidate.IsActive);

        if (block is null)
        {
            return Content(string.Empty);
        }

        var source = db.ContentItems
            .AsNoTracking()
            .Include(item => item.Properties)
            .Where(item => item.ContentBlockId == block.Id && item.IsActive);

        var descending = string.Equals(order, "desc", StringComparison.OrdinalIgnoreCase);
        IOrderedQueryable<ContentItem> ordered = sortBy.ToLowerInvariant() switch
        {
            "name" or "title" => descending
                ? source.OrderByDescending(item => item.Title)
                : source.OrderBy(item => item.Title),
            "created" => descending
                ? source.OrderByDescending(item => item.CreatedAt)
                : source.OrderBy(item => item.CreatedAt),
            _ => descending
                ? source.OrderByDescending(item => item.SortOrder)
                : source.OrderBy(item => item.SortOrder),
        };

        var items = await ordered
            .ThenBy(item => item.Id)
            .Take(Math.Max(1, count))
            .ToListAsync();

        var views = items
            .Select(item =>
            {
                var properties = item.Properties
                    .GroupBy(property => property.Code, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(
                        group => group.Key,
                        group => group.First().Value,
                        StringComparer.OrdinalIgnoreCase);

                return new ContentItemView
                {
                    Id = item.Id,
                    Title = item.Title,
                    PreviewText = item.PreviewText,
                    ImageUrl = NormalizeImage(covers.Resolve(item.ImagePath)),
                    Link = properties.GetValueOrDefault("LINK"),
                    IconClass = properties.GetValueOrDefault("ICON_CLASS"),
                    Properties = properties,
                };
            })
            .ToList();

        // Если у элемента выбрана книга (свойство BOOK_ID), картинка и ссылка берутся
        // из каталога: правка цены, обложки или адреса книги сразу видна на баннере.
        var bookIds = views
            .Select(view => view.Properties.GetValueOrDefault("BOOK_ID"))
            .Where(bookId => !string.IsNullOrWhiteSpace(bookId))
            .Select(bookId => bookId!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (bookIds.Count > 0)
        {
            var books = await db.Books
                .AsNoTracking()
                .Where(book => bookIds.Contains(book.Id))
                .ToDictionaryAsync(book => book.Id, StringComparer.OrdinalIgnoreCase);

            views = views
                .Select(view =>
                {
                    if (!view.Properties.TryGetValue("BOOK_ID", out var bookId)
                        || !books.TryGetValue(bookId, out var book))
                    {
                        return view;
                    }

                    return view with
                    {
                        Title = string.IsNullOrWhiteSpace(view.Title) ? book.Title : view.Title,
                        Link = $"/site/product.html?id={Uri.EscapeDataString(book.Id)}",
                        ImageUrl = code == "featured_banners" ? view.ImageUrl : NormalizeImage(covers.Resolve(book.Cover)),
                    };
                })
                .ToList();
        }

        var viewName = string.IsNullOrWhiteSpace(template) ? "Default" : template;

        return View(viewName, new ContentListViewModel
        {
            Block = block,
            Items = views,
            Template = viewName,
        });
    }

    private static string? NormalizeImage(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        if (path.StartsWith("http", StringComparison.OrdinalIgnoreCase) || path.StartsWith('/'))
        {
            return path;
        }

        return "/site/" + path.TrimStart('/');
    }
}
