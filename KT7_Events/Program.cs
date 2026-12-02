using System;
using System.Collections.Generic;

namespace KT7
{
    // 1. Делегат для события изменения температуры
    public delegate void TemperatureChangedHandler(int oldTemp, int newTemp);

    // 2. Класс контроллера температуры (Издатель / Publisher)
    public class TemperatureController
    {
        private int _temperature;
        
        // Событие, на которое будут подписываться
        public event TemperatureChangedHandler? TemperatureChanged;

        public TemperatureController(int initialTemperature)
        {
            _temperature = initialTemperature;
        }

        public void SetTemperature(int value)
        {
            // Если температура реально изменилась, вызываем событие
            if (_temperature != value)
            {
                int oldTemp = _temperature;
                _temperature = value;
                
                // Вызываем событие (если есть подписчики)
                TemperatureChanged?.Invoke(oldTemp, _temperature);
            }
        }
    }

    // 3. Класс Кондиционера (Подписчик)
    public class AirConditioner
    {
        // Внутреннее состояние, чтобы не повторять сообщения
        private enum ACState { Cooling, Comfort, Heating }
        private ACState _currentState;

        public AirConditioner(TemperatureController controller)
        {
            // Инициализируем начальное состояние "по умолчанию", чтобы при первом изменении сработало
            _currentState = (ACState)(-1); 
            
            // Подписываемся на событие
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

            // Если состояние изменилось (например, было Heating, стало Comfort), выводим сообщение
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

    // 4. Класс Окна (Подписчик)
    public class Window
    {
        private bool _isOpen;

        public Window(TemperatureController controller)
        {
            _isOpen = false; // По умолчанию окно закрыто
            controller.TemperatureChanged += OnTemperatureChanged;
        }

        public void OnTemperatureChanged(int oldTemp, int newTemp)
        {
            // Логика: если >35, окно открыто, иначе закрыто
            bool shouldBeOpen = newTemp > 35;

            // Реагируем только если состояние окна должно измениться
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

    // 5. Класс Логгера (Подписчик)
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

    // ==========================================
    // ТЕСТОВАЯ ПРОГРАММА
    // ==========================================
    class Program
    {
        static void Main()
        {
            Console.WriteLine("--- Инициализация системы ---");
            // Создаем контроллер со стартовой температурой 20
            TemperatureController controller = new TemperatureController(20);

            // Создаем подписчиков и передаем им контроллер
            AirConditioner ac = new AirConditioner(controller);
            Window window = new Window(controller);
            Logger logger = new Logger(controller);
            Console.WriteLine("------------------------------\n");

            Console.WriteLine("Изменяем температуру на 26 (Жарко):");
            controller.SetTemperature(26); 
            // Ожидаем: Кондиционер вкл, Логгер пишет
            Console.WriteLine();

            Console.WriteLine("Изменяем температуру на 28 (Все еще жарко, в одном диапазоне):");
            controller.SetTemperature(28); 
            // Ожидаем: Только Логгер пишет (Кондиционер и Окно молчат)
            Console.WriteLine();

            Console.WriteLine("Изменяем температуру на 37 (Очень жарко):");
            controller.SetTemperature(37); 
            // Ожидаем: Окно открывается, Логгер пишет
            Console.WriteLine();

            Console.WriteLine("Изменяем температуру на 20 (Комфорт):");
            controller.SetTemperature(20); 
            // Ожидаем: Кондиционер выключается (комфорт), Окно закрывается, Логгер пишет
            Console.WriteLine();

            Console.WriteLine("Изменяем температуру на 20 (Без изменений):");
            controller.SetTemperature(20); 
            // Ожидаем: ТИШИНА (событие не вызывает, так как температура не изменилась)
        }
    }
}