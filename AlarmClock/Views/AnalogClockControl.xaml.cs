using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace AlarmClock.Views;

public partial class AnalogClockControl : UserControl
{
    public AnalogClockControl()
    {
        InitializeComponent();
        Loaded += (_, _) => DrawTicks();
    }

    private void DrawTicks()
    {
        if (TickCanvas is null) return;
        TickCanvas.Children.Clear();

        for (var i = 0; i < 12; i++)
        {
            var angle = i * 30.0 * Math.PI / 180.0;
            var outer = 46.0;
            var inner = i % 3 == 0 ? 38.0 : 41.0;
            var cx = 50.0;
            var cy = 50.0;
            var line = new Line
            {
                X1 = cx + Math.Sin(angle) * inner,
                Y1 = cy - Math.Cos(angle) * inner,
                X2 = cx + Math.Sin(angle) * outer,
                Y2 = cy - Math.Cos(angle) * outer,
                StrokeThickness = i % 3 == 0 ? 2.2 : 1.2,
                Stroke = TryFindResource("ClockHandBrush") as Brush
                         ?? TryFindResource("TextPrimaryBrush") as Brush
                         ?? Brushes.Black,
                SnapsToDevicePixels = true
            };
            TickCanvas.Children.Add(line);
        }
    }
}
