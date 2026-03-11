using System;
using System.Collections.Generic;
using System.Linq;
using System.Timers;
using GasStationSimulator.Models;

namespace GasStationSimulator
{
    public class SimulationManager
    {
        public List<FuelTank> FuelTanks { get; } = new List<FuelTank>();
        public List<Pump> Pumps { get; } = new List<Pump>();
        public Tanker Tanker { get; } = new Tanker(20000);
        public List<Car> WaitingCars { get; } = new List<Car>();
        public List<Car> PumpingCars { get; } = new List<Car>(); // Машины, которые сейчас заправляются
        public Random Random { get; } = new Random();
        public System.Timers.Timer SimulationTimer { get; }
        public bool IsRunning { get; set; } = false;
        public List<string> Logs { get; } = new List<string>();

        public int SimulationTime { get; private set; }
        private double currentAmplitude = 311.0;

        // Позиции колонок (X, Y для верхней и нижней части)
        private readonly Dictionary<int, (double CenterX, double TopY, double BottomY)> pumpPositions = new()
        {
            { 1, (665, 100, 800) },    // Колонка 1: X=665, верхний ряд Y=100, нижний ряд Y=800
            { 2, (965, 100, 800) },    // Колонка 2: X=965, верхний ряд Y=100, нижний ряд Y=800
            { 3, (1265, 100, 800) },   // Колонка 3: X=1265, верхний ряд Y=100, нижний ряд Y=800
            { 4, (665, 100, 800) },    // Колонка 4: X=665, верхний ряд Y=100, нижний ряд Y=800
            { 5, (965, 100, 800) },    // Колонка 5: X=965, верхний ряд Y=100, нижний ряд Y=800
            { 6, (1265, 100, 800) }    // Колонка 6: X=1265, верхний ряд Y=100, нижний ряд Y=800
        };

        public event Action? OnUpdate;

        public SimulationManager()
        {
            // Initialize tanks
            FuelTanks.Add(new FuelTank("АИ-92", 50000));
            FuelTanks.Add(new FuelTank("АИ-95", 50000));
            FuelTanks.Add(new FuelTank("АИ-98", 50000));
            FuelTanks.Add(new FuelTank("ДТ", 50000));

            // Initialize pumps
            Pumps.Add(new Pump(1));
            Pumps.Add(new Pump(2));
            Pumps.Add(new Pump(3));
            Pumps.Add(new Pump(4));
            Pumps.Add(new Pump(5));
            Pumps.Add(new Pump(6));

            SimulationTimer = new System.Timers.Timer(1000); // 1 second
            SimulationTimer.Elapsed += (s, e) => UpdateSimulation();
        }

        public void Start()
        {
            IsRunning = true;
            SimulationTimer.Start();
        }

        public void Stop()
        {
            IsRunning = false;
            SimulationTimer.Stop();
        }

