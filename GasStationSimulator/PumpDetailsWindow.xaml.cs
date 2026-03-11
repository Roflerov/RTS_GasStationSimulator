using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using GasStationSimulator.Models;
using LiveCharts;
using LiveCharts.Wpf;
using System.Windows.Media;
using System.Linq;
using System.Windows.Media.Animation;

namespace GasStationSimulator;

/// <summary>
/// Interaction logic for PumpDetailsWindow.xaml
/// </summary>
public partial class PumpDetailsWindow : Window
{
    private Pump pump;
    private Pistol pistol92, pistol95, pistolDT, pistol98;
    private List<double> fuelLevelHistory92 = new();
    private List<double> flowHistory92 = new();
    private List<double> pressureHistory92 = new();
    private List<double> temperatureHistory92 = new();
    private List<double> leakHistory92 = new();
    private List<double> voltageHistory92 = new();
    private List<double> fuelLevelHistory95 = new();
    private List<double> flowHistory95 = new();
    private List<double> pressureHistory95 = new();
    private List<double> temperatureHistory95 = new();
    private List<double> leakHistory95 = new();
    private List<double> voltageHistory95 = new();
    private List<double> fuelLevelHistoryDT = new();
    private List<double> flowHistoryDT = new();
    private List<double> pressureHistoryDT = new();
    private List<double> temperatureHistoryDT = new();
    private List<double> leakHistoryDT = new();
    private List<double> voltageHistoryDT = new();
    private List<double> fuelLevelHistory98 = new();
    private List<double> flowHistory98 = new();
    private List<double> pressureHistory98 = new();
    private List<double> temperatureHistory98 = new();
    private List<double> leakHistory98 = new();
    private List<double> voltageHistory98 = new();
    private int time = 0;
    private Random random = new Random();

    private SimulationManager simulationManager;

    public PumpDetailsWindow(Pump pump, SimulationManager simManager)
    {
        InitializeComponent();
        this.pump = pump;
        this.simulationManager = simManager;
        Title = $"Детали колонки {pump.Id}";
        pistol92 = pump.Pistols.First(p => p.FuelType == "АИ-92");
        pistol95 = pump.Pistols.First(p => p.FuelType == "АИ-95");
        pistolDT = pump.Pistols.First(p => p.FuelType == "ДТ");
        pistol98 = pump.Pistols.First(p => p.FuelType == "АИ-98");
        InitializeCharts();
        UpdateValues(0);
    }

    public void UpdateValues(int simulationTime)
    {
        UpdateValuesForPistol(pistol92, fuelLevelHistory92, flowHistory92, pressureHistory92, temperatureHistory92, leakHistory92, voltageHistory92, FuelLevelValue_92, FlowValue_92, PressureValue_92, TemperatureValue_92, LeakValue_92, VoltageStatus_92, simulationTime);
        UpdateValuesForPistol(pistol95, fuelLevelHistory95, flowHistory95, pressureHistory95, temperatureHistory95, leakHistory95, voltageHistory95, FuelLevelValue_95, FlowValue_95, PressureValue_95, TemperatureValue_95, LeakValue_95, VoltageStatus95, simulationTime);
        UpdateValuesForPistol(pistolDT, fuelLevelHistoryDT, flowHistoryDT, pressureHistoryDT, temperatureHistoryDT, leakHistoryDT, voltageHistoryDT, FuelLevelValue_DT, FlowValue_DT, PressureValue_DT, TemperatureValue_DT, LeakValue_DT, VoltageStatus_DT, simulationTime);
        UpdateValuesForPistol(pistol98, fuelLevelHistory98, flowHistory98, pressureHistory98, temperatureHistory98, leakHistory98, voltageHistory98, FuelLevelValue_98, FlowValue_98, PressureValue_98, TemperatureValue_98, LeakValue_98, VoltageStatus_98, simulationTime);

        time++;
    }

