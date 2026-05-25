using Avalonia;
using Avalonia.Controls;

namespace Image2Client.App.Views;

public sealed class AspectRatioBox : Decorator
{
    public static readonly StyledProperty<double> AspectRatioProperty =
        AvaloniaProperty.Register<AspectRatioBox, double>(nameof(AspectRatio), 1.0);

    static AspectRatioBox()
    {
        AspectRatioProperty.Changed.AddClassHandler<AspectRatioBox>((box, _) => box.InvalidateMeasure());
    }

    public double AspectRatio
    {
        get => GetValue(AspectRatioProperty);
        set => SetValue(AspectRatioProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        Child?.Measure(GetChildSize(availableSize));
        return availableSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Child is null)
        {
            return finalSize;
        }

        var childSize = GetChildSize(finalSize);
        var x = Math.Max(0, (finalSize.Width - childSize.Width) / 2);
        var y = Math.Max(0, (finalSize.Height - childSize.Height) / 2);
        Child.Arrange(new Rect(new Point(x, y), childSize));
        return finalSize;
    }

    private Size GetChildSize(Size availableSize)
    {
        var ratio = AspectRatio <= 0 || double.IsNaN(AspectRatio) || double.IsInfinity(AspectRatio)
            ? 1.0
            : AspectRatio;

        var width = availableSize.Width;
        var height = width / ratio;
        if (height > availableSize.Height)
        {
            height = availableSize.Height;
            width = height * ratio;
        }

        if (double.IsInfinity(width) || double.IsNaN(width))
        {
            width = 520;
        }

        if (double.IsInfinity(height) || double.IsNaN(height))
        {
            height = 520 / ratio;
        }

        return new Size(Math.Max(1, width), Math.Max(1, height));
    }
}
