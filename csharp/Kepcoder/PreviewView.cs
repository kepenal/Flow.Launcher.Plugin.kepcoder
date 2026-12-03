using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace Kepcoder;

public sealed class PreviewView : UserControl
{
    private const int BytesShown = 64;
    private static readonly FontFamily Mono = new("Cascadia Mono, Consolas, Courier New");

    public PreviewView(IReadOnlyList<Section> sections, Action<string> copy)
    {
        var stack = new StackPanel { Margin = new Thickness(12, 6, 12, 12) };
        foreach (var section in sections) stack.Children.Add(Block(section, copy));
        Content = new ScrollViewer
        {
            Content = stack,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false,
        };
        Focusable = false;
    }

    private static TextBlock Text(double size, double opacity, TextAlignment alignment = TextAlignment.Center)
    {
        var block = new TextBlock();
        block.SetResourceReference(StyleProperty, "PreviewItemTitleStyle");
        block.FontSize = size;
        block.FontWeight = FontWeights.Normal;
        block.Opacity = opacity;
        block.TextAlignment = alignment;
        block.TextWrapping = TextWrapping.Wrap;
        block.HorizontalAlignment = HorizontalAlignment.Stretch;
        block.Margin = new Thickness(0);
        block.MaxHeight = double.PositiveInfinity;
        block.TextTrimming = TextTrimming.None;
        return block;
    }

    private static UIElement Block(Section section, Action<string> copy)
    {
        var block = new StackPanel { Margin = new Thickness(0, 6, 0, 6) };
        if (section.Label.Length > 0)
        {
            var caption = Text(12, 0.5);
            caption.Text = section.Label;
            block.Children.Add(caption);
        }

        if (section.Kind == SectionKind.Bits) block.Children.Add(Bits(section.Value));
        else
        {
            var prose = section.Kind == SectionKind.Prose;
            var value = Text(prose ? 12.5 : 15, prose ? 0.8 : 1, prose ? TextAlignment.Left : TextAlignment.Center);
            value.FontFamily = Mono;
            value.Text = section.Value;
            block.Children.Add(value);
        }

        if (section.Copyable)
        {
            var link = new Hyperlink(new Run("⧉ copy")) { TextDecorations = null, Focusable = false };
            link.SetResourceReference(TextElement.ForegroundProperty, "SystemAccentColorLight2Brush");
            link.Click += (_, _) => copy(section.Value);
            var line = Text(11, 0.7);
            line.Inlines.Add(link);
            block.Children.Add(line);
        }
        return block;
    }

    private static UIElement Bits(string value)
    {
        var bytes = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var grid = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
        foreach (var bits in bytes.Take(BytesShown))
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (var bit in bits)
            {
                var digit = Text(16, bit == '1' ? 1 : 0.28);
                digit.FontFamily = Mono;
                digit.FontWeight = bit == '1' ? FontWeights.Bold : FontWeights.Normal;
                digit.Width = 18;
                digit.Text = bit.ToString();
                row.Children.Add(digit);
            }
            grid.Children.Add(row);
        }
        if (bytes.Length > BytesShown)
        {
            var more = Text(12, 0.5);
            more.Text = $"… {bytes.Length - BytesShown} more bytes";
            grid.Children.Add(more);
        }
        return grid;
    }
}