    private void UpdateValuesForPistol(Pistol pistol, List<double> fuelLevelHistory, List<double> flowHistory, List<double> pressureHistory, List<double> temperatureHistory, List<double> leakHistory, List<double> voltageHistory, System.Windows.Controls.TextBlock fuelLevelValue, System.Windows.Controls.TextBlock flowValue, System.Windows.Controls.TextBlock pressureValue, System.Windows.Controls.TextBlock temperatureValue, System.Windows.Controls.TextBlock leakValue, System.Windows.Controls.TextBlock statusText, int simulationTime)
    {
        var tank = simulationManager.FuelTanks.First(t => t.Type == pistol.FuelType);
        double level;
        if (pump.RepairStatus == "ElectricalFailure")
        {
            double timeSinceFailure = simulationTime - pump.FailureTime;
            level = Math.Max(0, tank.GetLevelPercentage() * Math.Exp(-timeSinceFailure / 10.0));
            level += (random.NextDouble() - 0.5) * 10;
            level = Math.Max(0, Math.Min(100, level));
        }
        else if (pump.RepairStatus == "PowerOff")
        {
            level = 0;
        }
        else
        {
            level = tank.GetLevelPercentage();
        }
        fuelLevelValue.Text = $"{level:F1}% / {level * 40:F0} л";

        double flow = pistol.FlowRate;
        if (pump.RepairStatus == "ElectricalFailure")
        {
            flow = 0 + (random.NextDouble() - 0.5) * 1.0;
            flow = Math.Max(0, flow);
        }
        else if (pump.RepairStatus == "PowerOff")
        {
            flow = 0;
        }
        else if (pump.RepairStatus == "Reset")
        {
            double progressFactor = (10 - pump.RepairProgress) / 10.0;
            flow = pistol.FlowRate * progressFactor;
        }
        flowValue.Text = $"{flow:F1} л/с";
        flowValue.Foreground = (pump.RepairStatus == "ElectricalFailure" || pump.RepairStatus == "PowerOff") ? Brushes.Red : Brushes.Black;

        double pressure = pistol.Sensors["Pressure"];
        if (pump.RepairStatus == "ElectricalFailure")
        {
            pressure = 0 + (random.NextDouble() - 0.5) * 0.5;
            pressure = Math.Max(0, pressure);
        }
        else if (pump.RepairStatus == "PowerOff")
        {
            pressure = 0;
        }
        else if (pump.RepairStatus == "Reset")
        {
            double progressFactor = (10 - pump.RepairProgress) / 10.0;
            pressure = pistol.Sensors["Pressure"] * progressFactor;
        }
        pressureValue.Text = $"{pressure:F1} бар";
        pressureValue.Foreground = (pump.RepairStatus == "ElectricalFailure" || pump.RepairStatus == "PowerOff") ? Brushes.Red : Brushes.Black;

        double temp = pistol.Sensors["Temperature"];
        if (pump.RepairStatus == "ElectricalFailure")
        {
            // Замерзает на последнем или медленно падает
            // Для простоты, медленно падает с шумом
            double timeSinceFailure = simulationTime - pump.FailureTime;
            temp = Math.Max(0, pistol.Sensors["Temperature"] - timeSinceFailure * 0.1); // медленно падает
            temp += (random.NextDouble() - 0.5) * 4; // шум ±2°C
            temp = Math.Max(0, temp);
        }
        else if (pump.RepairStatus == "PowerOff")
        {
            temp = 0;
        }
        else if (pump.RepairStatus == "Reset")
        {
            double progressFactor = (10 - pump.RepairProgress) / 10.0;
            temp = pistol.Sensors["Temperature"] * progressFactor;
        }
        temperatureValue.Text = $"{temp:F1} °C";
        temperatureValue.Foreground = (pump.RepairStatus == "ElectricalFailure" || pump.RepairStatus == "PowerOff") ? Brushes.Red : Brushes.Black;

        double leak = pistol.Sensors["Leak"];
        if (pump.RepairStatus == "ElectricalFailure")
        {
            // Низкие показания 0-10 ppm или нулевые, с редкими false positives
            leak = 0 + (random.NextDouble() - 0.5) * 10; // базово 0 ±5 ppm
            leak = Math.Max(0, leak);
            // Редкие скачки: с вероятностью 10% добавить ±10 ppm
            if (random.NextDouble() < 0.1)
            {
                leak += (random.NextDouble() - 0.5) * 20; // ±10 ppm
                leak = Math.Max(0, leak);
            }
        }
        else if (pump.RepairStatus == "PowerOff")
        {
            leak = 0;
        }
        else if (pump.RepairStatus == "Reset")
        {
            double progressFactor = (10 - pump.RepairProgress) / 10.0;
            leak = pistol.Sensors["Leak"] * progressFactor;
        }
        leakValue.Text = $"{leak:F0} ppm";
        leakValue.Foreground = (pump.RepairStatus == "ElectricalFailure" || pump.RepairStatus == "PowerOff") ? Brushes.Red : Brushes.Black;

        double voltage = pistol.Sensors["Voltage"];
        if (pump.RepairStatus == "ElectricalFailure")
        {
            double timeSinceFailure = simulationTime - pump.FailureTime;
            voltage = Math.Max(0, 220 - timeSinceFailure * 22); // Decay to 0V over ~10 seconds
            voltage += (random.NextDouble() - 0.5) * 10; // noise
            voltage = Math.Max(0, voltage);
        }
        else if (pump.RepairStatus == "PowerOff")
        {
            voltage = 0;
        }
        else if (pump.RepairStatus == "Reset")
        {
            double progressFactor = (10 - pump.RepairProgress) / 10.0;
            voltage = 220 * progressFactor;
        }
        voltageHistory.Add(voltage);
        if (voltageHistory.Count > 50) voltageHistory.RemoveAt(0);

        // Status text
        if (pump.RepairStatus == "ElectricalFailure")
        {
            statusText.Text = "0 В Авария";
            statusText.Foreground = Brushes.Red;
        }
        else if (pump.RepairStatus == "PowerOff")
        {
            statusText.Text = "0 В Нет питания";
            statusText.Foreground = Brushes.Red;
        }
        else if (pump.RepairStatus == "Reset")
        {
            statusText.Text = $"Сброс... {pump.RepairProgress} с";
            statusText.Foreground = Brushes.Orange;
        }
        else
        {
            statusText.Text = "220 В Норма";
            statusText.Foreground = Brushes.Green;
        }

        // No Signal overlays
        string suffix = pistol.FuelType switch
        {
            "АИ-92" => "92",
            "АИ-95" => "95",
            "ДТ" => "DT",
            "АИ-98" => "98",
            _ => "92"
        };
        var flowNoSignal = (TextBlock)FindName($"FlowNoSignal_{suffix}");
        var pressureNoSignal = (TextBlock)FindName($"PressureNoSignal_{suffix}");
        var leakNoSignal = (TextBlock)FindName($"LeakNoSignal_{suffix}");
        string voltageName = suffix switch
        {
            "95" => "VoltageNoSignal95",
            _ => $"VoltageNoSignal_{suffix}"
        };
        var voltageNoSignal = (TextBlock)FindName(voltageName);
        if (pump.RepairStatus == "PowerOff")
        {
            if (flowNoSignal != null) { flowNoSignal.Text = "нет питания"; flowNoSignal.Visibility = Visibility.Visible; }
            if (pressureNoSignal != null) { pressureNoSignal.Text = "нет питания"; pressureNoSignal.Visibility = Visibility.Visible; }
            if (leakNoSignal != null) { leakNoSignal.Text = "нет питания"; leakNoSignal.Visibility = Visibility.Visible; }
            if (voltageNoSignal != null) { voltageNoSignal.Text = "нет питания"; voltageNoSignal.Visibility = Visibility.Visible; }
        }
        else
        {
            if (flowNoSignal != null) flowNoSignal.Visibility = Visibility.Collapsed;
            if (pressureNoSignal != null) pressureNoSignal.Visibility = Visibility.Collapsed;
            if (leakNoSignal != null) leakNoSignal.Visibility = Visibility.Collapsed;
            if (voltageNoSignal != null) voltageNoSignal.Visibility = Visibility.Collapsed;
        }
    }

