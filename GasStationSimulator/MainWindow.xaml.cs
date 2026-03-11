using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using GasStationSimulator.Models;

namespace GasStationSimulator;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private SimulationManager simulationManager;
    private ObservableCollection<LogEntry> logEntries = new();
    private Dictionary<string, Rectangle> tankRects;
    private Dictionary<string, TextBlock> tankTexts;
    private Dictionary<string, Border> tankBorders;
    private Dictionary<string, Brush> normalTankBrushes;
    private List<Line> pipeLines = new();
    private bool tankerArriving = false;
    private Dictionary<Car, Rectangle> carRectangles = new(); // Для отслеживания прямоугольников машин
    private Dictionary<Car, TextBlock> carLabels = new(); // Для отслеживания текста машин
    private HashSet<Car> animatedCars = new(); // Для отслеживания машин, уже прошедших анимацию
    private Dictionary<(string fuelType, int pumpId), Polyline> fuelPipes = new(); // Трубы для анимации потока топлива
    private Dictionary<(string fuelType, int pumpId), Polyline> animatedFuelPipes = new(); // Анимированные копии труб
    private HashSet<(string fuelType, int pumpId)> activePipeAnimations = new(); // Активные анимации труб
    private List<PumpDetailsWindow> openPumpWindows = new();
    private Dictionary<int, Rectangle> pumpRects = new();
    private int blinkTime = 0;
    private ObservableCollection<FuelLevel> fuelLevels;
    private ObservableCollection<string> alerts;
    private readonly List<SensorSnapshot> sensorHistory = new();
    private readonly ObservableCollection<AnalyticsLegendItem> analyticsLegendItems = new();
    private readonly List<Brush> analyticsBrushes = new()
    {
        Brushes.DodgerBlue,
        Brushes.OrangeRed,
        Brushes.ForestGreen,
        Brushes.MediumVioletRed,
        Brushes.Goldenrod,
        Brushes.DarkSlateBlue,
        Brushes.Teal,
        Brushes.Brown
    };
    private DateTime simulationStartTime;
    private AnalyticsLegendWindow? analyticsLegendWindow;
    private const int MaxChartPointsPerSeries = 100;
    private int _analyticsRefreshCounter = 0;
    private const int AnalyticsRefreshInterval = 3; // обновлять аналитику раз в N секунд
    private Dictionary<string, DateTime> alertFirstSeenTime = new(); // Отслеживание времени первого появления каждой аварии
    private HashSet<string> previousAlerts = new(); // Предыдущие алерты для определения новых

    // KPI Dashboard fields
    private int _kpiRefreshCounter = 0;
    private const int KPIRefreshInterval = 5; // обновлять KPI раз в 5 секунд
    private DateTime? lastAccidentTime = null; // Время последней аварии
    private List<(DateTime BucketStart, double TotalFlow)> hourlyFlowData = new(); // Данные расхода по выбранному периоду
    private Dictionary<(int PumpId, string FuelType), double> pumpFuelFlow = new(); // Расход каждого типа топлива на каждой колонке
    private int accidentCount = 0; // Количество аварий для отслеживания

    private class SensorSnapshot
    {
        public DateTime Timestamp { get; set; }
        public int SimulationSecond { get; set; }
        public int PumpId { get; set; }
        public string FuelType { get; set; } = string.Empty;
        public string TankType { get; set; } = string.Empty;
        public double FuelLevel { get; set; }
        public double FlowRate { get; set; }
        public double Pressure { get; set; }
        public double Temperature { get; set; }
        public double Leak { get; set; }
        public double Voltage { get; set; }
        public bool IsAccident { get; set; }
    }

    public class FuelLevel
    {
        public string FuelType { get; set; } = string.Empty;
        public double CurrentLevel { get; set; }
        public double MaxCapacity { get; set; }
        public double Percentage { get; set; }
    }

    public MainWindow()
    {
        try
        {
            InitializeComponent();
            simulationManager = new SimulationManager();
            simulationManager.OnUpdate += UpdateUI;
            fuelLevels = new ObservableCollection<FuelLevel>();
            LevelsDataGrid.ItemsSource = fuelLevels;
            alerts = new ObservableCollection<string>();
            AlertsListBox.ItemsSource = alerts;
            simulationStartTime = DateTime.Now;

            // Initialize schema elements
            tankRects = new Dictionary<string, Rectangle>
            {
                { "АИ-92", TankAI92Level },
                { "АИ-95", TankAI95Level },
                { "АИ-98", TankAI98Level },
                { "ДТ", TankDTLevel }
            };
            tankTexts = new Dictionary<string, TextBlock>
            {
                { "АИ-92", TankAI92Text },
                { "АИ-95", TankAI95Text },
                { "АИ-98", TankAI98Text },
                { "ДТ", TankDTText }
            };
            tankBorders = new Dictionary<string, Border>
            {
                { "АИ-92", TankAI92Border },
                { "АИ-95", TankAI95Border },
                { "ДТ", TankDTBorder },
                { "АИ-98", TankAI98Border }
            };
            normalTankBrushes = new Dictionary<string, Brush>
            {
                { "АИ-92", new LinearGradientBrush(Colors.LightBlue, Colors.Blue, new Point(0, 0), new Point(0, 1)) },
                { "АИ-95", new LinearGradientBrush(Colors.LightGreen, Colors.Green, new Point(0, 0), new Point(0, 1)) },
                { "ДТ", new LinearGradientBrush(Colors.LightYellow, Colors.Yellow, new Point(0, 0), new Point(0, 1)) },
                { "АИ-98", new LinearGradientBrush(Colors.LightCyan, Colors.Cyan, new Point(0, 0), new Point(0, 1)) }
            };
            // pumpPaths, pumpLights, pumpTexts, pipes больше не используются в новой 2D схеме

            DrawPipes();
            InitializeFuelPipes();

            // Initialize pump rectangles for blinking
            pumpRects.Add(1, PumpExtra1);
            pumpRects.Add(2, PumpExtra2);
            pumpRects.Add(3, PumpExtra3);
            pumpRects.Add(4, PumpExtra4);
            pumpRects.Add(5, PumpExtra5);
            pumpRects.Add(6, PumpExtra6);

            InitializeAnalyticsUi();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error in constructor: {ex.Message}");
            throw;
        }
    }

    private void InitializeFuelPipes()
    {
        // Инициализация словаря труб для анимации потока топлива
        fuelPipes.Add(("АИ-92", 1), PipeAI92ToPump1);
        fuelPipes.Add(("АИ-92", 2), PipeAI92ToPump2);
        fuelPipes.Add(("АИ-92", 3), PipeAI92ToPump3);
        fuelPipes.Add(("АИ-92", 4), PipeAI92ToPump4);
        fuelPipes.Add(("АИ-92", 5), PipeAI92ToPump5);
        fuelPipes.Add(("АИ-92", 6), PipeAI92ToPump6);

        fuelPipes.Add(("АИ-95", 1), PipeAI95ToPump1);
        fuelPipes.Add(("АИ-95", 2), PipeAI95ToPump2);
        fuelPipes.Add(("АИ-95", 3), PipeAI95ToPump3);
        fuelPipes.Add(("АИ-95", 4), PipeAI95ToPump4);
        fuelPipes.Add(("АИ-95", 5), PipeAI95ToPump5);
        fuelPipes.Add(("АИ-95", 6), PipeAI95ToPump6);

        fuelPipes.Add(("ДТ", 1), PipeDTToPump1);
        fuelPipes.Add(("ДТ", 2), PipeDTToPump2);
        fuelPipes.Add(("ДТ", 3), PipeDTToPump3);
        fuelPipes.Add(("ДТ", 4), PipeDTToPump4);
        fuelPipes.Add(("ДТ", 5), PipeDTToPump5);
        fuelPipes.Add(("ДТ", 6), PipeDTToPump6);

        fuelPipes.Add(("АИ-98", 1), PipeAI98ToPump1);
        fuelPipes.Add(("АИ-98", 2), PipeAI98ToPump2);
        fuelPipes.Add(("АИ-98", 3), PipeAI98ToPump3);
        fuelPipes.Add(("АИ-98", 4), PipeAI98ToPump4);
        fuelPipes.Add(("АИ-98", 5), PipeAI98ToPump5);
        fuelPipes.Add(("АИ-98", 6), PipeAI98ToPump6);

        // Инициализация анимированных копий труб
        animatedFuelPipes.Add(("АИ-92", 1), PipeAI92ToPump1_Animated);
        animatedFuelPipes.Add(("АИ-92", 2), PipeAI92ToPump2_Animated);
        animatedFuelPipes.Add(("АИ-92", 3), PipeAI92ToPump3_Animated);
        animatedFuelPipes.Add(("АИ-92", 4), PipeAI92ToPump4_Animated);
        animatedFuelPipes.Add(("АИ-92", 5), PipeAI92ToPump5_Animated);
        animatedFuelPipes.Add(("АИ-92", 6), PipeAI92ToPump6_Animated);
        animatedFuelPipes.Add(("АИ-95", 1), PipeAI95ToPump1_Animated);
        animatedFuelPipes.Add(("АИ-95", 2), PipeAI95ToPump2_Animated);
        animatedFuelPipes.Add(("АИ-95", 3), PipeAI95ToPump3_Animated);
        animatedFuelPipes.Add(("АИ-95", 4), PipeAI95ToPump4_Animated);
        animatedFuelPipes.Add(("АИ-95", 5), PipeAI95ToPump5_Animated);
        animatedFuelPipes.Add(("АИ-95", 6), PipeAI95ToPump6_Animated);
        animatedFuelPipes.Add(("ДТ", 1), PipeDTToPump1_Animated);
        animatedFuelPipes.Add(("ДТ", 2), PipeDTToPump2_Animated);
        animatedFuelPipes.Add(("ДТ", 3), PipeDTToPump3_Animated);
        animatedFuelPipes.Add(("ДТ", 4), PipeDTToPump4_Animated);
        animatedFuelPipes.Add(("ДТ", 5), PipeDTToPump5_Animated);
        animatedFuelPipes.Add(("ДТ", 6), PipeDTToPump6_Animated);
        animatedFuelPipes.Add(("АИ-98", 1), PipeAI98ToPump1_Animated);
        animatedFuelPipes.Add(("АИ-98", 2), PipeAI98ToPump2_Animated);
        animatedFuelPipes.Add(("АИ-98", 3), PipeAI98ToPump3_Animated);
        animatedFuelPipes.Add(("АИ-98", 4), PipeAI98ToPump4_Animated);
        animatedFuelPipes.Add(("АИ-98", 5), PipeAI98ToPump5_Animated);
        animatedFuelPipes.Add(("АИ-98", 6), PipeAI98ToPump6_Animated);
    }

    private void DrawPipes()
    {
        // Закомментирован код, связанный с PipesLayer
        // if (PipesLayer == null)
        // {
        //     MessageBox.Show("Ошибка: PipesLayer не инициализирован.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        //     return;
        // }

        // PipesLayer.Children.Clear();
        // pipeLines.Clear();

        // Координаты центров цистерн
        var tanks = new[] {
            new { Name = "АИ-92", X = 40 + 80, Y = 500 + 20 },
            new { Name = "АИ-95", X = 40 + 80, Y = 440 + 20 },
            new { Name = "ДТ",   X = 40 + 80, Y = 380 + 20 },
            new { Name = "АИ-98",X = 40 + 80, Y = 320 + 20 }
        };
        // Координаты входа в колонку (Pump1, Pump2)
        // Увеличение размеров колонок в два раза
        var pumps = new[] {
            new { Name = "Pump1", X = 650, Y = 350 + 40, Width = 1000, Height = 200 },
            new { Name = "Pump2", X = 900 + 30, Y = 350 + 40, Width = 100, Height = 200 }
        };

        // Для минимизации наложения: трубы идут горизонтально вправо, потом вертикально к колонке
        int tankIdx = 0;
        foreach (var tank in tanks)
        {
            int pumpIdx = 0;
            foreach (var pump in pumps)
            {
                // Смещение по вертикали для каждой трубы
                double yOffset = (tankIdx - 1.5) * 12 + (pumpIdx - 0.5) * 6;
                var line = new Line
                {
                    X1 = tank.X,
                    Y1 = tank.Y + yOffset,
                    X2 = pump.X,
                    Y2 = pump.Y + yOffset,
                    Stroke = Brushes.Gray,
                    StrokeThickness = 4,
                    StrokeDashArray = new DoubleCollection { 8, 8 },
                    Opacity = 0.7
                };
                // PipesLayer.Children.Add(line);
                // pipeLines.Add(line);
                pumpIdx++;
            }
            tankIdx++;
        }
    }

    private void UpdateUI()
    {
        Dispatcher.Invoke(() =>
        {
            try
            {
            // Update timer
            TimeSpan time = TimeSpan.FromSeconds(simulationManager.SimulationTime);
            TimerTextBlock.Text = $"Таймер: {time.Hours:D2}:{time.Minutes:D2}:{time.Seconds:D2}";

            CaptureSensorSnapshots();

            // Update tanks
            foreach (var tank in simulationManager.FuelTanks)
            {
                var rect = tankRects[tank.Type];
                double maxHeight = 40;
                double height = maxHeight * (tank.CurrentLevel / tank.Capacity);
                rect.Clip = new RectangleGeometry(new Rect(0, maxHeight - height, rect.Width, height));
                tankTexts[tank.Type].Text = $"{tank.Type}: {tank.GetLevelPercentage():F1}%";

                // Color based on status
                if (tank.Status == "Low") rect.Fill = Brushes.Red;
                else if (tank.GetLevelPercentage() < 50) rect.Fill = Brushes.Yellow;
                else rect.Fill = normalTankBrushes[tank.Type];
            }

            // Update fuel levels display
            fuelLevels.Clear();
            foreach (var tank in simulationManager.FuelTanks)
            {
                fuelLevels.Add(new FuelLevel { FuelType = tank.Type, CurrentLevel = tank.CurrentLevel, MaxCapacity = tank.Capacity, Percentage = tank.GetLevelPercentage() });
            }

            // Update alerts
            // Собрать текущие алерты с местами их первого появления
            HashSet<string> currentAlerts = new();
            Dictionary<string, DateTime> newAlerts = new();
            
            foreach (var tank in simulationManager.FuelTanks.Where(t => t.Status != "Normal"))
            {
                string alertKey = $"tank_{tank.Type}";
                currentAlerts.Add(alertKey);
                
                if (!alertFirstSeenTime.ContainsKey(alertKey))
                {
                    alertFirstSeenTime[alertKey] = DateTime.Now;
                    newAlerts[alertKey] = DateTime.Now;
                }
            }
            
            foreach (var pump in simulationManager.Pumps.Where(p => p.Status == "Авария"))
            {
                var hasElectricalFailure = pump.Pistols.Any(p => p.FaultType == "ElectricalFailure" && p.Status == "Авария");
                if (hasElectricalFailure)
                {
                    string alertKey = $"pump_{pump.Id}_electrical";
                    currentAlerts.Add(alertKey);
                    if (!alertFirstSeenTime.ContainsKey(alertKey))
                    {
                        alertFirstSeenTime[alertKey] = DateTime.Now;
                        newAlerts[alertKey] = DateTime.Now;
                    }

                    continue;
                }

                var faultyPistols = pump.Pistols
                    .Where(p => p.Status == "Авария" || !string.IsNullOrEmpty(p.FaultType))
                    .ToList();

                if (faultyPistols.Count > 0)
                {
                    // Для сбоев пистолетов учитываем каждый неисправный пистолет отдельно
                    foreach (var faultyPistol in faultyPistols)
                    {
                        string alertKey = $"pump_{pump.Id}_pistol_{faultyPistol.FuelType}";
                        currentAlerts.Add(alertKey);
                        if (!alertFirstSeenTime.ContainsKey(alertKey))
                        {
                            alertFirstSeenTime[alertKey] = DateTime.Now;
                            newAlerts[alertKey] = DateTime.Now;
                        }
                    }
                }
                else
                {
                    string alertKey = $"pump_{pump.Id}_unknown";
                    currentAlerts.Add(alertKey);
                    if (!alertFirstSeenTime.ContainsKey(alertKey))
                    {
                        alertFirstSeenTime[alertKey] = DateTime.Now;
                        newAlerts[alertKey] = DateTime.Now;
                    }
                }
            }
            
            // Очистить старые алерты, которых больше нет
            var removedAlerts = previousAlerts.Except(currentAlerts).ToList();
            foreach (var removed in removedAlerts)
            {
                alertFirstSeenTime.Remove(removed);
            }
            previousAlerts = currentAlerts;
            
            // Построить список сообщений об алертах, используя сохраненное время появления
            alerts.Clear();
            foreach (var tank in simulationManager.FuelTanks.Where(t => t.Status != "Normal"))
            {
                string alertKey = $"tank_{tank.Type}";
                var alertTime = alertFirstSeenTime[alertKey].ToString("HH:mm:ss");
                alerts.Add($"[{alertTime}] Резервуар {tank.Type}: {tank.Status}");
            }
            
            foreach (var pump in simulationManager.Pumps.Where(p => p.Status == "Авария"))
            {
                var hasElectricalFailure = pump.Pistols.Any(p => p.FaultType == "ElectricalFailure" && p.Status == "Авария");
                if (hasElectricalFailure)
                {
                    string alertKey = $"pump_{pump.Id}_electrical";
                    var alertTime = alertFirstSeenTime[alertKey].ToString("HH:mm:ss");
                    alerts.Add($"[{alertTime}] Колонка {pump.Id} - электросбой");
                    continue;
                }

                var faultyPistols = pump.Pistols
                    .Where(p => p.Status == "Авария" || !string.IsNullOrEmpty(p.FaultType))
                    .ToList();

                if (faultyPistols.Count > 0)
                {
                    foreach (var faultyPistol in faultyPistols)
                    {
                        string alertKey = $"pump_{pump.Id}_pistol_{faultyPistol.FuelType}";
                        var alertTime = alertFirstSeenTime[alertKey].ToString("HH:mm:ss");
                        string reasonText = GetPumpFaultReasonDetailed(faultyPistol);
                        alerts.Add($"[{alertTime}] Колонка - {pump.Id}, Пистолет - {faultyPistol.FuelType}, {reasonText}");
                    }
                }
                else
                {
                    string alertKey = $"pump_{pump.Id}_unknown";
                    var alertTime = alertFirstSeenTime[alertKey].ToString("HH:mm:ss");
                    string reason = GetPumpFaultReason(pump);
                    alerts.Add($"[{alertTime}] Колонка - {pump.Id}: {reason}");
                }
            }

            // Animate low level tanks
            foreach (var tank in simulationManager.FuelTanks)
            {
                var border = tankBorders[tank.Type];
                if (tank.IsLowLevel())
                {
                    border.Visibility = Visibility.Visible;
                    // Start animation if not already running
                    if (!border.Resources.Contains("LowLevelAnimation"))
                    {
                        var storyboard = new Storyboard();
                        var animation = new DoubleAnimation
                        {
                            From = 0.7,
                            To = 0.3,
                            Duration = TimeSpan.FromSeconds(0.5),
                            AutoReverse = true,
                            RepeatBehavior = RepeatBehavior.Forever
                        };
                        Storyboard.SetTarget(animation, border);
                        Storyboard.SetTargetProperty(animation, new PropertyPath(Border.OpacityProperty));
                        storyboard.Children.Add(animation);
                        border.Resources.Add("LowLevelAnimation", storyboard);
                        storyboard.Begin();
                    }
                }
                else
                {
                    border.Visibility = Visibility.Collapsed;
                    if (border.Resources.Contains("LowLevelAnimation"))
                    {
                        var storyboard = (Storyboard)border.Resources["LowLevelAnimation"];
                        storyboard.Stop();
                        border.Resources.Remove("LowLevelAnimation");
                    }
                }
            }

            // Update pumps
            // В новой 2D схеме обновление состояния колонок реализуется иначе
            for (int i = 0; i < simulationManager.Pumps.Count; i++)
            {
                var pump = simulationManager.Pumps[i];
                var pumpRect = (Rectangle)this.FindName($"PumpExtra{pump.Id}");
                if (pump.RepairStatus == "PowerOff")
                {
                    pumpRect.Fill = Brushes.Gray;
                }
                else if (pump.RepairStatus == "ElectricalFailure")
                {
                    pumpRect.Fill = Brushes.Red;
                }
                else
                {
                    pumpRect.Fill = Brushes.Green; // Normal
                }
            }

            // Draw cars
            DrawCars();

            // Update pipe flow animations
            UpdatePipeAnimations();

            blinkTime++;

            // Animate tanker if connected
            if (simulationManager.Tanker.IsConnected && !tankerArriving)
            {
                AnimateTankerArrival();
                tankerArriving = true;
            }

            // Auto refuel if enabled
            if (AutoRefuelCheckBox.IsChecked == true)
            {
                foreach (var tank in simulationManager.FuelTanks.Where(t => t.Status == "Low"))
                {
                    simulationManager.RefuelTank(tank.Type);
                }
            }

            // Update open pump windows
            foreach (var window in openPumpWindows)
            {
                window.UpdateData(simulationManager.SimulationTime);
            }

            // Update pump blinking
            foreach (var pump in simulationManager.Pumps)
            {
                if (pump.Status == "Авария")
                {
                    pumpRects[pump.Id].Fill = (blinkTime % 2 == 0) ? Brushes.Red : Brushes.White;
                }
                else if (pump.RepairStatus == "PowerOff")
                {
                    pumpRects[pump.Id].Fill = Brushes.Gray;
                }
                else if (pump.RepairStatus == "Reset")
                {
                    pumpRects[pump.Id].Fill = Brushes.Orange;
                }
                else
                {
                    pumpRects[pump.Id].Fill = Brushes.White;
                }
            }

            _analyticsRefreshCounter++;
            if (_analyticsRefreshCounter >= AnalyticsRefreshInterval)
            {
                _analyticsRefreshCounter = 0;
                RefreshAnalytics();
            }

            _kpiRefreshCounter++;
            if (_kpiRefreshCounter >= KPIRefreshInterval)
            {
                _kpiRefreshCounter = 0;
                UpdateKPIDashboard();
            }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in UpdateUI: {ex.Message}");
            }
        });
    }

    private void DrawCars()
    {
        var allCars = simulationManager.PumpingCars.ToList();

        // Удалить машины, которые больше не существуют
        var carsToRemove = carRectangles.Keys.Where(c => !allCars.Contains(c)).ToList();
        foreach (var car in carsToRemove)
        {
            if (carRectangles.TryGetValue(car, out var rect))
            {
                SimulationCanvas.Children.Remove(rect);
                carRectangles.Remove(car);
            }
            if (carLabels.TryGetValue(car, out var label))
            {
                SimulationCanvas.Children.Remove(label);
                carLabels.Remove(car);
            }
            animatedCars.Remove(car);
        }

        // Добавить или обновить машины
        foreach (var car in allCars)
        {
            if (!carRectangles.ContainsKey(car))
            {
                // Создать новый прямоугольник для машины
                var carRect = new Rectangle
                {
                    Width = 60,
                    Height = 40,
                    Fill = GetCarColor(car.FuelType),
                    Stroke = Brushes.Black,
                    StrokeThickness = 2
                };

                var carLabel = new TextBlock
                {
                    Text = car.FuelType,
                    Foreground = Brushes.White,
                    FontSize = 10,
                    FontWeight = System.Windows.FontWeights.Bold,
                    TextAlignment = System.Windows.TextAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };

                SimulationCanvas.Children.Add(carRect);
                SimulationCanvas.Children.Add(carLabel);
                Canvas.SetZIndex(carRect, 10);
                Canvas.SetZIndex(carLabel, 11);

                // Установить начальную позицию (важно для правильной анимации)
                Canvas.SetLeft(carRect, car.X - 30);
                Canvas.SetTop(carRect, car.Y - 20);
                Canvas.SetLeft(carLabel, car.X - 30);
                Canvas.SetTop(carLabel, car.Y - 20);

                carRectangles[car] = carRect;
                carLabels[car] = carLabel;
            }

            // Если машина должна анимироваться, запустить анимацию подъезда
            if (car.IsAnimating && !animatedCars.Contains(car))
            {
                AnimateCarArrival(car);
                animatedCars.Add(car);
            }

            // Обновить позицию только если машина не анимируется (чтобы не конфликтовать с Storyboard)
            if (!car.IsAnimating)
            {
                var rect = carRectangles[car];
                var label = carLabels[car];
                Canvas.SetLeft(rect, car.X - 30);
                Canvas.SetTop(rect, car.Y - 20);
                Canvas.SetLeft(label, car.X - 30);
                Canvas.SetTop(label, car.Y - 20);

                // Обновить цвет в зависимости от статуса
                if (car.IsFilled())
                {
                    rect.Fill = Brushes.Gray; // Заправлена
                }
            }
        }
    }

    private void AnimateCarArrival(Car car)
    {
        var rect = carRectangles[car];
        const double animationDuration = 3000; // 3 секунды для подъезда

        // Вычисляем начальное и конечное значение Canvas.Left с учетом смещения
        double fromLeft = car.X - 30;    // Текущее значение (слева/справа за экраном)
        double toLeft = car.TargetX - 30; // Целевое значение (у колонки)

        // Анимация по X с правильными смещениями
        var animationX = new DoubleAnimation
        {
            From = fromLeft,
            To = toLeft,
            Duration = TimeSpan.FromMilliseconds(animationDuration),
            EasingFunction = new System.Windows.Media.Animation.QuadraticEase { EasingMode = EasingMode.EaseOut }
        };

        animationX.Completed += (s, e) =>
        {
            car.IsAnimating = false;
            car.IsArrived = true; // Машина прибыла к колонке
            car.X = car.TargetX; // Обновляем car.X для правильного позиционирования после анимации
        };

        // Используем Storyboard для анимирования Canvas.Left напрямую
        var storyboard = new Storyboard();
        storyboard.Children.Add(animationX);
        Storyboard.SetTarget(animationX, rect);
        Storyboard.SetTargetProperty(animationX, new PropertyPath(Canvas.LeftProperty));

        storyboard.Begin();
    }

    private Brush GetCarColor(string fuelType)
    {
        return fuelType switch
        {
            "АИ-92" => Brushes.DodgerBlue,
            "АИ-95" => Brushes.LimeGreen,
            "АИ-98" => Brushes.Turquoise,
            "ДТ" => Brushes.Gold,
            _ => Brushes.Gray
        };
    }

    private void InitializeAnalyticsUi()
    {
        StartDatePicker.SelectedDate = DateTime.Today;
        EndDatePicker.SelectedDate = DateTime.Today;
        StartTimeTextBox.Text = "00:00:00";
        EndTimeTextBox.Text = "23:59:59";

        FilterFuelComboBox.ItemsSource = new[] { "Все", "АИ-92", "АИ-95", "АИ-98", "ДТ" };
        FilterFuelComboBox.SelectedIndex = 0;

        FilterPumpComboBox.ItemsSource = new[] { "Все", "1", "2", "3", "4", "5", "6" };
        FilterPumpComboBox.SelectedIndex = 0;
        AnalyticsTabInitializedText.Text = "История начнет заполняться после запуска симуляции.";
    }

    private void CaptureSensorSnapshots()
    {
        var timestamp = simulationStartTime.AddSeconds(simulationManager.SimulationTime);

        foreach (var pump in simulationManager.Pumps)
        {
            foreach (var pistol in pump.Pistols)
            {
                var tank = simulationManager.FuelTanks.FirstOrDefault(t => t.Type == pistol.FuelType);
                if (tank == null)
                {
                    continue;
                }

                sensorHistory.Add(new SensorSnapshot
                {
                    Timestamp = timestamp,
                    SimulationSecond = simulationManager.SimulationTime,
                    PumpId = pump.Id,
                    FuelType = pistol.FuelType,
                    TankType = tank.Type,
                    FuelLevel = tank.CurrentLevel,
                    FlowRate = pistol.FlowRate,
                    Pressure = pistol.Sensors.TryGetValue("Pressure", out var pressure) ? pressure : 0,
                    Temperature = pistol.Sensors.TryGetValue("Temperature", out var temperature) ? temperature : 0,
                    Leak = pistol.Sensors.TryGetValue("Leak", out var leak) ? leak : 0,
                    Voltage = pistol.Sensors.TryGetValue("Voltage", out var voltage) ? voltage : 0,
                    IsAccident = pump.Status == "Авария" || pistol.Status == "Авария"
                });
            }
        }

        // Скользящее окно: храним данные не более чем за MaxChartPointsPerSeries секунд * 2.
        // 24 записи/тик × MaxChartPointsPerSeries × 2 = максимальный размер буфера.
        var maxBufferSize = MaxChartPointsPerSeries * 24 * 2;
        if (sensorHistory.Count > maxBufferSize)
        {
            var cutoff = timestamp.AddSeconds(-(MaxChartPointsPerSeries * 2));
            sensorHistory.RemoveAll(s => s.Timestamp < cutoff);
        }
    }

    private bool TryGetDateTimeRange(out DateTime start, out DateTime end)
    {
        start = DateTime.MinValue;
        end = DateTime.MaxValue;

        if (StartDatePicker.SelectedDate is not DateTime startDate || EndDatePicker.SelectedDate is not DateTime endDate)
        {
            AnalyticsTabInitializedText.Text = "Выберите даты начала и окончания.";
            return false;
        }

        if (!TimeSpan.TryParseExact(StartTimeTextBox.Text.Trim(), "hh\\:mm\\:ss", CultureInfo.InvariantCulture, out var startTime))
        {
            AnalyticsTabInitializedText.Text = "Формат времени начала: ЧЧ:ММ:СС.";
            return false;
        }

        if (!TimeSpan.TryParseExact(EndTimeTextBox.Text.Trim(), "hh\\:mm\\:ss", CultureInfo.InvariantCulture, out var endTime))
        {
            AnalyticsTabInitializedText.Text = "Формат времени окончания: ЧЧ:ММ:СС.";
            return false;
        }

        start = startDate.Date.Add(startTime);
        end = endDate.Date.Add(endTime);
        if (end < start)
        {
            AnalyticsTabInitializedText.Text = "Период задан неверно: окончание раньше начала.";
            return false;
        }

        return true;
    }

    private List<SensorSnapshot> FilterSnapshots()
    {
        if (!TryGetDateTimeRange(out var start, out var end))
        {
            return new List<SensorSnapshot>();
        }

        IEnumerable<SensorSnapshot> query = sensorHistory.Where(s => s.Timestamp >= start && s.Timestamp <= end);

        if (FilterFuelComboBox.SelectedItem is string fuelFilter && fuelFilter != "Все")
        {
            query = query.Where(s => s.FuelType == fuelFilter);
        }

        if (FilterPumpComboBox.SelectedItem is string pumpFilter && pumpFilter != "Все" && int.TryParse(pumpFilter, out int pumpId))
        {
            query = query.Where(s => s.PumpId == pumpId);
        }

        return query.OrderBy(s => s.Timestamp).ToList();
    }

    private string BuildSeriesKey(SensorSnapshot snapshot)
    {
        var fuelFilter = FilterFuelComboBox.SelectedItem?.ToString() ?? "Все";
        var pumpFilter = FilterPumpComboBox.SelectedItem?.ToString() ?? "Все";

        if (fuelFilter == "Все" && pumpFilter == "Все")
        {
            return $"Колонка {snapshot.PumpId} / {snapshot.FuelType}";
        }

        if (fuelFilter == "Все")
        {
            return snapshot.FuelType;
        }

        if (pumpFilter == "Все")
        {
            return $"Колонка {snapshot.PumpId}";
        }

        return $"Колонка {snapshot.PumpId} / {snapshot.FuelType}";
    }

    private Dictionary<string, Brush> BuildSeriesColorMap(List<SensorSnapshot> snapshots)
    {
        var groupedKeys = snapshots
            .GroupBy(BuildSeriesKey)
            .OrderBy(g => g.Key)
            .Select(g => g.Key)
            .ToList();

        var map = new Dictionary<string, Brush>();
        for (int i = 0; i < groupedKeys.Count; i++)
        {
            map[groupedKeys[i]] = analyticsBrushes[i % analyticsBrushes.Count];
        }

        return map;
    }

    private void UpdateAnalyticsLegend(Dictionary<string, Brush> seriesColorMap)
    {
        analyticsLegendItems.Clear();
        foreach (var item in seriesColorMap.OrderBy(k => k.Key))
        {
            analyticsLegendItems.Add(new AnalyticsLegendItem
            {
                Label = item.Key,
                Color = item.Value
            });
        }

        analyticsLegendWindow?.UpdateLegend(analyticsLegendItems);
    }

    private void DrawSensorChart(
        Canvas chartCanvas,
        List<SensorSnapshot> snapshots,
        Func<SensorSnapshot, double> selector,
        Dictionary<string, Brush> seriesColorMap,
        string xAxisTitle,
        string yAxisTitle)
    {
        chartCanvas.Children.Clear();
        if (snapshots.Count == 0)
        {
            return;
        }

        double width = chartCanvas.ActualWidth;
        double height = chartCanvas.ActualHeight;
        if (width < 50 || height < 40)
        {
            return;
        }

        const double leftPadding = 40;
        const double rightPadding = 20;
        const double topPadding = 10;
        const double bottomPadding = 22;

        var plotWidth = width - leftPadding - rightPadding;
        var plotHeight = height - topPadding - bottomPadding;
        if (plotWidth <= 0 || plotHeight <= 0)
        {
            return;
        }

        // Строим windowed группы — каждая серия содержит только последние N точек
        var grouped = snapshots
            .GroupBy(BuildSeriesKey)
            .OrderBy(g => g.Key)
            .Select(g => (Key: g.Key, Points: g.OrderBy(s => s.Timestamp).TakeLast(MaxChartPointsPerSeries).ToList()))
            .Where(g => g.Points.Count > 0)
            .ToList();

        if (grouped.Count == 0) return;

        // minTime/maxTime и Y-диапазон только из windowed точек — ось X скользит влево
        var allWindowedPoints = grouped.SelectMany(g => g.Points).ToList();
        var allValues = allWindowedPoints.Select(selector).ToList();
        var minValue = allValues.Min();
        var maxValue = allValues.Max();
        if (Math.Abs(maxValue - minValue) < 0.0001)
        {
            maxValue += 1;
            minValue -= 1;
        }

        var minTime = allWindowedPoints.Min(s => s.Timestamp);
        var maxTime = allWindowedPoints.Max(s => s.Timestamp);
        var totalSeconds = Math.Max((maxTime - minTime).TotalSeconds, 1);

        var axisX = new Line
        {
            X1 = leftPadding,
            Y1 = topPadding + plotHeight,
            X2 = leftPadding + plotWidth,
            Y2 = topPadding + plotHeight,
            Stroke = Brushes.Gray,
            StrokeThickness = 1
        };
        var axisY = new Line
        {
            X1 = leftPadding,
            Y1 = topPadding,
            X2 = leftPadding,
            Y2 = topPadding + plotHeight,
            Stroke = Brushes.Gray,
            StrokeThickness = 1
        };
        chartCanvas.Children.Add(axisX);
        chartCanvas.Children.Add(axisY);

        var minLabel = new TextBlock { Text = minValue.ToString("F1"), FontSize = 10, Foreground = Brushes.DimGray };
        var maxLabel = new TextBlock { Text = maxValue.ToString("F1"), FontSize = 10, Foreground = Brushes.DimGray };
        Canvas.SetLeft(minLabel, 2);
        Canvas.SetTop(minLabel, topPadding + plotHeight - 12);
        Canvas.SetLeft(maxLabel, 2);
        Canvas.SetTop(maxLabel, topPadding - 2);
        chartCanvas.Children.Add(minLabel);
        chartCanvas.Children.Add(maxLabel);

        var xAxisTitleText = new TextBlock { Text = xAxisTitle, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Brushes.DimGray };
        xAxisTitleText.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Canvas.SetLeft(xAxisTitleText, leftPadding + (plotWidth - xAxisTitleText.DesiredSize.Width) / 2);
        Canvas.SetTop(xAxisTitleText, topPadding + plotHeight + 2);
        chartCanvas.Children.Add(xAxisTitleText);

        var yAxisTitleText = new TextBlock { Text = yAxisTitle, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Brushes.DimGray };
        yAxisTitleText.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Canvas.SetLeft(yAxisTitleText, 2);
        Canvas.SetTop(yAxisTitleText, topPadding + (plotHeight - yAxisTitleText.DesiredSize.Height) / 2);
        chartCanvas.Children.Add(yAxisTitleText);

        foreach (var (key, points) in grouped)
        {
            var polyline = new Polyline
            {
                Stroke = seriesColorMap.TryGetValue(key, out var brush) ? brush : Brushes.Gray,
                StrokeThickness = 2
            };

            foreach (var point in points)
            {
                var x = leftPadding + ((point.Timestamp - minTime).TotalSeconds / totalSeconds) * plotWidth;
                var y = topPadding + (1 - (selector(point) - minValue) / (maxValue - minValue)) * plotHeight;
                polyline.Points.Add(new Point(x, y));
            }

            chartCanvas.Children.Add(polyline);
        }
    }

    private void RefreshAnalytics()
    {
        if (StartDatePicker == null)
        {
            return;
        }

        var filtered = FilterSnapshots();

        var seriesColorMap = BuildSeriesColorMap(filtered);
        UpdateAnalyticsLegend(seriesColorMap);

        DrawSensorChart(FuelLevelChartCanvas, filtered, s => s.FuelLevel, seriesColorMap, "Время (с)", "литров");
        DrawSensorChart(FlowRateChartCanvas, filtered, s => s.FlowRate, seriesColorMap, "Время (с)", "л/с");
        DrawSensorChart(PressureChartCanvas, filtered, s => s.Pressure, seriesColorMap, "Время (с)", "бар");
        DrawSensorChart(TemperatureChartCanvas, filtered, s => s.Temperature, seriesColorMap, "Время (мин)", "°C");
        DrawSensorChart(LeakChartCanvas, filtered, s => s.Leak, seriesColorMap, "Время (с)", "ppm");
        DrawSensorChart(VoltageChartCanvas, filtered, s => s.Voltage, seriesColorMap, "Время (с)", "В");

        if (filtered.Count == 0)
        {
            StatsTextBlock.Text = "Статистика: нет данных за выбранный период и фильтры.";
            return;
        }

        var averageFlow = filtered.Average(s => s.FlowRate);
        var minFlow = filtered.Min(s => s.FlowRate);
        var maxFlow = filtered.Max(s => s.FlowRate);
        var totalConsumption = filtered.Sum(s => s.FlowRate);
        var accidents = filtered.Count(s => s.IsAccident);
        var accidentSituations = CountAccidentSituations(filtered);

        StatsTextBlock.Text =
            $"Средний расход: {averageFlow:F2} л/с   |   " +
            $"Мин/макс расход: {minFlow:F2}/{maxFlow:F2} л/с   |   " +
            $"Суммарный расход за период: {totalConsumption:F2} л   |   " +
            $"Количество аварийных срезов: {accidents}   |   " +
            $"Количество аварийных ситуаций: {accidentSituations}";

        AnalyticsTabInitializedText.Text = $"Точек в выборке: {filtered.Count}. Последнее обновление: {DateTime.Now:HH:mm:ss}";
    }

    private void AnalyticsFilterChanged(object sender, RoutedEventArgs e)
    {
        RefreshAnalytics();
    }

    private static int CountAccidentSituations(List<SensorSnapshot> snapshots)
    {
        // Считаем только моменты начала аварии на уровне КОЛОНКИ.
        // Один переход колонки в аварийное состояние = одна аварийная ситуация,
        // даже если одновременно/последовательно затронуты несколько пистолетов.
        var situations = 0;

        var pumpTimeStates = snapshots
            .GroupBy(s => new { s.PumpId, s.Timestamp })
            .Select(g => new
            {
                g.Key.PumpId,
                g.Key.Timestamp,
                IsAccident = g.Any(x => x.IsAccident)
            })
            .GroupBy(x => x.PumpId)
            .Select(g => g.OrderBy(x => x.Timestamp));

        foreach (var pumpTimeline in pumpTimeStates)
        {
            bool previousAccident = false;
            foreach (var point in pumpTimeline)
            {
                if (point.IsAccident && !previousAccident)
                {
                    situations++;
                }

                previousAccident = point.IsAccident;
            }
        }

        return situations;
    }

    private void AnalyticsChartCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        RefreshAnalytics();
    }

    private void ApplyAnalyticsFilters_Click(object sender, RoutedEventArgs e)
    {
        RefreshAnalytics();
    }

    private void ShowAnalyticsLegend_Click(object sender, RoutedEventArgs e)
    {
        if (analyticsLegendWindow == null || !analyticsLegendWindow.IsLoaded)
        {
            analyticsLegendWindow = new AnalyticsLegendWindow
            {
                Owner = this
            };
            analyticsLegendWindow.Closed += (_, _) => analyticsLegendWindow = null;
        }

        analyticsLegendWindow.UpdateLegend(analyticsLegendItems);
        analyticsLegendWindow.Show();
        analyticsLegendWindow.Activate();
    }

    private void StartSimulation(object sender, RoutedEventArgs e)
    {
        simulationManager.Start();
    }

    private void StopSimulation(object sender, RoutedEventArgs e)
    {
        simulationManager.Stop();
    }

    private void ConnectTanker(object sender, RoutedEventArgs e)
    {
        simulationManager.ConnectTanker();
    }

    private void RefuelTank(object sender, RoutedEventArgs e)
    {
        var button = sender as Button;
        if (button?.Tag?.ToString() is string type)
        {
            simulationManager.RefuelTank(type);
        }
    }

    private void DrainToLowLevel(object sender, RoutedEventArgs e)
    {
        var button = sender as Button;
        if (button?.Tag?.ToString() is string type)
        {
            simulationManager.DrainToLowLevel(type);
        }
    }

    private void RepairPump(object sender, RoutedEventArgs e)
    {
        var button = sender as Button;
        if (button?.Tag?.ToString() is string tag && int.TryParse(tag, out int pumpId))
        {
            simulationManager.RepairPump(pumpId);
        }
    }

    private string GetPumpFaultReason(Pump pump)
    {
        if (pump.Status == "Авария")
        {
            var electricalFailure = pump.Pistols.FirstOrDefault(p => p.FaultType == "ElectricalFailure");
            if (electricalFailure != null)
                return "Электросбой";
            var pumpFailure = pump.Pistols.FirstOrDefault(p => p.FaultType == "PumpFailure");
            if (pumpFailure != null)
                return "Сбой колонки";
            return "Авария на пистолете";
        }
        if (pump.Status == "Busy" && pump.Pistols.All(p => p.FlowRate == 0))
            return "Отсутствие потока";
        return "Неизвестная неисправность";
    }

    private string GetPumpFaultReasonDetailed(Pistol pistol)
    {
        if (pistol.FaultType == "ElectricalFailure")
            return "электросбой";
        if (pistol.FaultType == "PumpFailure")
            return "сбой пистолета";
        if (pistol.Status == "Авария")
            return "сбой пистолета";
        return "неисправность";
    }

    private void AnimatePipeFlow(Line pipe)
    {
        var animation = new DoubleAnimation
        {
            From = 0,
            To = 10,
            Duration = TimeSpan.FromSeconds(1),
            RepeatBehavior = RepeatBehavior.Forever
        };
        pipe.BeginAnimation(Line.StrokeDashOffsetProperty, animation);
    }

    private void AnimateTankerArrival()
    {
        // В новой 2D схеме анимация цистерны реализуется иначе или не требуется
    }

    private void ShowHose(int pumpId, bool show)
    {
        // В новой 2D схеме анимация шланга реализуется иначе
    }

    private void AnimateParticle(string fuelType)
    {
        // В новой 2D схеме анимация частиц реализуется иначе
    }

    private void BlinkLight(Ellipse light)
    {
        var animation = new DoubleAnimation
        {
            From = 1,
            To = 0,
            Duration = TimeSpan.FromSeconds(0.5),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        light.BeginAnimation(UIElement.OpacityProperty, animation);
    }

    private void UpdatePipeAnimations()
    {
        // Получить список активных насосов (которые сейчас заправляют)
        var currentActivePumps = simulationManager.Pumps.Where(p => p.Status == "Busy").ToList();
        var currentActivePipes = currentActivePumps.SelectMany(p => p.Pistols.Where(pistol => pistol.Status == "Busy").Select(pistol => (pistol.FuelType, p.Id))).ToHashSet();

        // Найти трубы, которые нужно начать анимировать
        var pipesToStart = currentActivePipes.Except(activePipeAnimations);
        // Найти трубы, которые нужно остановить анимировать
        var pipesToStop = activePipeAnimations.Except(currentActivePipes);

        // Запустить анимацию для новых активных труб
        foreach ((string fuelType, int pumpId) in pipesToStart)
        {
            if (animatedFuelPipes.TryGetValue((fuelType, pumpId), out var pipe))
            {
                AnimateFuelFlow(pipe, true);
            }
        }

        // Остановить анимацию для неактивных труб
        foreach ((string fuelType, int pumpId) in pipesToStop)
        {
            if (animatedFuelPipes.TryGetValue((fuelType, pumpId), out var pipe))
            {
                AnimateFuelFlow(pipe, false);
            }
        }

        // Обновить список активных анимаций
        activePipeAnimations = currentActivePipes;
    }

    private void AnimateFuelFlow(Polyline pipe, bool start)
    {
        if (start)
        {
            // Установить свойства перед показом
            pipe.Stroke = Brushes.Red; // Красная пунктирная линия для всех анимаций
            pipe.StrokeDashArray = new DoubleCollection { 15, 10 }; // Длинные штрихи с пробелами
            pipe.Opacity = 1.0; // Сделать видимой
            
            // Создать анимацию "волны" по трубе (от цистерны к колонке)
            var animation = new DoubleAnimation
            {
                From = 25, // Начать с полного паттерна
                To = -25,  // Двигать волну слева направо (от цистерны к колонке)
                Duration = TimeSpan.FromSeconds(1.5),
                RepeatBehavior = RepeatBehavior.Forever,
                AutoReverse = false
            };
            pipe.BeginAnimation(Polyline.StrokeDashOffsetProperty, animation);
        }
        else
        {
            // Остановить анимацию и скрыть трубу
            pipe.BeginAnimation(Polyline.StrokeDashOffsetProperty, null);
            pipe.StrokeDashArray = null;
            pipe.Opacity = 0.0;
        }
    }

    private void PumpExtra1_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        var pump = simulationManager.Pumps.FirstOrDefault(p => p.Id == 1);
        if (pump != null)
        {
            var window = new PumpDetailsWindow(pump, simulationManager);
            openPumpWindows.Add(window);
            window.Closed += (s, args) => openPumpWindows.Remove(window);
            window.Show();
        }
    }

    private void PumpExtra2_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        var pump = simulationManager.Pumps.FirstOrDefault(p => p.Id == 2);
        if (pump != null)
        {
            var window = new PumpDetailsWindow(pump, simulationManager);
            openPumpWindows.Add(window);
            window.Closed += (s, args) => openPumpWindows.Remove(window);
            window.Show();
        }
    }

    private void PumpExtra3_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        var pump = simulationManager.Pumps.FirstOrDefault(p => p.Id == 3);
        if (pump != null)
        {
            var window = new PumpDetailsWindow(pump, simulationManager);
            openPumpWindows.Add(window);
            window.Closed += (s, args) => openPumpWindows.Remove(window);
            window.Show();
        }
    }

    private void PumpExtra4_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        var pump = simulationManager.Pumps.FirstOrDefault(p => p.Id == 4);
        if (pump != null)
        {
            var window = new PumpDetailsWindow(pump, simulationManager);
            openPumpWindows.Add(window);
            window.Closed += (s, args) => openPumpWindows.Remove(window);
            window.Show();
        }
    }

    private void PumpExtra5_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        var pump = simulationManager.Pumps.FirstOrDefault(p => p.Id == 5);
        if (pump != null)
        {
            var window = new PumpDetailsWindow(pump, simulationManager);
            openPumpWindows.Add(window);
            window.Closed += (s, args) => openPumpWindows.Remove(window);
            window.Show();
        }
    }

    private void PumpExtra6_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        var pump = simulationManager.Pumps.FirstOrDefault(p => p.Id == 6);
        if (pump != null)
        {
            var window = new PumpDetailsWindow(pump, simulationManager);
            openPumpWindows.Add(window);
            window.Closed += (s, args) => openPumpWindows.Remove(window);
            window.Show();
        }
    }

    private void FixAlert(object sender, RoutedEventArgs e)
    {
        if (AlertsListBox.SelectedItem is string alert)
        {
            if (alert.Contains("Резервуар"))
            {
                string fuelType = alert.Split(':')[0].Replace("Резервуар ", "").Trim();
                simulationManager.RefuelTank(fuelType);
            }
            else if (alert.Contains("Насос"))
            {
                string pumpStr = alert.Split(':')[0].Replace("Насос ", "").Trim();
                if (int.TryParse(pumpStr, out int pumpId))
                {
                    simulationManager.RepairPump(pumpId);
                }
            }
            alerts.Remove(alert);
        }
    }

    // ====== KPI Dashboard Methods ======

    private void UpdateKPIDashboard()
    {
        // Обновить метрики
        UpdateKPIMetrics();
        
        // Перерисовать графики
        if (FuelConsumptionPieCanvas != null)
            DrawFuelConsumptionPieChart();
        
        if (HourlyFlowChartCanvas != null)
            DrawHourlyFlowChart();
            
        if (HeatmapCanvas != null)
            DrawHeatmap();
    }

    private void UpdateKPIMetrics()
    {
        try
        {
            // Общий объем топлива
            double totalFuel = simulationManager.FuelTanks.Sum(t => t.CurrentLevel);
            double totalCapacity = simulationManager.FuelTanks.Sum(t => t.Capacity);
            double fuelPercent = totalCapacity > 0 ? (totalFuel / totalCapacity) * 100 : 0;
            
            TotalFuelTextBlock.Text = $"{totalFuel:F0} л";
            TotalFuelPercentTextBlock.Text = $"{fuelPercent:F1}%";

            // Время работы без аварий (uptime)
            int totalSimulationSeconds = simulationManager.SimulationTime;
            
            // Считаем количество аварий из истории
            int currentAccidents = sensorHistory.Count(s => s.IsAccident);
            if (currentAccidents > accidentCount)
            {
                accidentCount = currentAccidents;
                lastAccidentTime = DateTime.Now;
            }

            TimeSpan uptimeSpan;
            if (lastAccidentTime.HasValue)
            {
                uptimeSpan = DateTime.Now - lastAccidentTime.Value;
            }
            else
            {
                uptimeSpan = TimeSpan.FromSeconds(totalSimulationSeconds);
            }

            double uptimePercent = totalSimulationSeconds > 0 ? 
                ((totalSimulationSeconds - (int)((DateTime.Now - simulationStartTime).TotalSeconds - uptimeSpan.TotalSeconds)) / (double)totalSimulationSeconds) * 100 : 100;
            
            uptimePercent = Math.Max(0, Math.Min(100, uptimePercent));

            UptimePercentTextBlock.Text = $"{uptimePercent:F1}%";
            UptimeDurationTextBlock.Text = $"{uptimeSpan.Hours:D2}:{uptimeSpan.Minutes:D2}:{uptimeSpan.Seconds:D2}";

            // Активные насосы
            int activePumps = simulationManager.Pumps.Count(p => p.Status == "Busy");
            int totalPumps = simulationManager.Pumps.Count;
            double activePumpPercent = (activePumps / (double)totalPumps) * 100;
            
            ActivePumpsTextBlock.Text = $"{activePumps}/{totalPumps}";
            ActivePumpsPercentTextBlock.Text = $"{activePumpPercent:F1}%";

            // Текущий расход
            double currentFlow = simulationManager.Pumps
                .SelectMany(p => p.Pistols)
                .Where(p => p.Status == "Busy")
                .Sum(p => p.FlowRate);

            CurrentFlowTextBlock.Text = $"{currentFlow:F2} л/с";
            CurrentFlowValueTextBlock.Text = $"(за последний срез)";

            // Обновить часовые данные расхода
            UpdateHourlyFlowData();
            
            // Обновить данные heatmap
            UpdateHeatmapData();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in UpdateKPIMetrics: {ex.Message}");
        }
    }

    private void UpdateHourlyFlowData()
    {
        hourlyFlowData.Clear();
        var periodMinutes = GetSelectedKpiPeriodMinutes();
        var bucketSize = periodMinutes <= 30 ? 1 : 5;

        var endTime = DateTime.Now;
        var startTime = endTime.AddMinutes(-periodMinutes);

        var filtered = sensorHistory
            .Where(s => s.Timestamp >= startTime && s.Timestamp <= endTime)
            .ToList();

        var bucketStarts = new List<DateTime>();
        for (int minute = 0; minute < periodMinutes; minute += bucketSize)
        {
            bucketStarts.Add(startTime.AddMinutes(minute));
        }

        foreach (var bucketStart in bucketStarts)
        {
            var bucketEnd = bucketStart.AddMinutes(bucketSize);
            var flow = filtered
                .Where(s => s.Timestamp >= bucketStart && s.Timestamp < bucketEnd)
                .Sum(s => s.FlowRate);

            hourlyFlowData.Add((bucketStart, flow));
        }
    }

    private void UpdateHeatmapData()
    {
        // Очистить старые данные
        pumpFuelFlow.Clear();

        // Группировать по колонке и типу топлива
        foreach (var snapshot in sensorHistory)
        {
            var key = (snapshot.PumpId, snapshot.FuelType);
            if (pumpFuelFlow.ContainsKey(key))
            {
                pumpFuelFlow[key] += snapshot.FlowRate;
            }
            else
            {
                pumpFuelFlow[key] = snapshot.FlowRate;
            }
        }
    }

    private void DrawFuelConsumptionPieChart()
    {
        try
        {
            FuelConsumptionPieCanvas.Children.Clear();
            double canvasWidth  = FuelConsumptionPieCanvas.ActualWidth;
            double canvasHeight = FuelConsumptionPieCanvas.ActualHeight;
            if (canvasWidth == 0 || canvasHeight == 0) return;

            var fuels      = new[] { "АИ-92", "АИ-95", "ДТ", "АИ-98" };
            var fuelColors = new Brush[]
            {
                new SolidColorBrush(Color.FromRgb(30,  144, 255)), // DodgerBlue
                new SolidColorBrush(Color.FromRgb(34,  139,  34)), // ForestGreen
                new SolidColorBrush(Color.FromRgb(218, 165,  32)), // Goldenrod
                new SolidColorBrush(Color.FromRgb(220,  80,  40))  // OrangeRed
            };

            // Суммарный расход по каждому типу топлива из истории снапшотов
            var consumption = fuels.ToDictionary(
                f => f,
                f => sensorHistory.Where(s => s.FuelType == f).Sum(s => s.FlowRate));

            double total = consumption.Values.Sum();

            const double legendWidth = 185;
            double availableWidth = canvasWidth - legendWidth;
            double radius  = Math.Min(availableWidth / 2.0, canvasHeight / 2.0) - 16;
            double centerX = availableWidth / 2.0;
            double centerY = canvasHeight / 2.0;

            if (total <= 0 || radius <= 0)
            {
                var emptyCircle = new Ellipse
                {
                    Width = radius * 2, Height = radius * 2,
                    Fill = new SolidColorBrush(Color.FromRgb(230, 230, 230)),
                    Stroke = Brushes.Silver, StrokeThickness = 1.5
                };
                Canvas.SetLeft(emptyCircle, centerX - radius);
                Canvas.SetTop(emptyCircle,  centerY - radius);
                FuelConsumptionPieCanvas.Children.Add(emptyCircle);

                var noData = new TextBlock
                {
                    Text = "Нет данных", FontSize = 13, Foreground = Brushes.Gray,
                    FontStyle = FontStyles.Italic
                };
                Canvas.SetLeft(noData, centerX - 40);
                Canvas.SetTop(noData,  centerY - 9);
                FuelConsumptionPieCanvas.Children.Add(noData);
                return;
            }

            // ── рисуем секторы ─────────────────────────────────────
            double startAngleDeg = -90.0; // начало сверху

            for (int i = 0; i < fuels.Length; i++)
            {
                double value = consumption[fuels[i]];
                if (value <= 0) continue;

                double sweepDeg = value / total * 360.0;
                // Если весь круг занят одним сектором — рисуем эллипс целиком
                if (Math.Abs(sweepDeg - 360.0) < 0.001)
                {
                    var full = new Ellipse
                    {
                        Width = radius * 2, Height = radius * 2,
                        Fill = fuelColors[i],
                        Stroke = Brushes.White, StrokeThickness = 2
                    };
                    Canvas.SetLeft(full, centerX - radius);
                    Canvas.SetTop(full,  centerY - radius);
                    FuelConsumptionPieCanvas.Children.Add(full);
                }
                else
                {
                    double startRad = startAngleDeg * Math.PI / 180.0;
                    double endRad   = (startAngleDeg + sweepDeg) * Math.PI / 180.0;

                    var startPt = new Point(centerX + radius * Math.Cos(startRad),
                                           centerY + radius * Math.Sin(startRad));
                    var endPt   = new Point(centerX + radius * Math.Cos(endRad),
                                           centerY + radius * Math.Sin(endRad));

                    var figure = new PathFigure { StartPoint = new Point(centerX, centerY), IsClosed = true };
                    figure.Segments.Add(new LineSegment(startPt, true));
                    figure.Segments.Add(new ArcSegment(
                        endPt,
                        new Size(radius, radius),
                        0,
                        sweepDeg > 180,
                        SweepDirection.Clockwise,
                        true));

                    var geo = new PathGeometry();
                    geo.Figures.Add(figure);

                    FuelConsumptionPieCanvas.Children.Add(new Path
                    {
                        Data = geo,
                        Fill = fuelColors[i],
                        Stroke = Brushes.White,
                        StrokeThickness = 2
                    });
                }

                // Метка % внутри сектора
                double midRad    = (startAngleDeg + sweepDeg / 2.0) * Math.PI / 180.0;
                double lblRadius = radius * 0.62;
                double lblX = centerX + lblRadius * Math.Cos(midRad);
                double lblY = centerY + lblRadius * Math.Sin(midRad);
                double pct  = value / total * 100.0;

                if (pct >= 4)
                {
                    var lbl = new TextBlock
                    {
                        Text = $"{pct:F1}%",
                        FontSize = 11, FontWeight = FontWeights.Bold,
                        Foreground = Brushes.White
                    };
                    Canvas.SetLeft(lbl, lblX - 16);
                    Canvas.SetTop(lbl,  lblY - 8);
                    FuelConsumptionPieCanvas.Children.Add(lbl);
                }

                startAngleDeg += sweepDeg;
            }

            // Тонкое кольцо поверх для красоты
            var ring = new Ellipse
            {
                Width = radius * 2, Height = radius * 2,
                Fill = Brushes.Transparent,
                Stroke = Brushes.White, StrokeThickness = 1
            };
            Canvas.SetLeft(ring, centerX - radius);
            Canvas.SetTop(ring,  centerY - radius);
            FuelConsumptionPieCanvas.Children.Add(ring);

            // ── легенда справа ────────────────────────────────────
            double lx = canvasWidth - legendWidth + 8;
            double ly = (canvasHeight - fuels.Length * 46) / 2.0;
            if (ly < 8) ly = 8;

            for (int i = 0; i < fuels.Length; i++)
            {
                double value = consumption[fuels[i]];
                double pct   = value / total * 100.0;
                double rowY  = ly + i * 46;

                // Цветной прямоугольник
                var colorBox = new Rectangle
                {
                    Width = 16, Height = 16,
                    Fill = fuelColors[i],
                    RadiusX = 3, RadiusY = 3
                };
                Canvas.SetLeft(colorBox, lx);
                Canvas.SetTop(colorBox,  rowY + 1);
                FuelConsumptionPieCanvas.Children.Add(colorBox);

                // Название топлива
                var fuelName = new TextBlock
                {
                    Text = fuels[i],
                    FontSize = 13, FontWeight = FontWeights.Bold,
                    Foreground = Brushes.Black
                };
                Canvas.SetLeft(fuelName, lx + 24);
                Canvas.SetTop(fuelName, rowY - 1);
                FuelConsumptionPieCanvas.Children.Add(fuelName);

                // Объём и процент
                var fuelValue = new TextBlock
                {
                    Text = $"{value:F1} л  ({pct:F1}%)",
                    FontSize = 11,
                    Foreground = Brushes.DimGray
                };
                Canvas.SetLeft(fuelValue, lx + 24);
                Canvas.SetTop(fuelValue, rowY + 17);
                FuelConsumptionPieCanvas.Children.Add(fuelValue);
            }

            // Итоговая строка
            var totalLabel = new TextBlock
            {
                Text = $"Итого: {total:F1} л",
                FontSize = 11, FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.Black
            };
            Canvas.SetLeft(totalLabel, lx);
            Canvas.SetTop(totalLabel, ly + fuels.Length * 46 + 8);
            FuelConsumptionPieCanvas.Children.Add(totalLabel);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in DrawFuelConsumptionPieChart: {ex.Message}");
        }
    }

    private void DrawHourlyFlowChart()
    {
        try
        {
            HourlyFlowChartCanvas.Children.Clear();
            double canvasWidth = HourlyFlowChartCanvas.ActualWidth;
            double canvasHeight = HourlyFlowChartCanvas.ActualHeight;

            if (canvasWidth == 0 || canvasHeight == 0) return;

            double margin = 50;
            double chartWidth = canvasWidth - margin * 2;
            double chartHeight = canvasHeight - margin * 2;

            // Найти макс значение
            double maxFlow = hourlyFlowData.Count > 0 ? hourlyFlowData.Max(x => x.TotalFlow) : 100;
            if (maxFlow == 0) maxFlow = 100;

            // Оси
            var yAxis = new Line
            {
                X1 = margin,
                Y1 = margin,
                X2 = margin,
                Y2 = canvasHeight - margin,
                Stroke = Brushes.Black,
                StrokeThickness = 2
            };
            HourlyFlowChartCanvas.Children.Add(yAxis);

            var xAxis = new Line
            {
                X1 = margin,
                Y1 = canvasHeight - margin,
                X2 = canvasWidth - margin,
                Y2 = canvasHeight - margin,
                Stroke = Brushes.Black,
                StrokeThickness = 2
            };
            HourlyFlowChartCanvas.Children.Add(xAxis);

            // Подписи осей
            var xAxisLabel = new TextBlock
            {
                Text = "Время",
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.Black
            };
            Canvas.SetLeft(xAxisLabel, canvasWidth - margin - 45);
            Canvas.SetTop(xAxisLabel, canvasHeight - margin + 22);
            HourlyFlowChartCanvas.Children.Add(xAxisLabel);

            var yAxisLabel = new TextBlock
            {
                Text = "Литров",
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.Black
            };
            Canvas.SetLeft(yAxisLabel, 6);
            Canvas.SetTop(yAxisLabel, margin - 24);
            HourlyFlowChartCanvas.Children.Add(yAxisLabel);

            // Риски и шкала по оси Y
            const int yTicks = 5;
            for (int tick = 0; tick <= yTicks; tick++)
            {
                double ratio = tick / (double)yTicks;
                double y = canvasHeight - margin - ratio * chartHeight;
                double value = maxFlow * ratio;

                var tickLine = new Line
                {
                    X1 = margin - 6,
                    Y1 = y,
                    X2 = margin,
                    Y2 = y,
                    Stroke = Brushes.Black,
                    StrokeThickness = 1
                };
                HourlyFlowChartCanvas.Children.Add(tickLine);

                var gridLine = new Line
                {
                    X1 = margin,
                    Y1 = y,
                    X2 = canvasWidth - margin,
                    Y2 = y,
                    Stroke = Brushes.LightGray,
                    StrokeThickness = 0.8,
                    Opacity = 0.7
                };
                HourlyFlowChartCanvas.Children.Add(gridLine);

                var yValueLabel = new TextBlock
                {
                    Text = value.ToString("F1"),
                    FontSize = 9,
                    Foreground = Brushes.DimGray
                };
                Canvas.SetLeft(yValueLabel, 10);
                Canvas.SetTop(yValueLabel, y - 8);
                HourlyFlowChartCanvas.Children.Add(yValueLabel);
            }

            // Нарисовать столбцы для каждого интервала
            if (hourlyFlowData.Count > 0)
            {
                double barWidth = chartWidth / Math.Max(1, hourlyFlowData.Count);

                for (int i = 0; i < hourlyFlowData.Count; i++)
                {
                    var (bucketStart, flow) = hourlyFlowData[i];
                    double barHeight = (flow / maxFlow) * chartHeight;

                    var bar = new Rectangle
                    {
                        Width = barWidth - 2,
                        Height = barHeight,
                        Fill = Brushes.SteelBlue,
                        Opacity = 0.8
                    };

                    double left = margin + i * barWidth + 1;
                    double top = canvasHeight - margin - barHeight;

                    Canvas.SetLeft(bar, left);
                    Canvas.SetTop(bar, top);
                    HourlyFlowChartCanvas.Children.Add(bar);

                    // Добавить время в оси X
                    int labelStep = Math.Max(1, hourlyFlowData.Count / 6);
                    if (i % labelStep == 0 || i == hourlyFlowData.Count - 1)
                    {
                        var timeLabel = new TextBlock
                        {
                            Text = bucketStart.ToString("HH:mm"),
                            FontSize = 9,
                            Foreground = Brushes.DarkGray
                        };
                        Canvas.SetLeft(timeLabel, left - 10);
                        Canvas.SetTop(timeLabel, canvasHeight - margin + 5);
                        HourlyFlowChartCanvas.Children.Add(timeLabel);
                    }
                }
            }

            // Добавить легенду
            var periodMinutes = GetSelectedKpiPeriodMinutes();
            var legend = new TextBlock
            {
                Text = $"Расход за последние {periodMinutes} мин",
                FontSize = 10,
                Foreground = Brushes.DarkGray
            };
            Canvas.SetLeft(legend, margin);
            Canvas.SetTop(legend, 5);
            HourlyFlowChartCanvas.Children.Add(legend);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in DrawHourlyFlowChart: {ex.Message}");
        }
    }

    private void DrawHeatmap()
    {
        try
        {
            HeatmapCanvas.Children.Clear();
            double canvasWidth = HeatmapCanvas.ActualWidth;
            double canvasHeight = HeatmapCanvas.ActualHeight;

            if (canvasWidth == 0 || canvasHeight == 0) return;

            // 6 колонок x 4 типа топлива
            int pumpCount = 6;
            int fuelTypes = 4;
            
            double cellWidth = canvasWidth / (pumpCount + 1);  // +1 для левой метки
            double cellHeight = canvasHeight / (fuelTypes + 1); // +1 для верхней метки

            var fuels = new[] { "АИ-92", "АИ-95", "ДТ", "АИ-98" };

            // Нарисовать сетку
            for (int pump = 1; pump <= pumpCount; pump++)
            {
                for (int fuelIdx = 0; fuelIdx < fuelTypes; fuelIdx++)
                {
                    var key = (pump, fuels[fuelIdx]);
                    double flow = pumpFuelFlow.ContainsKey(key) ? pumpFuelFlow[key] : 0;

                    // Нормализовать значение для цвета (0-255)
                    double maxFlow = pumpFuelFlow.Values.Count > 0 ? pumpFuelFlow.Values.Max() : 100;
                    if (maxFlow == 0) maxFlow = 100;

                    double normalized = Math.Min(1.0, flow / maxFlow);
                    
                    // Цвет от белого к синему
                    int r = (int)(255 * (1 - normalized));
                    int g = (int)(200 * (1 - normalized)); 
                    int b = 255;
                    
                    var color = Color.FromRgb((byte)r, (byte)g, (byte)b);
                    
                    var cell = new Rectangle
                    {
                        Width = cellWidth - 1,
                        Height = cellHeight - 1,
                        Fill = new SolidColorBrush(color),
                        Stroke = Brushes.LightGray,
                        StrokeThickness = 0.5
                    };

                    double left = cellWidth * pump;
                    double top = cellHeight * fuelIdx;

                    Canvas.SetLeft(cell, left);
                    Canvas.SetTop(cell, top);
                    HeatmapCanvas.Children.Add(cell);

                    // Добавить текст с значением расхода
                    var textBlock = new TextBlock
                    {
                        Text = $"{flow:F1}",
                        FontSize = 9,
                        Foreground = normalized > 0.5 ? Brushes.White : Brushes.Black,
                        TextAlignment = TextAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    Canvas.SetLeft(textBlock, left + 5);
                    Canvas.SetTop(textBlock, top + cellHeight / 2 - 8);
                    HeatmapCanvas.Children.Add(textBlock);
                }
            }

            // Добавить метки колонок сверху
            for (int pump = 1; pump <= pumpCount; pump++)
            {
                var label = new TextBlock
                {
                    Text = $"№{pump}",
                    FontSize = 10,
                    FontWeight = FontWeights.Bold,
                    TextAlignment = TextAlignment.Center
                };
                Canvas.SetLeft(label, cellWidth * pump + cellWidth / 2 - 15);
                Canvas.SetTop(label, 5);
                HeatmapCanvas.Children.Add(label);
            }

            // Добавить метки топлива слева
            for (int fuelIdx = 0; fuelIdx < fuelTypes; fuelIdx++)
            {
                var label = new TextBlock
                {
                    Text = fuels[fuelIdx],
                    FontSize = 10,
                    FontWeight = FontWeights.Bold,
                    TextAlignment = TextAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Canvas.SetLeft(label, 5);
                Canvas.SetTop(label, cellHeight * fuelIdx + cellHeight / 2 - 10);
                HeatmapCanvas.Children.Add(label);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in DrawHeatmap: {ex.Message}");
        }
    }

    private void KPIDashboard_CanvasSizeChanged(object sender, SizeChangedEventArgs e)
    {
        // Перерисовать графики при изменении размера
        UpdateKPIDashboard();
    }

    private int GetSelectedKpiPeriodMinutes()
    {
        if (KpiFlowPeriodComboBox?.SelectedItem is ComboBoxItem item &&
            item.Tag is string tag &&
            int.TryParse(tag, out int minutes))
        {
            return minutes;
        }

        return 60;
    }

    private void KpiFlowPeriodComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateHourlyFlowData();
        DrawHourlyFlowChart();
    }
}

public class LogEntry
{
    public string? Time { get; set; }
    public string? Event { get; set; }
    public string? Details { get; set; }
}
