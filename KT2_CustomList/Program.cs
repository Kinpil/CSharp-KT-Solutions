using System;

namespace KT2
{
    public class CustomList<T>
    {
        // Внутренний массив для хранения элементов
        private T[] _items;
        // Текущее количество элементов в списке
        private int _size;
        // Вместимость по умолчанию
        private const int DefaultCapacity = 4;

        // Конструктор
        public CustomList()
        {
            _items = new T[DefaultCapacity];
            _size = 0;
        }

        // Свойство для получения количества элементов (в задании просят Count())
        public int Count()
        {
            return _size;
        }

        // Индексатор (позволяет обращаться к элементам как list[0])
        public T this[int index]
        {
            get
            {
                if (index < 0 || index >= _size)
                    throw new IndexOutOfRangeException("Индекс вне диапазона.");
                return _items[index];
            }
            set
            {
                if (index < 0 || index >= _size)
                    throw new IndexOutOfRangeException("Индекс вне диапазона.");
                _items[index] = value;
            }
        }

        // Метод добавления элемента
        public void Add(T element)
        {
            // Если массив заполнен, увеличиваем его размер
            if (_size == _items.Length)
            {
                Resize();
            }
            _items[_size] = element;
            _size++;
        }

        // Вспомогательный метод для увеличения массива
        private void Resize()
        {
            int newCapacity = _items.Length == 0 ? DefaultCapacity : _items.Length * 2;
            T[] newArray = new T[newCapacity];
            // Копируем старые элементы в новый массив
            Array.Copy(_items, newArray, _size);
            _items = newArray;
        }

        // Метод удаления конкретного элемента
        public bool Remove(T element)
        {
            int index = IndexOf(element);
            if (index >= 0)
            {
                RemoveAt(index);
                return true;
            }
            return false;
        }

        // Метод удаления по индексу
        public void RemoveAt(int index)
        {
            if (index < 0 || index >= _size)
                throw new IndexOutOfRangeException("Индекс вне диапазона.");

            // Сдвигаем все элементы после удаленного на одну позицию влево
            for (int i = index; i < _size - 1; i++)
            {
                _items[i] = _items[i + 1];
            }

            _size--;
            _items[_size] = default(T); // Очищаем последнюю ячейку (для сборщика мусора)
        }

        // Поиск индекса первого вхождения элемента
        public int IndexOf(T element)
        {
            for (int i = 0; i < _size; i++)
            {
                if (object.Equals(_items[i], element))
                {
                    return i;
                }
            }
            return -1; // Если не найден
        }

        // Поиск индекса последнего вхождения элемента
        public int LastIndexOf(T element)
        {
            for (int i = _size - 1; i >= 0; i--)
            {
                if (object.Equals(_items[i], element))
                {
                    return i;
                }
            }
            return -1; // Если не найден
        }
    }
}
class Program
{
    static void Main()
    {
        CustomList<string> list = new CustomList<string>();
        list.Add("Яблоко");
        list.Add("Банан");
        list.Add("Апельсин");
        list.Add("Банан");

        Console.WriteLine($"Количество элементов: {list.Count()}"); // 4
        Console.WriteLine($"Индекс первого 'Банан': {list.IndexOf("Банан")}"); // 1
        Console.WriteLine($"Индекс последнего 'Банан': {list.LastIndexOf("Банан")}"); // 3
        
        list.RemoveAt(0); // Удаляем "Яблоко"
        Console.WriteLine($"После удаления по индексу, элемент 0: {list[0]}"); // Банан
        
        list.Remove("Апельсин"); // Удаляем по значению
        Console.WriteLine($"Новое количество: {list.Count()}"); // 2
    }
}