    private void InitializeCharts()
    {
        InitializeChartsForPistol(pistol92, FuelLevelChart_92, FlowChart_92, PressureChart_92, TemperatureChart_92, LeakChart_92, VoltageChart_92, fuelLevelHistory92, flowHistory92, pressureHistory92, temperatureHistory92, leakHistory92, voltageHistory92, FuelLevelBar_92, TemperatureBar_92, LeakIndicator_92, PressureNeedle_92);
        InitializeChartsForPistol(pistol95, FuelLevelChart_95, FlowChart_95, PressureChart_95, TemperatureChart_95, LeakChart_95, VoltageChart95, fuelLevelHistory95, flowHistory95, pressureHistory95, temperatureHistory95, leakHistory95, voltageHistory95, FuelLevelBar_95, TemperatureBar_95, LeakIndicator_95, PressureNeedle_95);
        InitializeChartsForPistol(pistolDT, FuelLevelChart_DT, FlowChart_DT, PressureChart_DT, TemperatureChart_DT, LeakChart_DT, VoltageChart_DT, fuelLevelHistoryDT, flowHistoryDT, pressureHistoryDT, temperatureHistoryDT, leakHistoryDT, voltageHistoryDT, FuelLevelBar_DT, TemperatureBar_DT, LeakIndicator_DT, PressureNeedle_DT);
        InitializeChartsForPistol(pistol98, FuelLevelChart_98, FlowChart_98, PressureChart_98, TemperatureChart_98, LeakChart_98, VoltageChart_98, fuelLevelHistory98, flowHistory98, pressureHistory98, temperatureHistory98, leakHistory98, voltageHistory98, FuelLevelBar_98, TemperatureBar_98, LeakIndicator_98, PressureNeedle_98);
    }

    private void InitializeChartsForPistol(Pistol pistol, CartesianChart fuelLevelChart, CartesianChart flowChart, CartesianChart pressureChart, CartesianChart temperatureChart, CartesianChart leakChart, CartesianChart voltageChart, List<double> fuelLevelHistory, List<double> flowHistory, List<double> pressureHistory, List<double> temperatureHistory, List<double> leakHistory, List<double> voltageHistory, System.Windows.Controls.ProgressBar fuelLevelBar, System.Windows.Controls.ProgressBar temperatureBar, System.Windows.Shapes.Ellipse leakIndicator, System.Windows.Shapes.Line pressureNeedle)
    {
        var tank = simulationManager.FuelTanks.First(t => t.Type == pistol.FuelType);

        // Fuel Level Chart
        fuelLevelChart.Series = new SeriesCollection
        {
            new LineSeries
            {
                Title = "Уровень (%)",
                Values = new ChartValues<double>(fuelLevelHistory)
            }
        };
        fuelLevelChart.AxisX.Add(new Axis { Title = "Время (с)", FontSize = 13 });
        fuelLevelChart.AxisY.Add(new Axis { Title = "литров", LabelFormatter = value => value.ToString("F1"), FontSize = 13 });

        // Flow Chart
        flowChart.Series = new SeriesCollection
        {
            new ColumnSeries
            {
                Title = "Расход (л/с)",
                Values = new ChartValues<double>(flowHistory)
            }
        };
        flowChart.AxisX.Add(new Axis { Title = "Время (с)", FontSize = 13 });
        flowChart.AxisY.Add(new Axis { Title = "л/с", LabelFormatter = value => value.ToString("F1"), FontSize = 13 });

        // Pressure Chart
        pressureChart.Series = new SeriesCollection
        {
            new LineSeries
            {
                Title = "Давление (бар)",
                Values = new ChartValues<double>(pressureHistory)
            },
            new LineSeries
            {
                Title = "Мин (2 бар)",
                Values = new ChartValues<double>(Enumerable.Repeat(2.0, 50)),
                Stroke = Brushes.Red,
                StrokeDashArray = new DoubleCollection { 5, 5 },
                Fill = Brushes.Transparent,
                PointGeometry = null // No points
            },
            new LineSeries
            {
                Title = "Макс (4 бар)",
                Values = new ChartValues<double>(Enumerable.Repeat(4.0, 50)),
                Stroke = Brushes.Red,
                StrokeDashArray = new DoubleCollection { 5, 5 },
                Fill = Brushes.Transparent,
                PointGeometry = null // No points
            }
        };
        pressureChart.AxisX.Add(new Axis { Title = "Время (с)", FontSize = 13 });
        pressureChart.AxisY.Add(new Axis { Title = "бар", FontSize = 13 });

        // Temperature Chart
        temperatureChart.Series = new SeriesCollection
        {
            new LineSeries
            {
                Title = "Температура (°C)",
                Values = new ChartValues<double>(temperatureHistory)
            }
        };
        temperatureChart.AxisX.Add(new Axis { Title = "Время (мин)", FontSize = 13 });
        temperatureChart.AxisY.Add(new Axis { Title = "°C", LabelFormatter = value => value.ToString("F1"), FontSize = 13 });

        // Leak Chart
        leakChart.Series = new SeriesCollection
        {
            new LineSeries
            {
                Title = "Концентрация (ppm)",
                Values = new ChartValues<double>(leakHistory)
            }
        };
        leakChart.AxisX.Add(new Axis { Title = "Время (с)", LabelFormatter = value => value.ToString("F1"), FontSize = 13 });
        leakChart.AxisY.Add(new Axis { Title = "ppm", LabelFormatter = value => value.ToString("F1"), FontSize = 13 });

        // Voltage Chart
        voltageChart.Series = new SeriesCollection
        {
            new LineSeries
            {
                Title = "Напряжение (В)",
                Values = new ChartValues<double>(voltageHistory),
                Stroke = Brushes.Green,
                StrokeThickness = 2,
                PointGeometry = null // No points for clean sine
            },
            new LineSeries
            {
                Title = "Норма (0 В)",
                Values = new ChartValues<double>(Enumerable.Repeat(0.0, 50)),
                Stroke = Brushes.Red,
                StrokeDashArray = new DoubleCollection { 5, 5 },
                Fill = Brushes.Transparent,
                PointGeometry = null
            }
        };
        voltageChart.AxisX.Add(new Axis { Title = "Время (с)", FontSize = 13, Separator = new LiveCharts.Wpf.Separator { Stroke = Brushes.LightGray, StrokeThickness = 0.5 } });
        voltageChart.AxisY.Add(new Axis { Title = "В", MinValue = -320, MaxValue = 320, FontSize = 13, Separator = new LiveCharts.Wpf.Separator { Stroke = Brushes.LightGray, StrokeThickness = 0.5 } });

        // Fix Y-axis title rotation: make it horizontal like X-axis titles
        foreach (var chart in new CartesianChart[] { fuelLevelChart, flowChart, pressureChart, temperatureChart, leakChart, voltageChart })
            FixYAxisTitleOrientation(chart);

        // Initial visuals
        fuelLevelBar.Value = tank.GetLevelPercentage();
        temperatureBar.Value = pistol.Sensors["Temperature"];
        leakIndicator.Fill = pistol.Sensors["Leak"] > 50 ? Brushes.Red : Brushes.Green;
        double angle = (pistol.Sensors["Pressure"] - 2) / 2 * 180 - 90;
        pressureNeedle.RenderTransform = new RotateTransform(angle, 50, 50);
    }

