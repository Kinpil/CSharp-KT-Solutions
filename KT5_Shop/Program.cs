using System;
using System.Collections.Generic;
using System.Linq;

namespace KT5
{
    public enum OrderStatus { Draft, Confirmed, Shipped, Cancelled }

    public class Product
    {
        public Guid Id { get; init; } = Guid.NewGuid();
        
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

        public decimal Price { get; private set; }
        public int Stock { get; private set; }     
        public string Category { get; init; } = "General";
        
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
                return false; 
            
            Stock -= qty;
            return true;
        }
    }

    public class OrderItem
    {
        public Product Product { get; init; }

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

        public decimal Subtotal => Product.Price * Quantity;

        public OrderItem(Product product, int quantity)
        {
            Product = product ?? throw new ArgumentNullException(nameof(product));
            Quantity = quantity;
        }
    }

    public class Order
    {
        public string Number { get; init; }
        public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
        public OrderStatus Status { get; private set; } = OrderStatus.Draft;

        private readonly List<OrderItem> _items = new List<OrderItem>();
        public IReadOnlyList<OrderItem> Items => _items;

        private string? _cachedSummary;

        public Order(string number)
        {
            Number = number;
        }

        public void AddItem(OrderItem item)
        {
            if (Status != OrderStatus.Draft)
                throw new InvalidOperationException("Добавлять товары можно только в статусе Draft.");

            if (!item.Product.TryReserve(item.Quantity))
            {
                throw new InvalidOperationException($"Недостаточно товара '{item.Product.Name}' на складе.");
            }

            _items.Add(item);
            _cachedSummary = null; // сбрасываем кэш, так как состав изменился
        }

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

        public decimal Total => _items.Sum(i => i.Subtotal);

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

    class Program
    {
        static void Main()
        {
            Console.WriteLine("Создаем товары:");
            Product p1 = new Product("Ноутбук", 1500.50m, 10);
            Product p2 = new Product("Мышь", 25.00m, 5);
            Console.WriteLine($" - {p1.Name} (Остаток: {p1.Stock})");
            Console.WriteLine($" - {p2.Name} (Остаток: {p2.Stock})\n");

            Console.WriteLine("Создаем заказ и добавляем позиции:");
            Order order = new Order("ORD-001");
            order.AddItem(new OrderItem(p1, 2));
            order.AddItem(new OrderItem(p2, 3));
            Console.WriteLine($"Остаток Ноутбуков: {p1.Stock}");
            Console.WriteLine($"Остаток Мышей: {p2.Stock}\n");

            Console.WriteLine($"Total: {order.Total}");
            Console.WriteLine($"Summary: {order.Summary}\n");

            Console.WriteLine("Пытаемся добавить мышь больше, чем есть на складе:");
            try
            {
                order.AddItem(new OrderItem(p2, 5));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
                Console.WriteLine($"Заказ не изменился, позиций: {order.Items.Count}, Summary: {order.Summary}\n");
            }

            Console.WriteLine("Подтверждаем заказ и пытаемся добавить еще одну позицию:");
            order.Confirm();
            try
            {
                order.AddItem(new OrderItem(p1, 1));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}\n");
            }

            Console.WriteLine("Отгружаем заказ:");
            order.Ship();
            Console.WriteLine($"Финальный Summary: {order.Summary}");
            Console.WriteLine($"Остаток Ноутбуков: {p1.Stock}");
            Console.WriteLine($"Остаток Мышей: {p2.Stock}\n");

            Console.WriteLine("Демонстрация неизменяемости (init):");
            // Чтобы увидеть ошибку компиляции, нужно расскоментить строки ниже:
            // order.Number = "ORD-002";
            // order.CreatedAt = DateTime.Now;
            // p1.Id = Guid.NewGuid();
            Console.WriteLine("Свойства с 'init' нельзя изменить после создания.");
        }
    }
}