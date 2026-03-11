using System.Collections.Generic;

namespace GasStationSimulator.Models
{
    public class Pistol
    {
        public string FuelType { get; set; }
        public string Status { get; set; } // "Free", "Busy", "Авария"
        public double FlowRate { get; set; } // l/s
        public Car? CurrentCar { get; set; }
        public Dictionary<string, double> Sensors { get; set; } = new Dictionary<string, double>();
        public bool IsBlinking { get; set; } = false;
        public string FaultType { get; set; } = ""; // Тип аварии: "", "LowFuel", "PumpFailure", "ElectricalFailure"

        public Pistol(string fuelType)
        {
            FuelType = fuelType;
            Status = "Free";
            FlowRate = 0;
            // Initialize sensors
            Sensors["Pressure"] = 3; // bar
            Sensors["Temperature"] = 20; // °C
            Sensors["Leak"] = 0; // ppm
            Sensors["Voltage"] = 220; // V
        }
    }
}