using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace GasStationSimulator;

public partial class AnalyticsLegendWindow : Window
{
    public ObservableCollection<AnalyticsLegendItem> SeriesLegendItems { get; } = new();

    public AnalyticsLegendWindow()
    {
        InitializeComponent();
        DataContext = this;
    }

    public void UpdateLegend(IEnumerable<AnalyticsLegendItem> items)
    {
        SeriesLegendItems.Clear();
        foreach (var item in items)
        {
            SeriesLegendItems.Add(new AnalyticsLegendItem
            {
                Label = item.Label,
                Color = item.Color
            });
        }

        if (!SeriesLegendItems.Any())
        {
            SeriesLegendItems.Add(new AnalyticsLegendItem
            {
                Label = "Нет данных по текущим фильтрам.",
                Color = System.Windows.Media.Brushes.Transparent
            });
        }
    }
}
