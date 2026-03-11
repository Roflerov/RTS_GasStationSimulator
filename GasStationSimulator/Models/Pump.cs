using System;

namespace GasStationSimulator.Models
{
    public class Pump
    {
        public int Id { get; set; }
        public List<Pistol> Pistols { get; set; } = new List<Pistol>();
        public string Status { get; set; } // "Free", "Busy", "Авария" - aggregate from pistols
        public Car? CurrentCar { get; set; } // maybe not needed
        public string RepairStatus { get; set; } = ""; // "PowerOff", "Resetting", "Testing", "PowerOn", "ElectricalFailure"
        public string PreviousRepairStatus { get; set; } = ""; // to track what was before reset
        public int RepairProgress { get; set; } = 0; // seconds remaining for current step
        public bool AutoRepair { get; set; } = false; // if auto-repair is active
        public int FailureTime { get; set; } = 0; // time when failure started

        public Pump(int id)
        {
            Id = id;
            Status = "Free";
            // Initialize 4 pistols
            Pistols.Add(new Pistol("АИ-92"));
            Pistols.Add(new Pistol("АИ-95"));
            Pistols.Add(new Pistol("ДТ"));
            Pistols.Add(new Pistol("АИ-98"));
        }
    }
}