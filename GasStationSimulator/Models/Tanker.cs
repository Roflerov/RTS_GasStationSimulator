using System;

namespace GasStationSimulator.Models
{
    public class Tanker
    {
        public double Capacity { get; set; } // liters
        public double CurrentLevel { get; set; } // liters
        public bool IsConnected { get; set; }

        public Tanker(double capacity)
        {
            Capacity = capacity;
            CurrentLevel = capacity;
            IsConnected = false;
        }
    }
}