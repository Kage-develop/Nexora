using System.IO;
using System.Windows;
using System.Windows.Controls;
using ImageMagick;

namespace Nexora;

class SettingsPanel : Window
{
    public Options? Result { get; private set; }

    public SettingsPanel(List<string> files)
    {
        using var first = new MagickImage(files[0]);
        first.AutoOrient();
        double originalW = first.Width, originalH = first.Height;

        Title = "NEXORA - Custom settings";
        Width = 360;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var width = new TextBox { Text = $"{originalW}" };
        var height = new TextBox { Text = $"{originalH}" };
        var keep = new CheckBox { Content = "Keep aspect ratio", IsChecked = true, Margin = new(0, 8, 0, 0) };
        var format = new ComboBox { ItemsSource = new[] { "jpg", "png", "webp" }, SelectedIndex = 0 };
        var qualityLabel = new TextBlock { Text = "Quality: 80", Margin = new(0, 12, 0, 4) };
        var quality = new Slider { Minimum = 1, Maximum = 100, Value = 80, IsSnapToTickEnabled = true, TickFrequency = 1 };

        // Oran kilitliyken bir kutu değişince diğeri hesaplanır
        var updating = false;
        void Link(TextBox from, TextBox to, double ratio)
        {
            from.TextChanged += (_, _) =>
            {
                if (updating || keep.IsChecked != true || !uint.TryParse(from.Text, out var value)) return;
                updating = true;
                to.Text = $"{Math.Max(1, Math.Round(value * ratio))}";
                updating = false;
            };
        }
        Link(width, height, originalH / originalW);
        Link(height, width, originalW / originalH);

        quality.ValueChanged += (_, _) => qualityLabel.Text = $"Quality: {quality.Value:0}";
        format.SelectionChanged += (_, _) =>
        {
            var visibility = (string)format.SelectedItem == "png" ? Visibility.Collapsed : Visibility.Visible;
            qualityLabel.Visibility = quality.Visibility = visibility;
        };

        var save = new Button { Content = "Save", IsDefault = true, MinWidth = 90 };
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 90, Margin = new(8, 0, 0, 0) };
        save.Click += (_, _) =>
        {
            if (!uint.TryParse(width.Text, out var w) || !uint.TryParse(height.Text, out var h)
                || w is 0 or > 20000 || h is 0 or > 20000)
            {
                MessageBox.Show("Width and height must be between 1 and 20000.", "NEXORA");
                return;
            }
            var chosen = (string)format.SelectedItem;
            Result = new Options(chosen, w, h, keep.IsChecked == true,
                chosen == "png" ? 0 : (uint)quality.Value);
            Close();
        };

        var panel = new StackPanel { Margin = new(20) };
        void Add(UIElement element) => panel.Children.Add(element);
        void Label(string text) => Add(new TextBlock { Text = text, Margin = new(0, 12, 0, 4) });

        Add(new TextBlock { Text = files.Count == 1 ? Path.GetFileName(files[0]) : $"{files.Count} files selected" });
        Add(new TextBlock { Text = $"Current: {originalW} x {originalH}" });
        Label("Width (px)"); Add(width);
        Label("Height (px)"); Add(height);
        Add(keep);
        Label("Format"); Add(format);
        Add(qualityLabel); Add(quality);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new(0, 16, 0, 0) };
        buttons.Children.Add(save);
        buttons.Children.Add(cancel);
        Add(buttons);
        Content = panel;
    }
}
