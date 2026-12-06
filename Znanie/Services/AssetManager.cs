namespace Znanie.Services;

/// <summary>
/// Аналог Bitrix\Main\Page\Asset: очередь CSS/JS, которую шаблон выводит
/// в &lt;head&gt; (ShowHead) и перед &lt;/body&gt;. Порядок задаётся числом.
/// </summary>
public sealed class AssetManager
{
    private readonly List<(int Order, string Path)> _css = [];
    private readonly List<(int Order, string Path)> _js = [];

    public void AddCss(string path, int order = 100)
    {
        if (!_css.Any(item => item.Path == path))
        {
            _css.Add((order, path));
        }
    }

    public void AddJs(string path, int order = 100)
    {
        if (!_js.Any(item => item.Path == path))
        {
            _js.Add((order, path));
        }
    }

    public IReadOnlyList<string> Css =>
        _css.OrderBy(item => item.Order).Select(item => item.Path).ToList();

    public IReadOnlyList<string> Js =>
        _js.OrderBy(item => item.Order).Select(item => item.Path).ToList();
}
