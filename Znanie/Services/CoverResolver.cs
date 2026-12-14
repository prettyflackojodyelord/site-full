using System.Text.RegularExpressions;

namespace Znanie.Services;

public sealed class CoverResolver(IWebHostEnvironment environment)
{
    private static readonly Regex OpenLibraryCover = new(
        @"\Ahttps://covers\.openlibrary\.org/b/id/([0-9]+)-M\.jpg\z",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public string? Resolve(string? cover)
    {
        if (string.IsNullOrEmpty(cover)) return cover;
        var match = OpenLibraryCover.Match(cover);
        if (!match.Success) return cover;
        var name = $"ol-{match.Groups[1].Value}.webp";
        var file = Path.Combine(environment.WebRootPath, "site", "assets", "covers", name);
        return File.Exists(file) ? $"/site/assets/covers/{name}" : cover;
    }
}
