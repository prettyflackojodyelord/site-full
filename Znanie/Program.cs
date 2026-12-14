using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.WebEncoders;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Znanie.Data;
using Znanie.Services;

// Числа из HTML-форм приходят с точкой (например, рейтинг 4.8),
// поэтому парсим и форматируем их в инвариантной культуре.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

// Кириллица и типографика в Razor выводятся как есть, а не &#x417;... — страницы меньше и читаемее.
// HTML-чувствительные символы (<, >, &, кавычки) по-прежнему экранируются.
builder.Services.Configure<WebEncoderOptions>(options =>
{
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All);
});

builder.Services.AddRazorPages(options =>
{
    // Весь раздел /admin доступен только сотрудникам после входа.
    options.Conventions.AuthorizeFolder("/Admin");
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/account/login";
        options.LogoutPath = "/account/logout";
        options.AccessDeniedPath = "/account/login";
        options.Cookie.Name = "znanie.staff";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();

var databasePath = Path.GetFullPath(
    builder.Configuration["Store:DatabasePath"] ?? "znanie.db",
    builder.Environment.ContentRootPath);
var connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath, ForeignKeys = true }.ToString();
builder.Services.AddDbContext<StoreDbContext>(options =>
    options.UseSqlite(connectionString));

// Аналог Bitrix\Main\Page\Asset: очередь стилей и скриптов для шаблона.
builder.Services.AddScoped<AssetManager>();
builder.Services.AddSingleton<CoverResolver>();
// Реестр шаблонов из каталога Templates/ (аналог local/templates).
builder.Services.AddSingleton<TemplateRegistry>();
// Выбор активного шаблона из SiteSettings (аналог «Шаблон сайта» в настройках сайта).
builder.Services.AddScoped<TemplateService>();

var app = builder.Build();

// Создание базы при первом запуске и начальное заполнение:
// книги из Data/books.json, пункты меню, настройки и первая учётная запись сотрудника.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<StoreDbContext>();
    await db.Database.EnsureCreatedAsync();
    await SchemaUpgrader.EnsureSchemaAsync(db);
    await DatabaseSeeder.SeedAsync(db, app.Configuration, app.Environment);
}

if (args.Contains("--initialize-db")) return;

var useHttpsRedirection = app.Configuration.GetValue("HttpsRedirection:Enabled", true);
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    if (useHttpsRedirection)
    {
        app.UseHsts();
    }
}
if (useHttpsRedirection)
{
    app.UseHttpsRedirection();
}
app.Use(async (context, next) =>
{
    if (HttpMethods.IsGet(context.Request.Method) &&
        context.Request.Path.Equals("/site/contacts.html", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Redirect("/about/contacts" + context.Request.QueryString);
        return;
    }
    if (HttpMethods.IsGet(context.Request.Method) &&
        context.Request.Path.Equals("/site/about.html", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Redirect("/about" + context.Request.QueryString);
        return;
    }
    if (HttpMethods.IsGet(context.Request.Method) &&
        context.Request.Path.Equals("/site/checkout.html", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Redirect("/checkout" + context.Request.QueryString);
        return;
    }
    // Сохраняем адреса из закладок, прежних пунктов меню и баннеров в базе.
    if (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
    {
        var request = context.Request;
        var path = request.Path;
        if (path == "/site/index.html" || path == "/site/category.html" || path == "/site/search.html")
        {
            var genre = request.Query["genre"].ToString();
            var target = "/catalog";
            if (genre.Length > 0) target += "/" + Uri.EscapeDataString(genre);
            var filters = QueryString.Create(request.Query.Where(p =>
                !p.Key.Equals("genre", StringComparison.OrdinalIgnoreCase)));
            context.Response.Redirect(target + filters);
            return;
        }
        if (path == "/site/product.html")
        {
            var id = request.Query["id"].ToString();
            var db = context.RequestServices.GetRequiredService<StoreDbContext>();
            var genre = await db.Books.Where(b => b.Id == id).Select(b => b.Genre)
                .FirstOrDefaultAsync(context.RequestAborted);
            if (genre == null)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }
            context.Response.Redirect($"/catalog/{Uri.EscapeDataString(genre)}/{Uri.EscapeDataString(id)}");
            return;
        }
    }
    await next(context);
});
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/books", async (StoreDbContext db) =>
    await db.Books.AsNoTracking().OrderBy(book => book.Title).ToListAsync());
app.MapGet("/api/books/{id}", async (string id, StoreDbContext db) =>
    await db.Books.AsNoTracking().FirstOrDefaultAsync(book => book.Id == id)
        is { } book ? Results.Ok(book) : Results.NotFound());

// Собирает window.BOOKS и window.GENRES для статических страниц витрины в wwwroot/site.
app.MapGet("/api/catalog.js", async (StoreDbContext db, HttpContext context, CoverResolver covers) =>
{
    var books = await db.Books.AsNoTracking().ToListAsync();
    foreach (var book in books) book.Cover = covers.Resolve(book.Cover);
    var genres = await File.ReadAllTextAsync(Path.Combine(app.Environment.ContentRootPath, "Data", "genres.json"));
    var json = System.Text.Json.JsonSerializer.Serialize(books, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
    context.Response.Headers.CacheControl = "no-store";
    return Results.Content($"window.BOOKS = {json};\nwindow.GENRES = {genres};", "application/javascript; charset=utf-8");
});

app.MapGet("/site/uploads/books/{id}", async (string id, StoreDbContext db, HttpContext context) =>
{
    var cover = await db.BookCoverFiles.AsNoTracking().SingleOrDefaultAsync(item => item.BookId == id);
    if (cover is null) return Results.NotFound();
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers.CacheControl = "no-cache";
    return Results.File(cover.Data, cover.MediaType);
});

app.MapGet("/site/uploads/content/{id:int}", async (int id, StoreDbContext db, HttpContext context) =>
{
    var image = await db.ContentImages.AsNoTracking().SingleOrDefaultAsync(item => item.ContentItemId == id);
    if (image is null) return Results.NotFound();
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers.CacheControl = "no-cache";
    return Results.File(image.Data, image.MediaType);
});

app.MapRazorPages();
app.Run();