    public void UpdateData(int simulationTime)
    {
        Dispatcher.Invoke(() =>
        {
            UpdateValues(simulationTime);
            UpdateDataForPistol(pistol92, FuelLevelChart_92, FlowChart_92, PressureChart_92, TemperatureChart_92, LeakChart_92, VoltageChart_92, FuelLevelBar_92, TemperatureBar_92, LeakIndicator_92, PressureNeedle_92, FuelLevelNoSignal_92, TemperatureNoSignal_92, simulationTime);
            UpdateDataForPistol(pistol95, FuelLevelChart_95, FlowChart_95, PressureChart_95, TemperatureChart_95, LeakChart_95, VoltageChart95, FuelLevelBar_95, TemperatureBar_95, LeakIndicator_95, PressureNeedle_95, FuelLevelNoSignal_95, TemperatureNoSignal_95, simulationTime);
            UpdateDataForPistol(pistolDT, FuelLevelChart_DT, FlowChart_DT, PressureChart_DT, TemperatureChart_DT, LeakChart_DT, VoltageChart_DT, FuelLevelBar_DT, TemperatureBar_DT, LeakIndicator_DT, PressureNeedle_DT, FuelLevelNoSignal_DT, TemperatureNoSignal_DT, simulationTime);
            UpdateDataForPistol(pistol98, FuelLevelChart_98, FlowChart_98, PressureChart_98, TemperatureChart_98, LeakChart_98, VoltageChart_98, FuelLevelBar_98, TemperatureBar_98, LeakIndicator_98, PressureNeedle_98, FuelLevelNoSignal_98, TemperatureNoSignal_98, simulationTime);

            // Add pulsing animation to voltage charts if normal status
            var voltageCharts = new[] { VoltageChart_92, VoltageChart95, VoltageChart_DT, VoltageChart_98 };
            foreach (var chart in voltageCharts)
            {
                if (pump.RepairStatus == "")
                {
                    var animation = new DoubleAnimation(1.0, 0.9, TimeSpan.FromSeconds(0.5));
                    animation.AutoReverse = true;
                    animation.RepeatBehavior = RepeatBehavior.Forever;
                    chart.BeginAnimation(UIElement.OpacityProperty, animation);
                }
                else
                {
                    chart.BeginAnimation(UIElement.OpacityProperty, null);
                    chart.Opacity = 1.0;
                }
            }
        });
    }

