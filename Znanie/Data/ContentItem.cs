namespace Znanie.Data;

/// <summary>Элемент инфоблока — одна запись: соцсеть, баннер, новость.</summary>
public class ContentItem
{
    public int Id { get; set; }

    public int ContentBlockId { get; set; }

    public ContentBlock? Block { get; set; }

    /// <summary>Аналог NAME.</summary>
    public string Title { get; set; } = "";

    /// <summary>Аналог PREVIEW_TEXT.</summary>
    public string? PreviewText { get; set; }

    /// <summary>Аналог PREVIEW_PICTURE — путь к картинке.</summary>
    public string? ImagePath { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<ContentItemProperty> Properties { get; set; } = [];
}