        private void UpdateSimulation()
        {
            SimulationTime++;

            // Update repair progress
            foreach (var pump in Pumps)
            {
                if (pump.RepairProgress > 0)
                {
                    pump.RepairProgress--;
                    if (pump.RepairProgress == 0)
                    {
                        // Repair complete or next step
                        pump.RepairStatus = ""; // or next status
                        pump.Status = "Free";
                        // Reset pistol statuses
                        foreach (var pistol in pump.Pistols)
                        {
                            var currentCar = pistol.CurrentCar;
                            var hadCar = currentCar != null;
                            
                            pistol.Status = "Free";
                            pistol.FaultType = "";
                            pistol.IsBlinking = false;
                            pistol.FlowRate = 0;
                            pistol.Sensors["Pressure"] = 3;
                            pistol.Sensors["Temperature"] = 20;
                            pistol.Sensors["Leak"] = 0;
                            pistol.Sensors["Voltage"] = 220;
                            
                            if (hadCar && currentCar!.IsArrived)
                            {
                                pistol.Status = "Busy";
                                pistol.CurrentCar = currentCar;
                            }
                            else if (hadCar)
                            {
                                pistol.Status = "Assigned";
                                pistol.CurrentCar = currentCar;
                            }
                        }
                        if (pump.PreviousRepairStatus == "ElectricalFailure")
                        {
                            Logs.Add($"Электросбой устранён на колонке {pump.Id}");
                        }
                        else
                        {
                            Logs.Add($"Ремонт колонки {pump.Id} завершен");
                        }
                        pump.PreviousRepairStatus = "";
                    }
                }
            }

            // Simulate car arrival - only if there is a free pump with suitable fuel
            if (Random.NextDouble() < 0.15) // 15% chance per second
            {
                var fuelTypes = new[] { "АИ-92", "АИ-95", "ДТ", "АИ-98" };
                var fuelType = fuelTypes[Random.Next(fuelTypes.Length)];
                var tank = FuelTanks.First(t => t.Type == fuelType);
                if (tank.CurrentLevel > 0)
                {
                    // Check if there is a free pump with suitable pistol
                    var suitablePumps = Pumps.Where(p => p.Pistols.All(pistol => pistol.Status == "Free" && pistol.CurrentCar == null) &&
                                                         p.Pistols.Any(pistol => pistol.FuelType == fuelType)).ToList();
                    if (suitablePumps.Any())
                    {
                        // Create car and assign immediately
                        var car = new Car(fuelType, Random.Next(10, 31));
                        var pump = suitablePumps[Random.Next(suitablePumps.Count)];
                        var pistol = pump.Pistols.First(p => p.Status == "Free" && p.FuelType == fuelType && p.CurrentCar == null);
                        
                        car.IsAssigned = true;
                        car.PumpId = pump.Id;
                        car.CurrentPistol = pistol;
                        car.IsAnimating = true;
                        
                        // Set target position
                        var (centerX, topY, bottomY) = pumpPositions[pump.Id];
                        car.TargetX = centerX;
                        car.TargetY = pump.Id <= 3 ? topY : bottomY;
                        
                        // Initial position - from left
                        car.X = -100;
                        car.Y = car.TargetY;
                        
                        pistol.CurrentCar = car;
                        pistol.Status = "Assigned";
                        PumpingCars.Add(car);
                    }
                }
            }

            // No more assignment from waiting cars, since cars are assigned immediately

            // Начать заправку для прибывших машин
            foreach (var pump in Pumps)
            {
                foreach (var pistol in pump.Pistols.Where(p => p.Status == "Assigned" && p.CurrentCar != null && p.CurrentCar.IsArrived))
                {
                    pistol.Status = "Busy";
                    // FlowRate will be set in the update loop based on tank level
                }
            }

            // Обновить время для машин у колонок (даже если не заправляются)
            foreach (var pump in Pumps)
            {
                foreach (var pistol in pump.Pistols.Where(p => p.CurrentCar != null))
                {
                    pistol.CurrentCar!.TimeAtPump++;
                }
            }

            // Update pumps and tanks
            foreach (var pump in Pumps)
            {
                foreach (var pistol in pump.Pistols.Where(p => p.Status == "Busy"))
                {
                    if (pistol.CurrentCar == null) continue; // Skip if no car assigned
                    var tank = FuelTanks.First(t => t.Type == pistol.CurrentCar.FuelType);
                    double normalFlow = (5 + Random.NextDouble() * 5) / 6; // 0.833-1.666 l/s (уменьшено в 2 раза для увеличения длительности заправки)
                    double lowFlow = (1 + Random.NextDouble() * 1) / 6; // 0.166-0.333 l/s (уменьшено в 2 раза)
                    pistol.FlowRate = tank.IsLowLevel() ? lowFlow : normalFlow;
                    double flow = pistol.FlowRate;
                    tank.CurrentLevel -= flow;
                    pistol.CurrentCar.FilledVolume += flow;
                    pistol.CurrentCar.TimeAtPump++;

                    // Update pressure
                    double normalPressure = 2 + Random.NextDouble() * 2; // 2-4 bar
                    double lowPressure = 1 + Random.NextDouble() * 0.5; // 1-1.5 bar
                    pistol.Sensors["Pressure"] = tank.IsLowLevel() ? lowPressure : normalPressure;

                    // Если машина заправилась, кончилось топливо, или машина долго стоит (3 минуты)
                    if (pistol.CurrentCar.IsFilled() || tank.CurrentLevel <= 0 || pistol.CurrentCar.TimeAtPump > 180)
                    {
                        // Установить время перед уездом (машина останется видимой 3 секунды после заправки)
                        pistol.CurrentCar.TimeUntilDeparture = 3;
                        pistol.Status = "Free";
                        pistol.FlowRate = 0;
                        pistol.CurrentCar = null;
                    }
                }
            }

            // Check for car departure for all pumps with cars (including fault pumps)
            foreach (var pump in Pumps)
            {
                foreach (var pistol in pump.Pistols.Where(p => p.CurrentCar != null))
                {
                    var tank = FuelTanks.First(t => t.Type == pistol.CurrentCar!.FuelType);
                    if (pistol.CurrentCar!.IsFilled() || tank.CurrentLevel <= 0 || pistol.CurrentCar!.TimeAtPump > 180)
                    {
                        if (pistol.CurrentCar!.TimeUntilDeparture == 0) // Only set if not already set
                        {
                            pistol.CurrentCar!.TimeUntilDeparture = 3;
                            pistol.Status = "Free";
                            pistol.FlowRate = 0;
                            pistol.CurrentCar = null;
                        }
                    }
                }
            }

            // Обновить очередь уезда машин
            var carsToDepart = PumpingCars.Where(c => c.TimeUntilDeparture > 0 && !c.IsAnimating).ToList();
            foreach (var car in carsToDepart)
            {
                car.TimeUntilDeparture--;
                if (car.TimeUntilDeparture <= 0)
                {
                    PumpingCars.Remove(car);
                }
            }

            // Update sensors
            foreach (var tank in FuelTanks)
            {
                tank.Pressure = 3 + Random.NextDouble() * 0.5 - 0.25;
                tank.Temperature = 20 + Random.NextDouble() * 10;
                if (tank.GetLevelPercentage() < 20) tank.Status = "Low";
                else if (tank.GetLevelPercentage() > 100) tank.Status = "Overflow";
                else tank.Status = "Normal";
            }

            // Update pump sensors (now per pistol)
            foreach (var pump in Pumps)
            {
                // Determine voltage amplitude for this pump
                if (pump.RepairStatus == "ElectricalFailure")
                {
                    double timeSinceFailure = SimulationTime - pump.FailureTime;
                    double tau = 2.0; // decay time in seconds
                    currentAmplitude = 311 * Math.Exp(-timeSinceFailure / tau);
                    if (currentAmplitude < 1) currentAmplitude = 0;
                }
                else
                {
                    currentAmplitude = 311;
                }

                foreach (var pistol in pump.Pistols)
                {
                    var tank = FuelTanks.First(t => t.Type == pistol.FuelType);
                    // Set temperature only if not in pump failure
                    if (!(pistol.Status == "Авария" && pistol.FaultType == "PumpFailure"))
                    {
                        pistol.Sensors["Temperature"] = tank.Temperature;
                    }

                    // Pressure already updated in the busy loop if busy, else set idle
                    if (pistol.Status != "Busy")
                    {
                        pistol.Sensors["Pressure"] = 2.5 + (Random.NextDouble() - 0.5) * 1.0; // 2-3 bar idle
                    }

                    // Handle pump failure sensors
                    if (pistol.Status == "Авария" && pistol.FaultType == "PumpFailure")
                    {
                        // Расход: обнуляется
                        pistol.FlowRate = 0;

                        // Давление: скачет 0–5 бар с шумом ±1 бар
                        pistol.Sensors["Pressure"] = Math.Max(0, 2.5 + (Random.NextDouble() - 0.5) * 3 + (Random.NextDouble() - 0.5) * 1);

                        // Температура: растёт до 35–50 °C, затем плавает от 47 до 52 реже
                        if (pistol.Sensors["Temperature"] < 50)
                        {
                            pistol.Sensors["Temperature"] = Math.Min(50, pistol.Sensors["Temperature"] + 1.5 + Random.NextDouble() * 1);
                        }
                        else if (Random.NextDouble() < 0.3) // 30% chance to fluctuate
                        {
                            pistol.Sensors["Temperature"] = 50 + (Random.NextDouble() - 0.5) * 2; // fluctuate 49-51 °C
                        }

                        // Утечки: растёт до 20–50 ppm, затем плавает от 47 до 52
                        if (pistol.Sensors["Leak"] < 50)
                        {
                            pistol.Sensors["Leak"] = Math.Min(50, pistol.Sensors["Leak"] + Random.NextDouble() * 5 + (Random.NextDouble() - 0.5) * 4);
                        }
                        else
                        {
                            pistol.Sensors["Leak"] = 50 + (Random.NextDouble() - 0.5) * 2; // fluctuate 48-52 ppm
                        }
                    }
                    else
                    {
                        // Normal leak level
                        pistol.Sensors["Leak"] = 0;
                    }

                    // Set voltage for all pistols on this pump
                    pistol.Sensors["Voltage"] = currentAmplitude * Math.Sin(2 * Math.PI * SimulationTime / 10.0);
                }

                // Update aggregate pump status
                if (pump.Pistols.Any(p => p.Status == "Авария"))
                    pump.Status = "Авария";
                else if (pump.Pistols.Any(p => p.Status == "Busy"))
                    pump.Status = "Busy";
                else
                    pump.Status = "Free";
            }

            OnUpdate?.Invoke();
        }

