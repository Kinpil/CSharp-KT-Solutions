using System;
using System.Collections;
using System.Collections.Generic;

namespace KT4
{
    // ==========================================
    // 1. ОБНОВЛЕННЫЙ CustomList<T>
    // ==========================================
    // Ограничение where T : IComparable<T> означает, что элементы списка 
    // можно сравнивать друг с другом (например, числа или строки).
    public class CustomList<T> : IEnumerable<T> where T : IComparable<T>
    {
        private T[] _items;
        private int _size;
        private const int DefaultCapacity = 4;

        public CustomList()
        {
            _items = new T[DefaultCapacity];
            _size = 0;
        }

        public int Count() => _size;

        public T this[int index]
        {
            get
            {
                if (index < 0 || index >= _size) throw new IndexOutOfRangeException();
                return _items[index];
            }
            set
            {
                if (index < 0 || index >= _size) throw new IndexOutOfRangeException();
                _items[index] = value;
            }
        }

        public void Add(T element)
        {
            if (_size == _items.Length) Resize();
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
            if (index < 0 || index >= _size) throw new IndexOutOfRangeException();
            for (int i = index; i < _size - 1; i++)
                _items[i] = _items[i + 1];
            _size--;
            _items[_size] = default(T)!;
        }

        public int IndexOf(T element)
        {
            for (int i = 0; i < _size; i++)
                if (_items[i].CompareTo(element) == 0) return i;
            return -1;
        }

        public int LastIndexOf(T element)
        {
            for (int i = _size - 1; i >= 0; i--)
                if (_items[i].CompareTo(element) == 0) return i;
            return -1;
        }

        // --- Реализация IEnumerable для вывода по порядку ---
        public IEnumerator<T> GetEnumerator()
        {
            for (int i = 0; i < _size; i++)
            {
                yield return _items[i]; // yield return возвращает элементы по одному в цикле foreach
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }


    // ==========================================
    // 2. БИНАРНОЕ ДЕРЕВО ПОИСКА (BinaryTree)
    // ==========================================
    public class TreeNode<T> where T : IComparable<T>
    {
        public T Value { get; set; }
        public TreeNode<T>? Left { get; set; }
        public TreeNode<T>? Right { get; set; }

        public TreeNode(T value)
        {
            Value = value;
        }
    }

    public class BinaryTree<T> : IEnumerable<T> where T : IComparable<T>
    {
        private TreeNode<T>? _root;

        public void Add(T value)
        {
            _root = AddRecursive(_root, value);
        }

        private TreeNode<T> AddRecursive(TreeNode<T>? node, T value)
        {
            if (node == null) return new TreeNode<T>(value);

            if (value.CompareTo(node.Value) < 0)
                node.Left = AddRecursive(node.Left, value);
            else
                node.Right = AddRecursive(node.Right, value);

            return node;
        }

        // Обход дерева (вывод по порядку - от меньшего к большему)
        public IEnumerator<T> GetEnumerator()
        {
            return InOrderTraversal(_root).GetEnumerator();
        }

        private IEnumerable<T> InOrderTraversal(TreeNode<T>? node)
        {
            if (node != null)
            {
                foreach (var val in InOrderTraversal(node.Left)) yield return val;
                yield return node.Value;
                foreach (var val in InOrderTraversal(node.Right)) yield return val;
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }


    // ==========================================
    // 3. КУЧА (Heap) - Мин-куча
    // ==========================================
    public class Heap<T> : IEnumerable<T> where T : IComparable<T>
    {
        private List<T> _items = new List<T>();

        public int Count => _items.Count;

        public void Add(T item)
        {
            _items.Add(item);
            BubbleUp(_items.Count - 1);
        }

        public T ExtractMin()
        {
            if (_items.Count == 0) throw new InvalidOperationException("Куча пуста");
            
            T result = _items[0];
            _items[0] = _items[_items.Count - 1];
            _items.RemoveAt(_items.Count - 1);
            BubbleDown(0);
            
            return result;
        }

        private void BubbleUp(int index)
        {
            while (index > 0)
            {
                int parent = (index - 1) / 2;
                if (_items[index].CompareTo(_items[parent]) < 0)
                {
                    Swap(index, parent);
                    index = parent;
                }
                else break;
            }
        }

        private void BubbleDown(int index)
        {
            int lastIndex = _items.Count - 1;
            while (true)
            {
                int leftChild = 2 * index + 1;
                int rightChild = 2 * index + 2;
                int smallest = index;

                if (leftChild <= lastIndex && _items[leftChild].CompareTo(_items[smallest]) < 0)
                    smallest = leftChild;
                if (rightChild <= lastIndex && _items[rightChild].CompareTo(_items[smallest]) < 0)
                    smallest = rightChild;

                if (smallest != index)
                {
                    Swap(index, smallest);
                    index = smallest;
                }
                else break;
            }
        }

        private void Swap(int i, int j)
        {
            T temp = _items[i];
            _items[i] = _items[j];
            _items[j] = temp;
        }

        // Вывод по порядку для кучи означает извлечение элементов в отсортированном виде
        public IEnumerator<T> GetEnumerator()
        {
            // Создаем копию, чтобы не ломать саму кучу при переборе
            Heap<T> copy = new Heap<T>();
            foreach (var item in _items) copy.Add(item);
            
            while (copy.Count > 0)
            {
                yield return copy.ExtractMin();
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }


    // ==========================================
    // ТЕСТОВАЯ ПРОГРАММА
    // ==========================================
    class Program
    {
        static void Main()
        {
            Console.WriteLine("--- CustomList ---");
            CustomList<int> list = new CustomList<int>();
            list.Add(5); list.Add(2); list.Add(8);
            foreach (var item in list) Console.Write(item + " "); // 5 2 8 (в порядке добавления)
            Console.WriteLine();

            Console.WriteLine("\n--- BinaryTree ---");
            BinaryTree<int> tree = new BinaryTree<int>();
            tree.Add(10); tree.Add(5); tree.Add(15); tree.Add(2); tree.Add(7);
            foreach (var item in tree) Console.Write(item + " "); // 2 5 7 10 15 (отсортировано)
            Console.WriteLine();

            Console.WriteLine("\n--- Heap ---");
            Heap<int> heap = new Heap<int>();
            heap.Add(10); heap.Add(5); heap.Add(15); heap.Add(2); heap.Add(7);
            foreach (var item in heap) Console.Write(item + " "); // 2 5 7 10 15 (отсортировано)
            Console.WriteLine();
        }
    }
}