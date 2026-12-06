namespace Znanie.Data;

/// <summary>
/// Пункт меню сайта. Аналог меню «1С-Битрикс»: у меню есть тип (ROOT_MENU_TYPE),
/// а пункты хранятся в базе и редактируются в админке.
/// </summary>
public class MenuItem
{
    public int Id { get; set; }

    /// <summary>Тип меню, например header_nav или mobile_pages.</summary>
    public string MenuType { get; set; } = "header_nav";

    public string Title { get; set; } = "";

    public string Url { get; set; } = "";

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public string? CssClass { get; set; }
}