    private void UpdateDataForPistol(Pistol pistol, CartesianChart fuelLevelChart, CartesianChart flowChart, CartesianChart pressureChart, CartesianChart temperatureChart, CartesianChart leakChart, CartesianChart voltageChart, System.Windows.Controls.ProgressBar fuelLevelBar, System.Windows.Controls.ProgressBar temperatureBar, System.Windows.Shapes.Ellipse leakIndicator, System.Windows.Shapes.Line pressureNeedle, System.Windows.Controls.TextBlock noSignalText, System.Windows.Controls.TextBlock temperatureNoSignalText, int simulationTime)
    {
        try
        {
            var tank = simulationManager.FuelTanks.First(t => t.Type == pistol.FuelType);
            double level = tank.GetLevelPercentage();
            if (pump.RepairStatus == "ElectricalFailure")
            {
                double timeSinceFailure = simulationTime - pump.FailureTime;
                level = Math.Max(0, tank.GetLevelPercentage() * Math.Exp(-timeSinceFailure / 10.0));
                level += (random.NextDouble() - 0.5) * 10;
                level = Math.Max(0, Math.Min(100, level));
            }
            else if (pump.RepairStatus == "PowerOff")
            {
                level = 0;
            }

            double pressure = pistol.Sensors["Pressure"];
            if (pump.RepairStatus == "ElectricalFailure")
            {
                pressure = 0 + (random.NextDouble() - 0.5) * 0.5;
                pressure = Math.Max(0, pressure);
            }
            else if (pump.RepairStatus == "PowerOff")
            {
                pressure = 0;
            }
            else if (pump.RepairStatus == "Reset")
            {
                double progressFactor = (10 - pump.RepairProgress) / 10.0;
                pressure = pistol.Sensors["Pressure"] * progressFactor;
            }

            double temp = pistol.Sensors["Temperature"];
            if (pump.RepairStatus == "ElectricalFailure")
            {
                double timeSinceFailure = simulationTime - pump.FailureTime;
                temp = Math.Max(0, pistol.Sensors["Temperature"] - timeSinceFailure * 0.1);
                temp += (random.NextDouble() - 0.5) * 4;
                temp = Math.Max(0, temp);
            }
            else if (pump.RepairStatus == "PowerOff")
            {
                temp = 0;
            }
            else if (pump.RepairStatus == "Reset")
            {
                double progressFactor = (10 - pump.RepairProgress) / 10.0;
                temp = pistol.Sensors["Temperature"] * progressFactor;
            }

            double leak = pistol.Sensors["Leak"];
            if (pump.RepairStatus == "ElectricalFailure")
            {
                leak = 0 + (random.NextDouble() - 0.5) * 10;
                leak = Math.Max(0, leak);
                if (random.NextDouble() < 0.1)
                {
                    leak += (random.NextDouble() - 0.5) * 20;
                    leak = Math.Max(0, leak);
                }
            }
            else if (pump.RepairStatus == "PowerOff")
            {
                leak = 0;
            }
            else if (pump.RepairStatus == "Reset")
            {
                double progressFactor = (10 - pump.RepairProgress) / 10.0;
                leak = pistol.Sensors["Leak"] * progressFactor;
            }
            
            // Update charts - ensure Series exists and has at least one element
            if (fuelLevelChart.Series != null && fuelLevelChart.Series.Count > 0)
            {
                var fuelSeries = fuelLevelChart.Series[0] as LineSeries;
                if (fuelSeries != null && fuelSeries.Values != null)
                {
                    fuelSeries.Values.Add(level);
                    if (fuelSeries.Values.Count > 50) fuelSeries.Values.RemoveAt(0);
                }
            }

            if (flowChart.Series != null && flowChart.Series.Count > 0)
            {
                var flowSeries = flowChart.Series[0] as ColumnSeries;
                if (flowSeries != null && flowSeries.Values != null)
                {
                    double flow = pistol.FlowRate;
                    if (pump.RepairStatus == "ElectricalFailure")
                    {
                        flow = 0 + (random.NextDouble() - 0.5) * 1.0;
                        flow = Math.Max(0, flow);
                        flowSeries.Fill = Brushes.Red;
                        // Stop any previous animation
                        flowChart.BeginAnimation(UIElement.OpacityProperty, null);
                        // Add blink animation
                        var storyboard = new Storyboard();
                        var animation = new DoubleAnimation { From = 1.0, To = 0.5, Duration = TimeSpan.FromSeconds(0.5), AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever };
                        Storyboard.SetTarget(animation, flowChart);
                        Storyboard.SetTargetProperty(animation, new PropertyPath("Opacity"));
                        storyboard.Children.Add(animation);
                        storyboard.Begin();
                    }
                    else if (pump.RepairStatus == "PowerOff")
                    {
                        flow = 0;
                        flowSeries.Fill = Brushes.Black;
                        flowChart.BeginAnimation(UIElement.OpacityProperty, null);
                        flowChart.Opacity = 1.0;
                    }
                    else
                    {
                        flowSeries.Fill = Brushes.Blue; // default
                        // Stop animation
                        flowChart.BeginAnimation(UIElement.OpacityProperty, null);
                        flowChart.Opacity = 1.0;
                    }
                    flowSeries.Values.Add(flow);
                    if (flowSeries.Values.Count > 50) flowSeries.Values.RemoveAt(0);
                }
            }

            if (pressureChart.Series != null && pressureChart.Series.Count > 0)
            {
                var pressureSeries = pressureChart.Series[0] as LineSeries;
                if (pressureSeries != null && pressureSeries.Values != null)
                {
                    if (pump.RepairStatus == "ElectricalFailure")
                    {
                        pressureSeries.Stroke = Brushes.Red;
                        // Stop any previous animation
                        pressureChart.BeginAnimation(UIElement.OpacityProperty, null);
                        // Add blink animation
                        var storyboard = new Storyboard();
                        var animation = new DoubleAnimation { From = 1.0, To = 0.5, Duration = TimeSpan.FromSeconds(0.5), AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever };
                        Storyboard.SetTarget(animation, pressureChart);
                        Storyboard.SetTargetProperty(animation, new PropertyPath("Opacity"));
                        storyboard.Children.Add(animation);
                        storyboard.Begin();
                    }
                    else if (pump.RepairStatus == "PowerOff")
                    {
                        pressureSeries.Stroke = Brushes.Black;
                        pressureChart.BeginAnimation(UIElement.OpacityProperty, null);
                        pressureChart.Opacity = 1.0;
                    }
                    else
                    {
                        pressureSeries.Stroke = Brushes.Black; // default
                        // Stop animation
                        pressureChart.BeginAnimation(UIElement.OpacityProperty, null);
                        pressureChart.Opacity = 1.0;
                    }
                    pressureSeries.Values.Add(pressure);
                    if (pressureSeries.Values.Count > 50) pressureSeries.Values.RemoveAt(0);
                }
            }

            if (temperatureChart.Series != null && temperatureChart.Series.Count > 0)
            {
                var tempSeries = temperatureChart.Series[0] as LineSeries;
                if (tempSeries != null && tempSeries.Values != null)
                {
                    if (pump.RepairStatus == "ElectricalFailure")
                    {
                        tempSeries.Stroke = Brushes.Red;
                        // Stop any previous animation
                        temperatureChart.BeginAnimation(UIElement.OpacityProperty, null);
                        // Add blink animation
                        var storyboard = new Storyboard();
                        var animation = new DoubleAnimation { From = 1.0, To = 0.5, Duration = TimeSpan.FromSeconds(0.5), AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever };
                        Storyboard.SetTarget(animation, temperatureChart);
                        Storyboard.SetTargetProperty(animation, new PropertyPath("Opacity"));
                        storyboard.Children.Add(animation);
                        storyboard.Begin();
                        temperatureNoSignalText.Text = "Нет сигнала";
                        temperatureNoSignalText.Visibility = Visibility.Visible;
                    }
                    else if (pump.RepairStatus == "PowerOff")
                    {
                        tempSeries.Stroke = Brushes.Black;
                        temperatureChart.BeginAnimation(UIElement.OpacityProperty, null);
                        temperatureChart.Opacity = 1.0;
                        temperatureNoSignalText.Text = "нет питания";
                        temperatureNoSignalText.Visibility = Visibility.Visible;
                    }
                    else
                    {
                        tempSeries.Stroke = Brushes.Black; // default
                        // Stop animation
                        temperatureChart.BeginAnimation(UIElement.OpacityProperty, null);
                        temperatureChart.Opacity = 1.0;
                        temperatureNoSignalText.Visibility = Visibility.Collapsed;
                    }
                    tempSeries.Values.Add(temp);
                    if (tempSeries.Values.Count > 50) tempSeries.Values.RemoveAt(0);
                }
            }

            if (leakChart.Series != null && leakChart.Series.Count > 0)
            {
                var leakSeries = leakChart.Series[0] as LineSeries;
                if (leakSeries != null && leakSeries.Values != null)
                {
                    if (pump.RepairStatus == "ElectricalFailure")
                    {
                        leakSeries.Stroke = Brushes.Red;
                        // Stop any previous animation
                        leakChart.BeginAnimation(UIElement.OpacityProperty, null);
                        // Add blink animation
                        var storyboard = new Storyboard();
                        var animation = new DoubleAnimation { From = 1.0, To = 0.5, Duration = TimeSpan.FromSeconds(0.5), AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever };
                        Storyboard.SetTarget(animation, leakChart);
                        Storyboard.SetTargetProperty(animation, new PropertyPath("Opacity"));
                        storyboard.Children.Add(animation);
                        storyboard.Begin();
                    }
                    else if (pump.RepairStatus == "PowerOff")
                    {
                        leakSeries.Stroke = Brushes.Black;
                        leakChart.BeginAnimation(UIElement.OpacityProperty, null);
                        leakChart.Opacity = 1.0;
                    }
                    else
                    {
                        leakSeries.Stroke = Brushes.Black; // default
                        // Stop animation
                        leakChart.BeginAnimation(UIElement.OpacityProperty, null);
                        leakChart.Opacity = 1.0;
                    }
                    leakSeries.Values.Add(leak);
                    if (leakSeries.Values.Count > 50) leakSeries.Values.RemoveAt(0);
                }
            }

            if (voltageChart.Series != null && voltageChart.Series.Count > 0)
            {
                var voltageSeries = voltageChart.Series[0] as LineSeries;
                if (voltageSeries != null && voltageSeries.Values != null)
                {
                    double voltage = pistol.Sensors["Voltage"];
                    if (pump.RepairStatus == "ElectricalFailure")
                    {
                        double timeSinceFailure = simulationTime - pump.FailureTime;
                        voltage = Math.Max(0, 220 - timeSinceFailure * 22); // Decay to 0V over ~10 seconds
                        voltage += (random.NextDouble() - 0.5) * 10; // noise
                        voltage = Math.Max(0, voltage);
                    }
                    else if (pump.RepairStatus == "PowerOff")
                    {
                        voltage = 0;
                    }
                    else if (pump.RepairStatus == "Reset")
                    {
                        double progressFactor = (10 - pump.RepairProgress) / 10.0;
                        voltage = 220 * progressFactor;
                    }
                    voltageSeries.Values.Add(voltage);
                    if (voltageSeries.Values.Count > 50) voltageSeries.Values.RemoveAt(0);
                    voltageSeries.Stroke = pump.RepairStatus == "ElectricalFailure" ? Brushes.Red : (pump.RepairStatus == "Reset" ? Brushes.Orange : Brushes.Green);
                }
            }

            // Update visuals
            fuelLevelBar.Value = level;
            fuelLevelBar.Foreground = (pump.RepairStatus == "ElectricalFailure" || pump.RepairStatus == "PowerOff") ? Brushes.Red : Brushes.Green;
            noSignalText.Text = pump.RepairStatus == "PowerOff" ? "нет питания" : "Нет сигнала";
            noSignalText.Visibility = (pump.RepairStatus == "ElectricalFailure" || pump.RepairStatus == "PowerOff") ? Visibility.Visible : Visibility.Collapsed;

            // Update temperature bar color and animation
            temperatureBar.Value = temp;
            if (pump.RepairStatus == "ElectricalFailure")
            {
                temperatureBar.Foreground = Brushes.Gray;
                // Stop animation
                temperatureBar.BeginStoryboard(null);
            }
            else
            {
                if (temp < 30)
                {
                    temperatureBar.Foreground = Brushes.Green;
                    StartGreenAnimation(temperatureBar);
                }
                else if (temp <= 40)
                {
                    temperatureBar.Foreground = Brushes.Yellow;
                    StartYellowAnimation(temperatureBar);
                }
                else
                {
                    temperatureBar.Foreground = Brushes.Red;
                    StartRedAnimation(temperatureBar);
                }
            }

            leakIndicator.Fill = pump.RepairStatus == "ElectricalFailure" ? Brushes.Gray : (leak > 50 ? Brushes.Red : Brushes.Green);

            // Set NoSignal texts for PowerOff
            if (pump.RepairStatus == "PowerOff")
            {
                string fuelTypeShort = pistol.FuelType.Replace("-", "");
                var flowNoSignal = this.FindName($"FlowNoSignal_{fuelTypeShort}") as TextBlock;
                if (flowNoSignal != null) { flowNoSignal.Text = "нет питания"; flowNoSignal.Visibility = Visibility.Visible; }
                var pressureNoSignal = this.FindName($"PressureNoSignal_{fuelTypeShort}") as TextBlock;
                if (pressureNoSignal != null) { pressureNoSignal.Text = "нет питания"; pressureNoSignal.Visibility = Visibility.Visible; }
                var leakNoSignal = this.FindName($"LeakNoSignal_{fuelTypeShort}") as TextBlock;
                if (leakNoSignal != null) { leakNoSignal.Text = "нет питания"; leakNoSignal.Visibility = Visibility.Visible; }
                var voltageNoSignal = this.FindName($"VoltageNoSignal_{fuelTypeShort}") as TextBlock;
                if (voltageNoSignal != null) { voltageNoSignal.Text = "нет питания"; voltageNoSignal.Visibility = Visibility.Visible; }
            }
            else
            {
                // Hide all NoSignal for other states, except already handled
                string fuelTypeShort = pistol.FuelType.Replace("-", "");
                var flowNoSignal = this.FindName($"FlowNoSignal_{fuelTypeShort}") as TextBlock;
                if (flowNoSignal != null) flowNoSignal.Visibility = Visibility.Collapsed;
                var pressureNoSignal = this.FindName($"PressureNoSignal_{fuelTypeShort}") as TextBlock;
                if (pressureNoSignal != null) pressureNoSignal.Visibility = Visibility.Collapsed;
                var leakNoSignal = this.FindName($"LeakNoSignal_{fuelTypeShort}") as TextBlock;
                if (leakNoSignal != null) leakNoSignal.Visibility = Visibility.Collapsed;
                var voltageNoSignal = this.FindName($"VoltageNoSignal_{fuelTypeShort}") as TextBlock;
                if (voltageNoSignal != null) voltageNoSignal.Visibility = Visibility.Collapsed;
            }

            // Update pressure needle
            double angle = (pressure - 2) / 2 * 180 - 90; // From -90 to 90 degrees
            pressureNeedle.RenderTransform = new RotateTransform(angle, 50, 50);
            pressureNeedle.Stroke = (pressure < 2 || pressure > 4) ? Brushes.Red : Brushes.Black;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error updating pistol {pistol.FuelType}: {ex.Message}");
        }
    }

