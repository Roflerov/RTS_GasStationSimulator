using System;

namespace GasStationSimulator.Models
{
    public class Car
    {
        public string FuelType { get; set; }
        public double RequiredVolume { get; set; } // liters
        public double FilledVolume { get; set; } // liters
        public int PumpId { get; set; } = -1; // Номер насоса/колонки (-1 если не назначена)
        public double X { get; set; } = 0; // Позиция по X на Canvas
        public double Y { get; set; } = 0; // Позиция по Y на Canvas
        public double TargetX { get; set; } = 0; // Целевая позиция по X
        public double TargetY { get; set; } = 0; // Целевая позиция по Y
        public bool IsAssigned { get; set; } = false; // Назначена ли машина к колонке
        public bool IsAnimating { get; set; } = false; // Идёт ли анимация подъезда
        public bool IsArrived { get; set; } = false; // Прибыла ли машина к колонке
        public int TimeAtPump { get; set; } = 0; // Время у колонки в секундах
        public int TimeUntilDeparture { get; set; } = 0; // Время в секундах до уезда машины (0 = уезжает сразу)

        public Pistol? CurrentPistol { get; set; }

        public Car(string fuelType, double requiredVolume)
        {
            FuelType = fuelType;
            RequiredVolume = requiredVolume;
            FilledVolume = 0;
        }

        public bool IsFilled() => FilledVolume >= RequiredVolume;
    }
}