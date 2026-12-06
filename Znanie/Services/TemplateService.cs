using Microsoft.EntityFrameworkCore;
using Znanie.Data;

namespace Znanie.Services;

/// <summary>
/// Выбор активного шаблона сайта. Аналог поля «Шаблон сайта» в настройках сайта Битрикса:
/// идентификатор хранится в таблице SiteSettings и меняется из админки без правки кода.
/// </summary>
public sealed class TemplateService(StoreDbContext db, TemplateRegistry registry)
{
    public const string ActiveTemplateKey = "site.template";

    public async Task<TemplateInfo> GetActiveAsync()
    {
        var id = await db.SiteSettings
            .AsNoTracking()
            .Where(setting => setting.Key == ActiveTemplateKey)
            .Select(setting => setting.Value)
            .FirstOrDefaultAsync();

        return registry.Find(id)
            ?? registry.Default
            ?? throw new InvalidOperationException("В каталоге Templates/ нет ни одного шаблона с description.json.");
    }

    public async Task<string> GetActiveLayoutPathAsync() => (await GetActiveAsync()).LayoutPath;

    public async Task SetActiveAsync(string templateId)
    {
        if (registry.Find(templateId) is null)
        {
            throw new ArgumentException($"Шаблон «{templateId}» не зарегистрирован.", nameof(templateId));
        }

        var setting = await db.SiteSettings.FirstOrDefaultAsync(item => item.Key == ActiveTemplateKey);
        if (setting is null)
        {
            db.SiteSettings.Add(new SiteSetting { Key = ActiveTemplateKey, Value = templateId });
        }
        else
        {
            setting.Value = templateId;
        }

        await db.SaveChangesAsync();
    }
}