    private static void FixYAxisTitleOrientation(CartesianChart chart)
    {
        chart.Loaded += (s, e) =>
            chart.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Render,
                new Action(() => FixRotatedTextBlocks(chart)));
    }

    private static void FixRotatedTextBlocks(DependencyObject element)
    {
        int count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(element);
        for (int i = 0; i < count; i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(element, i);
            if (child is System.Windows.Controls.TextBlock tb &&
                tb.LayoutTransform is System.Windows.Media.RotateTransform)
            {
                tb.LayoutTransform = System.Windows.Media.Transform.Identity;
                tb.Margin = new Thickness(0, 0, 4, 0);
            }
            FixRotatedTextBlocks(child);
        }
    }

    private void SimulatePumpFailure_92(object sender, RoutedEventArgs e)
    {
        simulationManager.SimulatePumpFailure(pump.Id, "АИ-92");
    }

    private void SimulatePumpFailure_95(object sender, RoutedEventArgs e)
    {
        simulationManager.SimulatePumpFailure(pump.Id, "АИ-95");
    }

    private void SimulatePumpFailure_DT(object sender, RoutedEventArgs e)
    {
        simulationManager.SimulatePumpFailure(pump.Id, "ДТ");
    }

    private void SimulatePumpFailure_98(object sender, RoutedEventArgs e)
    {
        simulationManager.SimulatePumpFailure(pump.Id, "АИ-98");
    }

    private void SimulateLowLevel_92(object sender, RoutedEventArgs e)
    {
        simulationManager.DrainToLowLevel("АИ-92");
    }

    private void SimulateLowLevel_95(object sender, RoutedEventArgs e)
    {
        simulationManager.DrainToLowLevel("АИ-95");
    }

    private void SimulateLowLevel_DT(object sender, RoutedEventArgs e)
    {
        simulationManager.DrainToLowLevel("ДТ");
    }

    private void SimulateLowLevel_98(object sender, RoutedEventArgs e)
    {
        simulationManager.DrainToLowLevel("АИ-98");
    }

    private void ResetController(object sender, RoutedEventArgs e)
    {
        simulationManager.ResetController(pump.Id);
    }

    private void RepairPistolFailure(object sender, RoutedEventArgs e)
    {
        // Repair all pistol failures on this pump
        foreach (var pistol in pump.Pistols)
        {
            simulationManager.RepairPistolFailure(pump.Id, pistol.FuelType);
        }
    }

    private void SimulateElectricalFailure(object sender, RoutedEventArgs e)
    {
        simulationManager.SimulateElectricalFailure(pump.Id);
    }

    private void StartGreenAnimation(System.Windows.Controls.ProgressBar bar)
    {
        var storyboard = new Storyboard();
        var animation = new DoubleAnimation
        {
            From = 1.0,
            To = 0.9,
            Duration = TimeSpan.FromSeconds(2),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        Storyboard.SetTarget(animation, bar);
        Storyboard.SetTargetProperty(animation, new PropertyPath("Opacity"));
        storyboard.Children.Add(animation);
        storyboard.Begin();
    }

    private void StartYellowAnimation(System.Windows.Controls.ProgressBar bar)
    {
        var storyboard = new Storyboard();
        var animation = new DoubleAnimation
        {
            From = 1.0,
            To = 0.8,
            Duration = TimeSpan.FromSeconds(1),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        Storyboard.SetTarget(animation, bar);
        Storyboard.SetTargetProperty(animation, new PropertyPath("Opacity"));
        storyboard.Children.Add(animation);
        storyboard.Begin();
    }

    private void StartRedAnimation(System.Windows.Controls.ProgressBar bar)
    {
        var opacityAnimation = new DoubleAnimation
        {
            From = 1.0,
            To = 0.5,
            Duration = TimeSpan.FromSeconds(0.5),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        var scaleAnimation = new DoubleAnimation
        {
            From = 1.0,
            To = 1.1,
            Duration = TimeSpan.FromSeconds(0.5),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        var transform = bar.RenderTransform as ScaleTransform ?? new ScaleTransform(1, 1);
        bar.RenderTransform = transform;
        bar.RenderTransformOrigin = new Point(0.5, 0.5);

        Storyboard.SetTarget(opacityAnimation, bar);
        Storyboard.SetTargetProperty(opacityAnimation, new PropertyPath("Opacity"));
        Storyboard.SetTarget(scaleAnimation, transform);
        Storyboard.SetTargetProperty(scaleAnimation, new PropertyPath("ScaleX"));
        var scaleYAnimation = new DoubleAnimation
        {
            From = 1.0,
            To = 1.1,
            Duration = TimeSpan.FromSeconds(0.5),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        Storyboard.SetTarget(scaleYAnimation, transform);
        Storyboard.SetTargetProperty(scaleYAnimation, new PropertyPath("ScaleY"));

        var redStoryboard = new Storyboard();
        redStoryboard.Children.Add(opacityAnimation);
        redStoryboard.Children.Add(scaleAnimation);
        redStoryboard.Children.Add(scaleYAnimation);
        redStoryboard.Begin();
    }

    private void ResetAllHistoriesToZero()
    {
        // Clear all histories and set to 0
        fuelLevelHistory92.Clear();
        flowHistory92.Clear();
        pressureHistory92.Clear();
        temperatureHistory92.Clear();
        leakHistory92.Clear();
        voltageHistory92.Clear();

        fuelLevelHistory95.Clear();
        flowHistory95.Clear();
        pressureHistory95.Clear();
        temperatureHistory95.Clear();
        leakHistory95.Clear();
        voltageHistory95.Clear();

        fuelLevelHistoryDT.Clear();
        flowHistoryDT.Clear();
        pressureHistoryDT.Clear();
        temperatureHistoryDT.Clear();
        leakHistoryDT.Clear();
        voltageHistoryDT.Clear();

        fuelLevelHistory98.Clear();
        flowHistory98.Clear();
        pressureHistory98.Clear();
        temperatureHistory98.Clear();
        leakHistory98.Clear();
        voltageHistory98.Clear();

        // Add initial 0 values to make charts show 0 immediately
        for (int i = 0; i < 50; i++)
        {
            fuelLevelHistory92.Add(0);
            flowHistory92.Add(0);
            pressureHistory92.Add(0);
            temperatureHistory92.Add(0);
            leakHistory92.Add(0);
            voltageHistory92.Add(0);

            fuelLevelHistory95.Add(0);
            flowHistory95.Add(0);
            pressureHistory95.Add(0);
            temperatureHistory95.Add(0);
            leakHistory95.Add(0);
            voltageHistory95.Add(0);

            fuelLevelHistoryDT.Add(0);
            flowHistoryDT.Add(0);
            pressureHistoryDT.Add(0);
            temperatureHistoryDT.Add(0);
            leakHistoryDT.Add(0);
            voltageHistoryDT.Add(0);

            fuelLevelHistory98.Add(0);
            flowHistory98.Add(0);
            pressureHistory98.Add(0);
            temperatureHistory98.Add(0);
            leakHistory98.Add(0);
            voltageHistory98.Add(0);
        }
    }
}