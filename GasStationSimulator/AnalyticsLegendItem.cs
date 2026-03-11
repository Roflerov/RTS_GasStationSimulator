using System.Windows.Media;

namespace GasStationSimulator;

public class AnalyticsLegendItem
{
    public Brush Color { get; set; } = Brushes.Transparent;
    public string Label { get; set; } = string.Empty;
}