        public void RefuelTank(string type)
        {
            var tank = FuelTanks.First(t => t.Type == type);
            double refill = tank.Capacity * 0.5; // 50% of tank capacity
            tank.CurrentLevel = Math.Min(tank.Capacity, tank.CurrentLevel + refill);

            // Reset emergencies for all pistols of this type
            foreach (var pump in Pumps)
            {
                foreach (var pistol in pump.Pistols.Where(p => p.FuelType == type && p.Status == "Авария"))
                {
                    pistol.Status = pistol.CurrentCar == null ? "Free" : (pistol.CurrentCar.IsArrived ? "Busy" : "Assigned");
                    pistol.FaultType = "";
                    pistol.IsBlinking = false;
                    pistol.FlowRate = 0;
                    Logs.Add($"Авария на колонке {pump.Id}, пистолет {pistol.FuelType} сброшена после пополнения {type}");
                }
            }
        }

        public void ConnectTanker()
        {
            Tanker.IsConnected = true;
        }

        public void RepairPump(int pumpId)
        {
            var pump = Pumps.FirstOrDefault(p => p.Id == pumpId);
            if (pump != null)
            {
                foreach (var pistol in pump.Pistols.Where(p => p.Status == "Авария"))
                {
                    pistol.Status = pistol.CurrentCar == null ? "Free" : (pistol.CurrentCar.IsArrived ? "Busy" : "Assigned");
                    pistol.FaultType = "";
                    pistol.IsBlinking = false;
                    pistol.FlowRate = 0;
                    Logs.Add($"Колонка {pump.Id}, пистолет {pistol.FuelType} отремонтирован");
                }
            }
        }

