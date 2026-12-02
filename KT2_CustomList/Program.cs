using System;

namespace KT2
{
    public class CustomList<T>
    {
        private T[] _items;
        private int _size;
        private const int DefaultCapacity = 4;

        public CustomList()
        {
            _items = new T[DefaultCapacity];
            _size = 0;
        }

        // В задании именно метод Count(), а не свойство
        public int Count()
        {
            return _size;
        }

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

        public void Add(T element)
        {
            if (_size == _items.Length)
            {
                Resize();
            }
            _items[_size] = element;
            _size++;
        }

        private void Resize()
        {
            int newCapacity = _items.Length == 0 ? DefaultCapacity : _items.Length * 2;
            T[] newArray = new T[newCapacity];
            Array.Copy(_items, newArray, _size);
            _items = newArray;
        }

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

        public void RemoveAt(int index)
        {
            if (index < 0 || index >= _size)
                throw new IndexOutOfRangeException("Индекс вне диапазона.");

            // сдвигаем элементы влево
            for (int i = index; i < _size - 1; i++)
            {
                _items[i] = _items[i + 1];
            }

            _size--;
            _items[_size] = default; // затираем последний элемент
        }

        public int IndexOf(T element)
        {
            for (int i = 0; i < _size; i++)
            {
                if (object.Equals(_items[i], element))
                {
                    return i;
                }
            }
            return -1;
        }

        public int LastIndexOf(T element)
        {
            for (int i = _size - 1; i >= 0; i--)
            {
                if (object.Equals(_items[i], element))
                {
                    return i;
                }
            }
            return -1;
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

            Console.WriteLine($"Количество элементов: {list.Count()}");
            Console.WriteLine($"Индекс первого 'Банан': {list.IndexOf("Банан")}");
            Console.WriteLine($"Индекс последнего 'Банан': {list.LastIndexOf("Банан")}");
            
            list.RemoveAt(0); 
            Console.WriteLine($"После удаления по индексу, элемент 0: {list[0]}");
            
            list.Remove("Апельсин"); 
            Console.WriteLine($"Новое количество: {list.Count()}");
        }
    }
}