using System.Globalization;
using System.Windows.Controls;
using Flow.Launcher.Plugin;

namespace Kepcoder;

public class Main : IPlugin, ISettingProvider
{
    private const string Icon = "Images/icon.png";

    private PluginInitContext _context = null!;
    private Settings _settings = null!;

    public void Init(PluginInitContext context)
    {
        _context = context;
        _settings = context.API.LoadSettingJsonStorage<Settings>();
    }

    public Control CreateSettingPanel() => new SettingsView(_settings, () => _context.API.SaveSettingJsonStorage<Settings>());

    public List<Result> Query(Query query)
    {
        var keyword = query.ActionKeyword ?? "";
        var language = _settings.Language switch
        {
            "Türkçe" => "tr",
            "Auto" when CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" => "tr",
            _ => "en",
        };
        var options = new Options(language, keyword, _settings.Uppercase, _settings.ShowHashes, _settings.ShowCiphers);
        var search = Engine.SearchText(query.OriginalQuery, keyword);
        return Engine.Query(search, options).Select(ToResult).ToList();
    }

    private Result ToResult(Row row, int position) => new()
    {
        Title = row.Title,
        SubTitle = row.SubTitle,
        IcoPath = Icon,
        Score = 1000 - position * 10,
        AddSelectedCount = false,
        CopyText = row.Copy ?? row.Title,
        AutoCompleteText = row.NextQuery ?? "",
        PreviewPanel = new Lazy<UserControl>(() => new PreviewView(row.Panel, Copy)),
        Action = _ =>
        {
            if (row.Copy != null)
            {
                Copy(row.Copy);
                return true;
            }
            if (row.NextQuery != null) _context.API.ChangeQuery(row.NextQuery, true);
            return false;
        },
    };

    private void Copy(string text) => _context.API.CopyToClipboard(text, false, true);
}
