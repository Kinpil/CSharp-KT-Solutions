using System;
using System.Linq;
using System.Reflection;

namespace KT9
{
    // Тестовый класс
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
                throw new ArgumentNullException(nameof(obj));

            Type type = obj.GetType();
            PropertyInfo[] properties = type.GetProperties();

            // отсеиваем свойства, которые нельзя прочитать или требующие параметров (индексаторы)
            var serializedParts = properties
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
                .Select(p => $"{p.Name}: {p.GetValue(obj)}");

            return string.Join(", ", serializedParts);
        }
    }

    class Program
    {
        static void Main()
        {
            UserProfile user = new UserProfile();
            string result = SimpleSerializer.SimpleSerialize(user);

            Console.WriteLine("Результат сериализации:");
            Console.WriteLine(result);

            // Проверка на стандартном типе
            DateTime now = new DateTime(2024, 5, 20, 15, 30, 0);
            Console.WriteLine("\nСериализация DateTime:");
            Console.WriteLine(SimpleSerializer.SimpleSerialize(now));
        }
    }
}