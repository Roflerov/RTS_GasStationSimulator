using System;

namespace GasStationSimulator.Models
{
    public class FuelTank
    {
        public string Type { get; set; } // e.g., "АИ-92"
        public double Capacity { get; set; } // liters
        public double CurrentLevel { get; set; } // liters
        public double Pressure { get; set; } // bar
        public double Temperature { get; set; } // °C
        public string Status { get; set; } // "Normal", "Low", "Overflow"

        public FuelTank(string type, double capacity)
        {
            Type = type;
            Capacity = capacity;
            CurrentLevel = capacity * 0.5; // start at 50%
            Pressure = 3.0;
            Temperature = 20.0;
            Status = "Normal";
        }

        public double GetLevelPercentage() => (CurrentLevel / Capacity) * 100;

        public bool IsLowLevel() => GetLevelPercentage() < 10;
    }
}