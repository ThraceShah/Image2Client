using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Markup.Declarative;
using System.Linq.Expressions;
using System.Windows.Input;

namespace Image2Client.App.Views;

internal static class Ui
{
    public static readonly IBrush PageBackground = new SolidColorBrush(Color.FromRgb(246, 247, 249));
    public static readonly IBrush SidebarBackground = new SolidColorBrush(Color.FromRgb(250, 251, 252));
    public static readonly IBrush PanelBackground = new SolidColorBrush(Color.FromRgb(255, 255, 255));
    public static readonly IBrush SoftBackground = new SolidColorBrush(Color.FromRgb(252, 253, 254));
    public static readonly IBrush Accent = new SolidColorBrush(Color.FromRgb(20, 113, 235));
    public static readonly IBrush AccentStrong = new SolidColorBrush(Color.FromRgb(18, 86, 174));
    public static readonly IBrush AccentSoft = new SolidColorBrush(Color.FromRgb(241, 247, 255));
    public static readonly IBrush Warm = new SolidColorBrush(Color.FromRgb(235, 159, 85));
    public static readonly IBrush Border = new SolidColorBrush(Color.FromRgb(215, 222, 232));
    public static readonly IBrush Text = new SolidColorBrush(Color.FromRgb(28, 34, 43));
    public static readonly IBrush MutedText = new SolidColorBrush(Color.FromRgb(94, 105, 119));
    public static readonly IBrush InvertedText = Text;
    public static readonly IBrush InvertedMutedText = MutedText;

    public static TextBlock Label(string text) => new()
    {
        Text = text,
        FontWeight = FontWeight.SemiBold,
        Foreground = Text,
        FontSize = 12,
        Margin = new Thickness(0, 3, 0, 2)
    };

    public static TextBlock SidebarLabel(string text) => new()
    {
        Text = text,
        FontWeight = FontWeight.SemiBold,
        Foreground = InvertedText,
        FontSize = 12,
        Margin = new Thickness(0, 3, 0, 2)
    };

    public static TextBlock SectionTitle(string text) => new()
    {
        Text = text,
        FontSize = 15,
        FontWeight = FontWeight.SemiBold,
        Foreground = Text,
        Margin = new Thickness(0, 0, 0, 4)
    };

    public static TextBlock SidebarTitle(string text) => new()
    {
        Text = text,
        FontSize = 15,
        FontWeight = FontWeight.SemiBold,
        Foreground = InvertedText,
        Margin = new Thickness(0, 0, 0, 4)
    };

    public static TextBlock Hint(string text) => new()
    {
        Text = text,
        Foreground = MutedText,
        FontSize = 11,
        TextWrapping = TextWrapping.Wrap
    };

    public static TextBlock SidebarHint(string text) => new()
    {
        Text = text,
        Foreground = InvertedMutedText,
        FontSize = 11,
        TextWrapping = TextWrapping.Wrap
    };

    public static TextBox BoundTextBox<T>(
        Expression<Func<T, string>> property,
        string? watermark = null,
        char? passwordChar = null,
        bool sidebar = false) where T : class
    {
        var box = new TextBox
        {
            PlaceholderText = watermark,
            MinHeight = 30,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            VerticalContentAlignment = VerticalAlignment.Center,
            Padding = new Thickness(10, 2),
            Background = SoftBackground,
            Foreground = sidebar ? InvertedText : Text,
            BorderBrush = Border,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6)
        };
        if (passwordChar is not null)
        {
            box.PasswordChar = passwordChar.Value;
        }

