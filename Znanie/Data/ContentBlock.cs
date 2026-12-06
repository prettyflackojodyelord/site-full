namespace Znanie.Data;

/// <summary>
/// Набор однотипных записей — аналог инфоблока в Битриксе.
/// Type — аналог типа инфоблока, Code — символьный код конкретного инфоблока.
/// </summary>
public class ContentBlock
{
    public int Id { get; set; }

    public string Type { get; set; } = "lab_content";

    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    public string? Description { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public List<ContentItem> Items { get; set; } = [];
}
