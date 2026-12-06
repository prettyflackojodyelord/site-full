namespace Znanie.Data;

/// <summary>Тематическая подборка книг — редактируется в админке.</summary>
public class Collection
{
    public int Id { get; set; }

    /// <summary>Часть адреса страницы: /collections/{Slug}.</summary>
    public string Slug { get; set; } = "";

    public string Title { get; set; } = "";

    public string? Description { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public List<CollectionBook> Books { get; set; } = [];
}

/// <summary>Связь подборки с книгой.</summary>
public class CollectionBook
{
    public int CollectionId { get; set; }

    public Collection? Collection { get; set; }

    public string BookId { get; set; } = "";

    public Book? Book { get; set; }

    public int SortOrder { get; set; }
}