        // New methods for low fuel fault repair
        public string DiagnosePump(int pumpId)
        {
            var pump = Pumps.FirstOrDefault(p => p.Id == pumpId);
            if (pump == null) return "Pump not found";
            var pistol = pump.Pistols.FirstOrDefault(p => p.Status == "Авария");
            if (pistol == null) return "No emergency detected";

            var tank = FuelTanks.First(t => t.Type == pistol.FuelType);
            return $"Авария: уровень {tank.GetLevelPercentage():F1}%, давление {pistol.Sensors["Pressure"]:F1} бар, температура {pistol.Sensors["Temperature"]:F1}°C";
        }

        public void ConnectTankerForRepair()
        {
            Tanker.IsConnected = true;
        }

        public void StartRefueling(string type)
        {
            RefuelTank(type);
        }

        public bool CheckLevel(string type)
        {
            var tank = FuelTanks.First(t => t.Type == type);
            return tank.GetLevelPercentage() > 20;
        }

        public void UnlockPump(int pumpId)
        {
            var pump = Pumps.FirstOrDefault(p => p.Id == pumpId);
            if (pump != null)
            {
                foreach (var pistol in pump.Pistols.Where(p => p.Status == "Авария"))
                {
                    pistol.Status = pistol.CurrentCar == null ? "Free" : (pistol.CurrentCar.IsArrived ? "Busy" : "Assigned");
                    pistol.FaultType = "";
                    pistol.IsBlinking = false;
                    pistol.FlowRate = 0;
                    Logs.Add($"Колонка {pump.Id}, пистолет {pistol.FuelType} разблокирован");
                }
            }
        }

