using System;
using System.Collections.Generic;

namespace KT6
{
    public static class ManualSorter
    {
        // Функция Order принимает коллекцию и функцию-компаратор
        public static IEnumerable<T> Order<T>(IEnumerable<T> source, Func<T, T, int> comparer)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (comparer == null) throw new ArgumentNullException(nameof(comparer));

            // 1. Создаем результирующий набор (коллекцию использовать можно ТОЛЬКО для этого)
            List<T> result = new List<T>();

            // 2. Получаем итератор вручную (без foreach)
            IEnumerator<T> enumerator = source.GetEnumerator();
            
            try
            {
                // 3. Перебираем элементы через MoveNext и Current
                while (enumerator.MoveNext())
                {
                    result.Add(enumerator.Current);
                }
            }
            finally
            {
                // Обязательно освобождаем ресурсы после перебора
                enumerator.Dispose(); 
            }

            // 4. Сортируем вручную (Сортировка выбором / Selection Sort)
            int n = result.Count;
            for (int i = 0; i < n - 1; i++)
            {
                int minIndex = i;
                for (int j = i + 1; j < n; j++)
                {
                    // Используем переданный делегат для сравнения
                    // Если comparer возвращает < 0, значит result[j] меньше result[minIndex]
                    if (comparer(result[j], result[minIndex]) < 0)
                    {
                        minIndex = j;
                    }
                }

                // Если нашли элемент меньше, меняем их местами
                if (minIndex != i)
                {
                    T temp = result[i];
                    result[i] = result[minIndex];
                    result[minIndex] = temp;
                }
            }

            // Возвращаем отсортированный набор
            return result;
        }
    }

    // ==========================================
    // ТЕСТОВАЯ ПРОГРАММА
    // ==========================================
    class Program
    {
        static void Main()
        {
            // Создаем тестовый массив (он реализует IEnumerable)
            int[] numbers = { 5, 2, 8, 1, 9, 3 };
            
            Console.WriteLine("Исходный массив: 5 2 8 1 9 3");

            // Передаем функцию сравнения: (a, b) => a.CompareTo(b) означает сортировку по возрастанию
            IEnumerable<int> sortedNumbers = ManualSorter.Order(numbers, (a, b) => a.CompareTo(b));

            Console.Write("Отсортированный: ");
            
            // Для проверки результата здесь МОЖНО использовать foreach (ограничение действовало только внутри функции Order)
            foreach (var num in sortedNumbers)
            {
                Console.Write(num + " ");
            }
            Console.WriteLine();

            // Тест со строками
            string[] words = { "Яблоко", "Банан", "Апельсин" };
            Console.WriteLine("\nИсходные слова: Яблоко Банан Апельсин");
            
            IEnumerable<string> sortedWords = ManualSorter.Order(words, (a, b) => string.Compare(a, b));
            
            Console.Write("Отсортированные: ");
            foreach (var word in sortedWords)
            {
                Console.Write(word + " ");
            }
            Console.WriteLine();
        }
    }
}