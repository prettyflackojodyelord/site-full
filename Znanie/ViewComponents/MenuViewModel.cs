namespace Znanie.ViewComponents;

/// <summary>Ссылка меню, уже подготовленная к выводу в шаблоне.</summary>
public sealed record MenuLink(string Title, string Url, bool IsCurrent, string? CssClass);

/// <summary>Данные для шаблона компонента меню.</summary>
public sealed class MenuViewModel
{
    public string MenuType { get; init; } = "";

    public string? Id { get; init; }

    public string CssClass { get; init; } = "site-nav";

    public string AriaLabel { get; init; } = "Основная навигация";

    public IReadOnlyList<MenuLink> Items { get; init; } = [];
}
