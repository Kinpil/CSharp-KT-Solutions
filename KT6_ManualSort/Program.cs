using System;
using System.Collections.Generic;

namespace KT6
{
    public static class ManualSorter
    {
        public static IEnumerable<T> Order<T>(IEnumerable<T> source, Func<T, T, int> comparer)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (comparer == null) throw new ArgumentNullException(nameof(comparer));

            // Копируем элементы в список для хранения результата
            List<T> result = new List<T>();

            // Ручной перебор без foreach
            IEnumerator<T> enumerator = source.GetEnumerator();
            
            try
            {
                while (enumerator.MoveNext())
                {
                    result.Add(enumerator.Current);
                }
            }
            finally
            {
                enumerator.Dispose(); 
            }

            // Сортировка выбором (Selection Sort)
            int n = result.Count;
            for (int i = 0; i < n - 1; i++)
            {
                int minIndex = i;
                for (int j = i + 1; j < n; j++)
                {
                    // Если текущий элемент меньше минимального, запоминаем его индекс
                    if (comparer(result[j], result[minIndex]) < 0)
                    {
                        minIndex = j;
                    }
                }

                if (minIndex != i)
                {
                    T temp = result[i];
                    result[i] = result[minIndex];
                    result[minIndex] = temp;
                }
            }

            return result;
        }
    }

    class Program
    {
        static void Main()
        {
            int[] numbers = { 5, 2, 8, 1, 9, 3 };
            
            Console.WriteLine("Исходный массив: 5 2 8 1 9 3");

            IEnumerable<int> sortedNumbers = ManualSorter.Order(numbers, (a, b) => a.CompareTo(b));

            Console.Write("Отсортированный: ");
            foreach (var num in sortedNumbers)
            {
                Console.Write(num + " ");
            }
            Console.WriteLine();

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