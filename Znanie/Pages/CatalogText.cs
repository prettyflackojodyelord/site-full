namespace Znanie.Pages;

public static class CatalogText
{
    public static string Count(int count)
    {
        var noun = (count % 100) is >= 11 and <= 14 ? "книг" : (count % 10) switch
        {
            1 => "книга", 2 or 3 or 4 => "книги", _ => "книг"
        };
        return $"{count} {noun}";
    }
}
