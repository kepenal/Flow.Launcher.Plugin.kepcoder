using System.Windows;
using System.Windows.Controls;

namespace Kepcoder;

public sealed class Settings
{
    public string Language { get; set; } = "English";
    public bool ShowHashes { get; set; } = true;
    public bool ShowCiphers { get; set; } = true;
    public bool Uppercase { get; set; }
}

public sealed class SettingsView : UserControl
{
    public SettingsView(Settings settings, Action save)
    {
        var stack = new StackPanel { Margin = new Thickness(70, 10, 18, 10) };

        var language = new ComboBox { ItemsSource = new[] { "English", "Türkçe", "Auto" }, Width = 160, HorizontalAlignment = HorizontalAlignment.Left };
        language.SelectedItem = settings.Language;
        language.SelectionChanged += (_, _) =>
        {
            settings.Language = language.SelectedItem as string ?? "English";
            save();
        };
        stack.Children.Add(Label("Language"));
        stack.Children.Add(language);

        stack.Children.Add(Check("Show hashes in the encode list", settings.ShowHashes, v => settings.ShowHashes = v, save));
        stack.Children.Add(Check("Show ROT13, ROT47 and reverse when decoding", settings.ShowCiphers, v => settings.ShowCiphers = v, save));
        stack.Children.Add(Check("Uppercase hex and hashes", settings.Uppercase, v => settings.Uppercase = v, save));
        stack.Children.Add(Label("Keyword (default: kc): change it with Flow's own \"Action keyword\" button on this page.\n" +
                                 "Side panel: press F1 in the search window, or enable \"Always Preview\" in Flow's settings."));
        Content = stack;
    }

    private static TextBlock Label(string text)
    {
        var label = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 6) };
        label.SetResourceReference(TextBlock.ForegroundProperty, "Color05B");
        return label;
    }

    private static CheckBox Check(string text, bool value, Action<bool> set, Action save)
    {
        var box = new CheckBox { Content = text, IsChecked = value, Margin = new Thickness(0, 10, 0, 0) };
        box.Click += (_, _) =>
        {
            set(box.IsChecked == true);
            save();
        };
        return box;
    }
}
