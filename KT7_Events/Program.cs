using System;
using System.Collections.Generic;

namespace KT7
{
    public delegate void TemperatureChangedHandler(int oldTemp, int newTemp);

    public class TemperatureController
    {
        private int _temperature;
        
        public event TemperatureChangedHandler? TemperatureChanged;

        public TemperatureController(int initialTemperature)
        {
            _temperature = initialTemperature;
        }

        public void SetTemperature(int value)
        {
            if (_temperature != value)
            {
                int oldTemp = _temperature;
                _temperature = value;
                
                TemperatureChanged?.Invoke(oldTemp, _temperature);
            }
        }
    }

    public class AirConditioner
    {
        private enum ACState { Cooling, Comfort, Heating }
        private ACState _currentState;

        public AirConditioner(TemperatureController controller)
        {
            // ставим несуществующее состояние, чтобы при первом вызове точно сработало
            _currentState = (ACState)(-1); 
            
            controller.TemperatureChanged += OnTemperatureChanged;
        }

        public void OnTemperatureChanged(int oldTemp, int newTemp)
        {
            ACState newState;
            
            if (newTemp > 25)
                newState = ACState.Cooling;
            else if (newTemp < 15)
                newState = ACState.Heating;
            else
                newState = ACState.Comfort;

            if (newState != _currentState)
            {
                _currentState = newState;
                switch (_currentState)
                {
                    case ACState.Cooling:
                        Console.WriteLine("[Кондиционер] Включен (на улице жарко)");
                        break;
                    case ACState.Comfort:
                        Console.WriteLine("[Кондиционер] Комфортная температура, ничего не делаю");
                        break;
                    case ACState.Heating:
                        Console.WriteLine("[Кондиционер] Обогреватель включен");
                        break;
                }
            }
        }
    }

    public class Window
    {
        private bool _isOpen;

        public Window(TemperatureController controller)
        {
            _isOpen = false;
            controller.TemperatureChanged += OnTemperatureChanged;
        }

        public void OnTemperatureChanged(int oldTemp, int newTemp)
        {
            bool shouldBeOpen = newTemp > 35;

            if (shouldBeOpen != _isOpen)
            {
                _isOpen = shouldBeOpen;
                if (_isOpen)
                    Console.WriteLine("[Окно] Открыто (слишком жарко)");
                else
                    Console.WriteLine("[Окно] Закрыто (нормальная температура)");
            }
        }
    }

    public class Logger
    {
        public List<string> logs = new List<string>();

        public Logger(TemperatureController controller)
        {
            controller.TemperatureChanged += OnTemperatureChanged;
        }

        public void OnTemperatureChanged(int oldTemp, int newTemp)
        {
            string logEntry = $"Температура изменилась: {oldTemp}°C -> {newTemp}°C";
            logs.Add(logEntry);
            Console.WriteLine($"[Логгер] Записано: {logEntry}");
        }
    }

    class Program
    {
        static void Main()
        {
            TemperatureController controller = new TemperatureController(20);

            AirConditioner ac = new AirConditioner(controller);
            Window window = new Window(controller);
            Logger logger = new Logger(controller);
            Console.WriteLine();

            Console.WriteLine("Температура 26:");
            controller.SetTemperature(26); 
            Console.WriteLine();

            Console.WriteLine("Температура 28 (в том же диапазоне):");
            controller.SetTemperature(28); 
            Console.WriteLine();

            Console.WriteLine("Температура 37:");
            controller.SetTemperature(37); 
            Console.WriteLine();

            Console.WriteLine("Температура 20:");
            controller.SetTemperature(20); 
            Console.WriteLine();

            Console.WriteLine("Температура 20 (без изменений):");
            controller.SetTemperature(20); 
        }
    }
}