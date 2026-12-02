using System;
using System.Linq;
using System.Reflection;

namespace KT9
{
    // Класс-пустышка для тестирования сериализации
    public class UserProfile
    {
        public string Username { get; set; } = "Ivan";
        public int Age { get; set; } = 25;
        public bool IsAdmin { get; set; } = true;
        public decimal Balance { get; set; } = 1500.50m;
    }

    public static class SimpleSerializer
    {
        public static string SimpleSerialize(object obj)
        {
            if (obj == null) 
                throw new ArgumentNullException(nameof(obj), "Объект для сериализации не может быть null.");

            // 1. Получаем тип объекта (например, UserProfile)
            Type type = obj.GetType();

            // 2. Получаем все публичные свойства этого типа
            PropertyInfo[] properties = type.GetProperties();

            // 3. Формируем строку с помощью LINQ (как в прошлом задании)
            // Берем только те свойства, которые можно прочитать (CanRead) и у которых нет параметров (не индексаторы)
            var serializedParts = properties
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
                .Select(p => $"{p.Name}: {p.GetValue(obj)}");

            // 4. Объединяем всё через запятую и пробел
            return string.Join(", ", serializedParts);
        }
    }

    // ==========================================
    // ТЕСТОВАЯ ПРОГРАММА
    // ==========================================
    class Program
    {
        static void Main()
        {
            // Создаем объект нашего класса
            UserProfile user = new UserProfile();

            // Вызываем нашу функцию
            string result = SimpleSerializer.SimpleSerialize(user);

            // Выводим результат
            Console.WriteLine("Результат сериализации:");
            Console.WriteLine(result);

            // Для сравнения: можно передать даже стандартный объект, например DateTime
            DateTime now = new DateTime(2024, 5, 20, 15, 30, 0);
            Console.WriteLine("\nСериализация DateTime:");
            Console.WriteLine(SimpleSerializer.SimpleSerialize(now));
        }
    }
}