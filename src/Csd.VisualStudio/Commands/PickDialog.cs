using System.Windows;
using System.Windows.Controls;
using Microsoft.VisualStudio.PlatformUI;

namespace Csd.VisualStudio.Commands;

/// <summary>A small list to pick one or several items from (Visual Studio has no quick pick like VS Code's).</summary>
internal sealed class PickDialog : DialogWindow
{
    private readonly ListBox list = new() { MinHeight = 120, MaxHeight = 400, Margin = new Thickness(0, 0, 0, 8) };
    private readonly List<CheckBox> boxes = new();

    private PickDialog(string title, IReadOnlyList<PickItem> items, bool many)
    {
        Title = title;
        Width = 520;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        HasMinimizeButton = false;
        HasMaximizeButton = false;
        foreach (var item in items)
        {
            var text = new TextBlock { Text = item.Detail.Length > 0 ? $"{item.Label}   {item.Detail}" : item.Label, TextTrimming = TextTrimming.CharacterEllipsis };
            if (many)
            {
                var box = new CheckBox { Content = text, IsChecked = item.Picked };
                boxes.Add(box);
                list.Items.Add(box);
            }
            else
            {
                list.Items.Add(text);
            }
        }

        if (!many && list.Items.Count > 0)
        {
            list.SelectedIndex = 0;
            list.MouseDoubleClick += (_, _) => DialogResult = true;
        }

        var ok = new Button { Content = "OK", IsDefault = true, MinWidth = 75, Margin = new Thickness(0, 0, 8, 0) };
        ok.Click += (_, _) => DialogResult = true;
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 75 };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);
        var panel = new StackPanel { Margin = new Thickness(12) };
        panel.Children.Add(list);
        panel.Children.Add(buttons);
        Content = panel;
    }

    public static int? One(string title, IReadOnlyList<PickItem> items)
    {
        var dialog = new PickDialog(title, items, many: false);
        return dialog.ShowModal() == true && dialog.list.SelectedIndex >= 0 ? dialog.list.SelectedIndex : null;
    }

    public static IReadOnlyList<int>? Many(string title, IReadOnlyList<PickItem> items)
    {
        var dialog = new PickDialog(title, items, many: true);
        return dialog.ShowModal() == true ? dialog.boxes.Select((b, i) => (b, i)).Where(x => x.b.IsChecked == true).Select(x => x.i).ToList() : null;
    }
}
