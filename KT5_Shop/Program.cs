using System;
using System.Collections.Generic;
using System.Linq;

namespace KT5
{
    // Перечисление статусов заказа
    public enum OrderStatus { Draft, Confirmed, Shipped, Cancelled }

    // 1. Класс Товара
    public class Product
    {
        public Guid Id { get; init; } = Guid.NewGuid(); // Генерируется один раз при создании
        
        private string _name;
        public string Name
        {
            get => _name;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Имя не может быть пустым или состоять из пробелов.");
                _name = value;
            }
        }

        public decimal Price { get; private set; } // Изменяется только через метод
        public int Stock { get; private set; }     // Изменяется только через методы
        public string Category { get; init; } = "General";
        
        // Вычисляемое свойство (без поля)
        public bool IsAvailable => Stock > 0;

        public Product(string name, decimal price, int initialStock)
        {
            Name = name;
            ChangePrice(price);
            if (initialStock > 0) AddStock(initialStock);
        }

        public void ChangePrice(decimal newPrice)
        {
            if (newPrice <= 0) throw new ArgumentException("Цена должна быть больше 0.");
            Price = newPrice;
        }

        public void AddStock(int qty)
        {
            if (qty <= 0) throw new ArgumentException("Количество для добавления должно быть > 0.");
            Stock += qty;
        }

        public bool TryReserve(int qty)
        {
            if (qty <= 0 || qty > Stock) 
                return false; // Не хватает остатка (или некорректное число)
            
            Stock -= qty; // Резервируем (уменьшаем)
            return true;
        }
    }

    // 2. Класс Позиции заказа
    public class OrderItem
    {
        public Product Product { get; init; } // Задается только при создании

        private int _quantity;
        public int Quantity
        {
            get => _quantity;
            set
            {
                if (value <= 0) throw new ArgumentException("Количество в заказе должно быть > 0.");
                _quantity = value;
            }
        }

        // Вычисляемое свойство
        public decimal Subtotal => Product.Price * Quantity;

        public OrderItem(Product product, int quantity)
        {
            Product = product ?? throw new ArgumentNullException(nameof(product));
            Quantity = quantity;
        }
    }

    // 3. Класс Заказа
    public class Order
    {
        public string Number { get; init; }
        public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
        public OrderStatus Status { get; private set; } = OrderStatus.Draft;

        // Используем List внутри, но наружу отдаем только для чтения
        private readonly List<OrderItem> _items = new List<OrderItem>();
        public IReadOnlyList<OrderItem> Items => _items;

        // Поле для кэша ленивого свойства
        private string? _cachedSummary;

        public Order(string number)
        {
            Number = number;
        }

        public void AddItem(OrderItem item)
        {
            if (Status != OrderStatus.Draft)
                throw new InvalidOperationException("Добавлять товары можно только в статусе Draft.");

            // Пытаемся зарезервировать. Если не вышло — бросаем исключение
            if (!item.Product.TryReserve(item.Quantity))
            {
                throw new InvalidOperationException($"Недостаточно товара '{item.Product.Name}' на складе.");
            }

            _items.Add(item);
            _cachedSummary = null; // Сбрасываем кэш Summary, т.к. состав изменился!
        }

        // --- Управление статусами (Конечный автомат) ---
        public void Confirm()
        {
            if (Status != OrderStatus.Draft) 
                throw new InvalidOperationException("Подтвердить можно только Draft.");
            Status = OrderStatus.Confirmed;
            _cachedSummary = null;
        }

        public void Ship()
        {
            if (Status != OrderStatus.Confirmed) 
                throw new InvalidOperationException("Отгрузить можно только Confirmed.");
            Status = OrderStatus.Shipped;
            _cachedSummary = null;
        }

        public void Cancel()
        {
            if (Status != OrderStatus.Draft && Status != OrderStatus.Confirmed) 
                throw new InvalidOperationException("Отменить можно только Draft или Confirmed.");
            Status = OrderStatus.Cancelled;
            _cachedSummary = null;
        }

        // Вычисляемое свойство (сумма всех позиций)
        public decimal Total => _items.Sum(i => i.Subtotal);

        // Ленивое свойство с кэшированием
        public string Summary
        {
            get
            {
                if (_cachedSummary == null)
                {
                    _cachedSummary = $"Order #{Number}: {_items.Count} items, total {Total:F2}, status {Status}";
                }
                return _cachedSummary;
            }
        }
    }

    // ==========================================
    // ДЕМОНСТРАЦИЯ В MAIN (по заданию)
    // ==========================================
    class Program
    {
        static void Main()
        {
            Console.WriteLine("1. Создаем товары:");
            Product p1 = new Product("Ноутбук", 1500.50m, 10);
            Product p2 = new Product("Мышь", 25.00m, 5);
            Console.WriteLine($" - {p1.Name} (Остаток: {p1.Stock})");
            Console.WriteLine($" - {p2.Name} (Остаток: {p2.Stock})\n");

            Console.WriteLine("2. Создаем заказ Draft и добавляем позиции:");
            Order order = new Order("ORD-001");
            order.AddItem(new OrderItem(p1, 2)); // Забрали 2 ноутбука
            order.AddItem(new OrderItem(p2, 3)); // Забрали 3 мыши
            Console.WriteLine($"Остаток Ноутбуков после добавления: {p1.Stock}");
            Console.WriteLine($"Остаток Мышей после добавления: {p2.Stock}\n");

            Console.WriteLine("3. Выводим Total и Summary:");
            Console.WriteLine($"Total: {order.Total}");
            Console.WriteLine($"Summary: {order.Summary}\n");

            Console.WriteLine("4. Пытаемся добавить мышь больше, чем есть на складе (осталось 2, просим 5):");
            try
            {
                order.AddItem(new OrderItem(p2, 5));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Поймали исключение: {ex.Message}");
                // Проверяем, что заказ не изменился (все еще 2 позиции)
                Console.WriteLine($"Заказ не изменился, позиций: {order.Items.Count}, Summary: {order.Summary}\n");
            }

            Console.WriteLine("5. Подтверждаем заказ и пытаемся добавить еще одну позицию:");
            order.Confirm();
            try
            {
                order.AddItem(new OrderItem(p1, 1));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Поймали исключение: {ex.Message}\n");
            }

            Console.WriteLine("6. Отгружаем заказ (Ship) и выводим финальный Summary и остатки:");
            order.Ship();
            Console.WriteLine($"Финальный Summary: {order.Summary}");
            Console.WriteLine($"Остаток Ноутбуков: {p1.Stock}");
            Console.WriteLine($"Остаток Мышей: {p2.Stock}\n");

            Console.WriteLine("7. Демонстрация неизменяемости (init):");
            // Раскомментируй строки ниже, чтобы увидеть, что код не компилируется:
            // order.Number = "ORD-002";
            // order.CreatedAt = DateTime.Now;
            // p1.Id = Guid.NewGuid();
            Console.WriteLine("Свойства с 'init' нельзя изменить после создания (код с ошибкой закомментирован).");
        }
    }
}