        box._setCompiledBinding(TextBox.TextProperty, property, BindingMode.TwoWay);
        return box;
    }

    public static ComboBox BoundComboBox<T, TItems, TSelected>(
        Expression<Func<T, TItems>> itemsProperty,
        Expression<Func<T, TSelected>> selectedProperty,
        bool sidebar = false)
        where T : class
    {
        var box = new ComboBox();
        box.MinHeight = 30;
        box.Padding = new Thickness(10, 2);
        box.HorizontalContentAlignment = HorizontalAlignment.Center;
        box.VerticalContentAlignment = VerticalAlignment.Center;
        box.Background = SoftBackground;
        box.Foreground = sidebar ? InvertedText : Text;
        box.BorderBrush = Border;
        box.BorderThickness = new Thickness(1);
        box.CornerRadius = new CornerRadius(6);
        box._setCompiledBinding(ItemsControl.ItemsSourceProperty, itemsProperty);
        box._setCompiledBinding(SelectingItemsControl.SelectedItemProperty, selectedProperty, BindingMode.TwoWay);
        return box;
    }

    public static Button CommandButton<T>(
        string text,
        Expression<Func<T, ICommand>> commandProperty,
        object? parameter = null,
        bool primary = false,
        bool sidebar = false) where T : class
    {
        var button = new Button
        {
            Content = new TextBlock
            {
                Text = text,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            },
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            MinHeight = 30,
            Padding = new Thickness(12, 2),
            Background = primary ? Accent : PanelBackground,
            Foreground = primary ? Brushes.White : Text,
            BorderBrush = primary ? AccentStrong : Border,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            FontWeight = FontWeight.SemiBold
        };
        button._setCompiledBinding(Button.CommandProperty, commandProperty);
        if (parameter is not null)
        {
            button.CommandParameter = parameter;
        }

        return button;
    }

    public static Button SmallButton(string text)
    {
        return new Button
        {
            Content = new TextBlock
            {
                Text = text,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            },
            MinWidth = 26,
            MinHeight = 24,
            Padding = new Thickness(7, 1),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Foreground = Text,
            Background = new SolidColorBrush(Color.FromArgb(230, 255, 255, 255)),
            BorderBrush = Border,
            CornerRadius = new CornerRadius(12)
        };
    }

    public static CheckBox BoundCheckBox<T>(string text, Expression<Func<T, bool>> property, bool sidebar = false) where T : class
    {
        var box = new CheckBox
        {
            Content = text,
            Margin = new Thickness(0, 4, 0, 0),
            VerticalContentAlignment = VerticalAlignment.Center,
            Foreground = sidebar ? InvertedText : Text,
            MinHeight = 24
        };
        box._setCompiledBinding(ToggleButton.IsCheckedProperty, property, BindingMode.TwoWay);
        return box;
    }

    public static ToggleButton BoundCompactToggle<T>(
        string text,
        string tip,
        Expression<Func<T, bool>> property,
        bool sidebar = false) where T : class
    {
        var button = new ToggleButton
        {
            Content = new TextBlock
            {
                Text = text,
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                FontWeight = FontWeight.SemiBold
            },
            MinHeight = 30,
            MinWidth = 56,
            Padding = new Thickness(10, 2),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Background = SoftBackground,
            Foreground = sidebar ? InvertedText : Text,
            BorderBrush = Border,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6)
        };
        ToolTip.SetTip(button, tip);
        button._setCompiledBinding(ToggleButton.IsCheckedProperty, property, BindingMode.TwoWay);
        return button;
    }

    public static Border Panel(Control child, Thickness? padding = null) => new()
    {
        Child = child,
        Padding = padding ?? new Thickness(14),
        BorderBrush = Border,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(9),
        Background = PanelBackground
    };

    public static Border SidebarPanel(Control child, Thickness? padding = null) => new()
    {
        Child = child,
        Padding = padding ?? new Thickness(10),
        BorderBrush = Border,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8),
        Background = PanelBackground
    };

    public static Border Surface(Control child, Thickness? padding = null) => new()
    {
        Child = child,
        Padding = padding ?? new Thickness(16),
        Background = PanelBackground,
        BorderBrush = Border,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(10)
    };

    public static Grid FormRow(string label, Control input, double labelWidth = 66)
    {
        var row = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions($"{labelWidth},*"),
            ColumnSpacing = 8
        };
        row.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 12,
            FontWeight = FontWeight.SemiBold,
            Foreground = Text,
            VerticalAlignment = VerticalAlignment.Center
        }.Col(0));
        row.Children.Add(input.Col(1));
        return row;
    }
}
