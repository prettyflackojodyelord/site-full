using Znanie.Data;

namespace Znanie.ViewComponents;

/// <summary>Элемент инфоблока, подготовленный к выводу в шаблоне.</summary>
public sealed record ContentItemView
{
    public int Id { get; init; }

    public string Title { get; init; } = "";

    public string? PreviewText { get; init; }

    public string? ImageUrl { get; init; }

    public string? Link { get; init; }

    public string? IconClass { get; init; }

    public IReadOnlyDictionary<string, string> Properties { get; init; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}

/// <summary>Данные для шаблона компонента списка.</summary>
public sealed class ContentListViewModel
{
    public ContentBlock Block { get; init; } = new();

    public IReadOnlyList<ContentItemView> Items { get; init; } = [];

    public string Template { get; init; } = "Default";
}
