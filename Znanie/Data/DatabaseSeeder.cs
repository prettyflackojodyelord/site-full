using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Znanie.Services;

namespace Znanie.Data;

/// <summary>
/// Начальное заполнение базы: книги из books.json, пункты меню, настройки сайта
/// и первая учётная запись сотрудника.
/// </summary>
public static class DatabaseSeeder
{
    public static async Task SeedAsync(StoreDbContext db, IConfiguration configuration, IWebHostEnvironment environment)
    {
        await SeedBooksAsync(db, environment);
        await SeedMenuAsync(db);
        await SeedSettingsAsync(db);
        await SeedStaffAsync(db, configuration);
        await SeedContentAsync(db);
        await SeedFeaturedBannersAsync(db);
        await SeedCollectionsAsync(db);
    }

    private static async Task SeedBooksAsync(StoreDbContext db, IWebHostEnvironment environment)
    {
        if (await db.Books.AnyAsync())
        {
            return;
        }

        var path = Path.Combine(environment.ContentRootPath, "Data", "books.json");
        if (!File.Exists(path))
        {
            return;
        }

        await using var stream = File.OpenRead(path);
        var books = await JsonSerializer.DeserializeAsync<List<Book>>(
            stream, new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? [];

        db.Books.AddRange(books);
        await db.SaveChangesAsync();
    }

    private static async Task SeedMenuAsync(StoreDbContext db)
    {
        if (await db.MenuItems.AnyAsync())
        {
            return;
        }

        db.MenuItems.AddRange(
            CreateMenu("header_nav", [
                ("Главная", "/"),
                ("Каталог", "/catalog"),
                ("Карты", "/site/cards.html"),
                ("О нас", "/site/about.html"),
                ("Контакты", "/site/contacts.html"),
                ("Оплата и доставка", "/site/info.html"),
            ]).Concat(
            CreateMenu("mobile_pages", [
                ("Главная", "/"),
                ("О нас", "/site/about.html"),
                ("Контакты", "/site/contacts.html"),
                ("Оплата и доставка", "/site/info.html"),
            ])));

        await db.SaveChangesAsync();
    }

    private static IEnumerable<MenuItem> CreateMenu(string type, (string Title, string Url)[] links) =>
        links.Select((link, index) => new MenuItem
        {
            MenuType = type,
            Title = link.Title,
            Url = link.Url,
            SortOrder = (index + 1) * 10,
            IsActive = true,
        });

    private static async Task SeedSettingsAsync(StoreDbContext db)
    {
        if (!await db.SiteSettings.AnyAsync(setting => setting.Key == SiteText.AboutIntroKey))
        {
            db.SiteSettings.Add(new SiteSetting { Key = SiteText.AboutIntroKey, Value = SiteText.DefaultAboutIntro });
            await db.SaveChangesAsync();
        }

        var hasTemplate = await db.SiteSettings.AnyAsync(setting => setting.Key == TemplateService.ActiveTemplateKey);
        if (!hasTemplate)
        {
            db.SiteSettings.Add(new SiteSetting { Key = TemplateService.ActiveTemplateKey, Value = "znanie" });
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedStaffAsync(StoreDbContext db, IConfiguration configuration)
    {
        var password = configuration["Staff:SeedAdminPassword"];
        var userName = configuration["Staff:SeedAdminUserName"]?.Trim() ?? "admin";
        if (string.IsNullOrWhiteSpace(password) || userName.Length is 0 or > 100)
        {
            return;
        }
        if (await db.StaffUsers.AnyAsync(user => user.UserName == userName))
        {
            return;
        }

        if (password.Length < 12)
        {
            throw new InvalidOperationException("Staff:SeedAdminPassword must contain at least 12 characters.");
        }

        db.StaffUsers.Add(new StaffUser
        {
            UserName = userName,
            DisplayName = userName,
            PasswordHash = StaffPasswordHasher.Hash(password),
            IsActive = true,
        });

        await db.SaveChangesAsync();
    }

    private static async Task SeedContentAsync(StoreDbContext db)
    {
        if (await db.ContentBlocks.AnyAsync())
        {
            return;
        }

        var social = new ContentBlock
        {
            Type = "lab_content",
            Code = "social_links",
            Name = "Социальные сети",
            Description = "Ссылки на сообщества магазина в шапке сайта.",
            SortOrder = 10,
        };

        social.Items.AddRange([
            CreateContentItem("ВКонтакте", 10, "https://vk.com/znanie_books", "social-links__link--vk"),
            CreateContentItem("Telegram", 20, "https://t.me/znanie_books", "social-links__link--tg"),
            CreateContentItem("YouTube", 30, "https://youtube.com/@znanie_books", "social-links__link--yt"),
            CreateContentItem("Дзен", 40, "https://dzen.ru/znanie_books", "social-links__link--dzen"),
        ]);

        db.ContentBlocks.Add(social);
        await db.SaveChangesAsync();
    }

    private static async Task SeedFeaturedBannersAsync(StoreDbContext db)
    {
        const string marker = "featured_banners.initialized";
        if (await db.SiteSettings.AnyAsync(setting => setting.Key == marker)) return;
        if (!await db.ContentBlocks.AnyAsync(block => block.Code == "featured_banners"))
        {
            var banners = new ContentBlock
            {
                Type = "lab_content", Code = "featured_banners", Name = "Баннеры главной",
                Description = "Слайды с изображением, текстом и ссылкой.", SortOrder = 20
            };
            banners.Items.AddRange([
                Banner("Истории, которые остаются", "Откройте русскую классику заново.",
                    "/catalog/russian-classics", "assets/images/reading-banner.webp", 10),
                Banner("Мир между страниц", "Фантастика и истории о будущем.",
                    "/catalog/science-fiction", "assets/images/space-banner.webp", 20),
                Banner("Книга для вашего вечера", "Выберите следующую историю в каталоге.",
                    "/catalog", "assets/images/window-banner.webp", 30)
            ]);
            db.ContentBlocks.Add(banners);
        }
        db.SiteSettings.Add(new SiteSetting { Key = marker, Value = "1" });
        await db.SaveChangesAsync();
    }

    private static ContentItem Banner(string title, string description, string link, string imagePath, int order)
    {
        var item = CreateContentItem(title, order, link, imagePath: imagePath);
        item.PreviewText = description;
        return item;
    }

    private static async Task SeedCollectionsAsync(StoreDbContext db)
    {
        if (await db.Collections.AnyAsync())
        {
            return;
        }

        var dystopia = new Collection
        {
            Slug = "dystopia-collection",
            Title = "Антиутопии: свобода под вопросом",
            Description = "Книги о человеке, обществе и цене свободы.",
            SortOrder = 10,
        };
        AddBooks(dystopia, "1984", "brave-new-world", "fahrenheit-451", "we", "roadside-picnic");

        var classics = new Collection
        {
            Slug = "russian-classics",
            Title = "Русская классика",
            Description = "Романы, которые сформировали язык и привычку задавать трудные вопросы.",
            SortOrder = 20,
        };
        AddBooks(classics, "crime-and-punishment", "master-i-margarita", "war-and-peace", "anna-karenina", "the-idiot", "dead-souls");

        var shortReads = new Collection
        {
            Slug = "short-reads",
            Title = "Коротко и сильно",
            Description = "Небольшие книги, после которых долго думаешь.",
            SortOrder = 30,
        };
        AddBooks(shortReads, "old-man-and-sea", "little-prince", "flowers-for-algernon", "colonel");

        db.Collections.AddRange(dystopia, classics, shortReads);
        await db.SaveChangesAsync();
    }

    private static void AddBooks(Collection collection, params string[] bookIds)
    {
        for (var index = 0; index < bookIds.Length; index++)
        {
            collection.Books.Add(new CollectionBook
            {
                BookId = bookIds[index],
                SortOrder = (index + 1) * 10,
            });
        }
    }

    private static ContentItem CreateContentItem(
        string title,
        int sortOrder,
        string? link = null,
        string? iconClass = null,
        string? imagePath = null,
        string? bookId = null)
    {
        var item = new ContentItem
        {
            Title = title,
            SortOrder = sortOrder,
            ImagePath = imagePath,
            IsActive = true,
        };

        if (!string.IsNullOrWhiteSpace(bookId))
        {
            item.Properties.Add(new ContentItemProperty { Code = "BOOK_ID", Value = bookId });
        }

        if (!string.IsNullOrWhiteSpace(link))
        {
            item.Properties.Add(new ContentItemProperty { Code = "LINK", Value = link });
        }

        if (!string.IsNullOrWhiteSpace(iconClass))
        {
            item.Properties.Add(new ContentItemProperty { Code = "ICON_CLASS", Value = iconClass });
        }

        return item;
    }
}