        // Method to simulate pump failure (clog/electrical failure)
        public void SimulatePumpFailure(int pumpId, string fuelType)
        {
            var pump = Pumps.FirstOrDefault(p => p.Id == pumpId);
            if (pump != null)
            {
                var pistol = pump.Pistols.FirstOrDefault(p => p.FuelType == fuelType);
                if (pistol != null)
                {
                    if (pistol.Status == "Авария" && pistol.FaultType == "PumpFailure")
                    {
                        Logs.Add($"Сбой пистолета {fuelType} на колонке {pump.Id} уже активен");
                        return;
                    }

                    pistol.Status = "Авария";
                    pistol.FaultType = "PumpFailure";
                    pistol.IsBlinking = true;
                    pistol.FlowRate = 0;
                    // Initialize sensors with noise
                    pistol.Sensors["Leak"] = 20 + (Random.NextDouble() - 0.5) * 4; // 18-22 ppm with +-2ppm noise
                    pistol.Sensors["Temperature"] = 35; // Start at 35°C for gradual increase
                    Logs.Add($"Сбой колонки {pump.Id}, пистолет {fuelType}: засор/электросбой");
                }
            }
        }

        // Method to simulate electrical failure on entire pump
        public void SimulateElectricalFailure(int pumpId)
        {
            var pump = Pumps.FirstOrDefault(p => p.Id == pumpId);
            if (pump != null && pump.Status != "Авария")
            {
                foreach (var pistol in pump.Pistols)
                {
                    pistol.Status = "Авария";
                    pistol.FaultType = "ElectricalFailure";
                    pistol.IsBlinking = true;
                    pistol.FlowRate = 0;
                    // Initialize sensors
                    pistol.Sensors["Voltage"] = 311; // Start at peak
                    pistol.Sensors["Leak"] = 20 + Random.NextDouble() * 10; // 20-30 ppm
                    pistol.Sensors["Temperature"] = 20; // Start normal, will rise
                }
                pump.Status = "Авария";
                pump.RepairStatus = "ElectricalFailure";
                pump.RepairProgress = 0; // For decay
                pump.FailureTime = SimulationTime;
                Logs.Add($"Электросбой на колонке {pump.Id}: сбой питания/контроллера");
            }
        }

        // Method to power off pump for repair
        public void PowerOffPump(int pumpId)
        {
            var pump = Pumps.FirstOrDefault(p => p.Id == pumpId);
            if (pump != null)
            {
                pump.RepairStatus = "PowerOff";
                pump.RepairProgress = -1; // No timer, stays until PowerOn
                // Block fueling
                foreach (var pistol in pump.Pistols)
                {
                    pistol.FlowRate = 0;
                }
                Logs.Add($"Отключение питания колонки {pumpId}");
            }
        }

        public void PowerOnPump(int pumpId)
        {
            var pump = Pumps.FirstOrDefault(p => p.Id == pumpId);
            if (pump != null)
            {
                pump.RepairStatus = ""; // Reset to normal
                pump.RepairProgress = 0;
                Logs.Add($"Включение питания колонки {pumpId}");
                Logs.Add($"Сбой устранён на колонке {pumpId}");
            }
        }

        public void ResetController(int pumpId)
        {
            var pump = Pumps.FirstOrDefault(p => p.Id == pumpId);
            if (pump != null)
            {
                pump.PreviousRepairStatus = pump.RepairStatus;
                pump.RepairStatus = "Reset";
                pump.RepairProgress = 10; // 10 seconds for reset
                Logs.Add($"Сброс контроллера колонки {pumpId}");
            }
        }

        // Method to repair pistol failure
        public void RepairPistolFailure(int pumpId, string fuelType)
        {
            var pump = Pumps.FirstOrDefault(p => p.Id == pumpId);
            if (pump != null)
            {
                var pistol = pump.Pistols.FirstOrDefault(p => p.FuelType == fuelType);
                if (pistol != null && pistol.Status == "Авария" && pistol.FaultType == "PumpFailure")
                {
                    pistol.Status = pistol.CurrentCar == null ? "Free" : (pistol.CurrentCar.IsArrived ? "Busy" : "Assigned");
                    pistol.FaultType = "";
                    pistol.IsBlinking = false;
                    pistol.FlowRate = 0;
                    // Reset sensors to normal values
                    pistol.Sensors["Pressure"] = 3; // bar
                    pistol.Sensors["Temperature"] = 20; // °C
                    pistol.Sensors["Leak"] = 0; // ppm
                    pistol.Sensors["Voltage"] = 220; // V
                    Logs.Add($"Сбой пистолета {fuelType} на колонке {pump.Id} устранён");
                }
            }
        }

        // Method to drain tank to 5% level for testing low fuel fault
        public void DrainToLowLevel(string type)
        {
            var tank = FuelTanks.First(t => t.Type == type);
            tank.CurrentLevel = tank.Capacity * 0.05; // 5% of capacity
        }
    }
}