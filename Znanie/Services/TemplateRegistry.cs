using System.Text.Json;

namespace Znanie.Services;

/// <summary>Описание шаблона сайта (аналог description.php в Битриксе).</summary>
public sealed record TemplateInfo(
    string Id,
    string Name,
    string Description,
    string Version,
    string Author,
    string Folder,
    string LayoutPath,
    string AssetsPath);

/// <summary>
/// Реестр шаблонов: сканирует каталог Templates/ и читает description.json.
/// Аналог каталога local/templates в Битриксе.
/// </summary>
public sealed class TemplateRegistry
{
    private readonly List<TemplateInfo> _templates = [];

    public TemplateRegistry(IWebHostEnvironment environment)
    {
        var root = Path.Combine(environment.ContentRootPath, "Templates");
        if (!Directory.Exists(root))
        {
            return;
        }

        foreach (var directory in Directory.GetDirectories(root))
        {
            var id = Path.GetFileName(directory);
            var descriptionPath = Path.Combine(directory, "description.json");
            if (!File.Exists(descriptionPath))
            {
                continue;
            }

            try
            {
                using var document = JsonDocument.Parse(File.ReadAllText(descriptionPath));
                var rootElement = document.RootElement;
                string Read(string name, string fallback) =>
                    rootElement.TryGetProperty(name, out var value) ? value.GetString() ?? fallback : fallback;

                _templates.Add(new TemplateInfo(
                    Id: id,
                    Name: Read("name", id),
                    Description: Read("description", ""),
                    Version: Read("version", ""),
                    Author: Read("author", ""),
                    Folder: $"Templates/{id}",
                    LayoutPath: $"~/Templates/{id}/_Layout.cshtml",
                    AssetsPath: $"/templates/{id}"));
            }
            catch (JsonException)
            {
                // Битый description.json не должен ронять приложение — просто пропускаем шаблон.
            }
        }

        _templates.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase));
    }

    public IReadOnlyList<TemplateInfo> All => _templates;

    public TemplateInfo? Default => _templates.FirstOrDefault();

    public TemplateInfo? Find(string? id) =>
        string.IsNullOrWhiteSpace(id)
            ? null
            : _templates.FirstOrDefault(template => string.Equals(template.Id, id, StringComparison.OrdinalIgnoreCase));
}
