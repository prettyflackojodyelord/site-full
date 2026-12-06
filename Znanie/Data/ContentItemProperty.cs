namespace Znanie.Data;

/// <summary>Дополнительное свойство элемента: LINK, ICON_CLASS и любые другие.</summary>
public class ContentItemProperty
{
    public int Id { get; set; }

    public int ContentItemId { get; set; }

    public ContentItem? Item { get; set; }

    public string Code { get; set; } = "";

    public string Value { get; set; } = "";
}
