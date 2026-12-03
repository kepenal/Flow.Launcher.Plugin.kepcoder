using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Flow.Launcher.Plugin;
using Xunit;

namespace Kepcoder.Tests;

public class FakeApi : DispatchProxy
{
    public readonly List<(string Method, object?[] Args)> Calls = new();
    public Settings Settings = new();

    protected override object? Invoke(MethodInfo? method, object?[]? args)
    {
        Calls.Add((method!.Name, args ?? Array.Empty<object?>()));
        if (method.Name == "LoadSettingJsonStorage") return Settings;
        return method.ReturnType.IsValueType && method.ReturnType != typeof(void) ? Activator.CreateInstance(method.ReturnType) : null;
    }
}

public class PluginTests
{
    private static (Main Plugin, FakeApi Api) Load()
    {
        var api = DispatchProxy.Create<IPublicAPI, FakeApi>();
        var plugin = new Main();
        plugin.Init(new PluginInitContext(new PluginMetadata(), api));
        return (plugin, (FakeApi)(object)api);
    }

    private static Query Typed(string raw)
    {
        var query = new Query { ActionKeyword = "kc" };
        typeof(Query).GetProperty(nameof(Query.OriginalQuery))!.SetValue(query, raw);
        return query;
    }

    [Fact]
    public void EnterCopiesTheResult()
    {
        var (plugin, api) = Load();
        var result = plugin.Query(Typed("kc encode md5 a  b"))[0];
        Assert.True(result.Action!(new ActionContext()));
        var call = api.Calls.Single(c => c.Method == "CopyToClipboard");
        Assert.Equal(Hashes.Find("md5")!.Digest("a  b"), call.Args[0]);
        Assert.NotNull(result.PreviewPanel);
    }

    [Fact]
    public void EnterOnACommandRewritesTheQueryAndStaysOpen()
    {
        var (plugin, api) = Load();
        Assert.False(plugin.Query(Typed("kc"))[0].Action!(new ActionContext()));
        Assert.Equal("kc encode ", api.Calls.Single(c => c.Method == "ChangeQuery").Args[0]);
    }

    [Fact]
    public void EnglishIsTheDefaultAndSettingsApply()
    {
        var (plugin, api) = Load();
        Assert.Equal("encode <text>", plugin.Query(Typed("kc"))[0].Title);
        api.Settings.Language = "Türkçe";
        Assert.Equal("encode <metin>", plugin.Query(Typed("kc"))[0].Title);
    }

    [Theory]
    [InlineData("kc 4545645632134654654654897", "number")]
    [InlineData("kc encode base64 merhaba", "result")]
    [InlineData("kc", "home")]
    public void PanelRenders(string typed, string name)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { Render(typed, name); }
            catch (Exception e) { failure = e; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(failure);
    }

    private static void Render(string typed, string name)
    {
        var rows = Engine.Query(Engine.SearchText(typed, "kc"), new Options());
        var view = new PreviewView(rows[0].Panel, _ => { });
        var style = new Style(typeof(TextBlock));
        style.Setters.Add(new Setter(TextBlock.ForegroundProperty, Brushes.White));
        view.Resources["PreviewItemTitleStyle"] = style;
        view.Resources["SystemAccentColorLight2Brush"] = Brushes.SkyBlue;
        var host = new Border { Background = new SolidColorBrush(Color.FromRgb(32, 32, 32)), Child = view, Width = 360, Height = 620 };
        host.Measure(new Size(360, 620));
        host.Arrange(new Rect(0, 0, 360, 620));
        host.UpdateLayout();
        var bitmap = new RenderTargetBitmap(360, 620, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(host);
        var folder = Environment.GetEnvironmentVariable("KEPCODER_RENDER");
        if (folder == null) return;
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(Path.Combine(folder, name + ".png"));
        png.Save(file);
    }
}
