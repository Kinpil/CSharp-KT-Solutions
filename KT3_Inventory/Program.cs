using System;
using System.Collections.Generic;

namespace KT3
{
    // 1. Перечисление (enum) для редкости
    public enum Rarity
    {
        Common,     // Обычный
        Rare,       // Редкий
        Special,    // Особый
        Legendary   // Легендарный
    }

    // 2. Класс игрового предмета
    public class GameItem
    {
        public string Name { get; set; }
        public Rarity Rarity { get; set; }
        public string Description { get; set; }

        public GameItem(string name, Rarity rarity, string description)
        {
            Name = name;
            Rarity = rarity;
            Description = description;
        }

        // Переопределяем ToString для удобного вывода в консоль
        public override string ToString()
        {
            return $"[{Rarity}] {Name} - {Description}";
        }
    }

    // 3. Класс Инвентаря
    public class Inventory
    {
        // Внутри используем стандартный List для хранения
        private List<GameItem> _items;

        public Inventory()
        {
            _items = new List<GameItem>();
        }

        // Добавляет элемент в инвентарь
        public void AddItem(GameItem item)
        {
            if (item != null)
            {
                _items.Add(item);
            }
        }

        // Удаляет 1 предмет из инвентаря и возвращает его
        public GameItem? GetItem(string name)
        {
            // Ищем первый предмет с таким именем
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Name == name)
                {
                    GameItem foundItem = _items[i];
                    _items.RemoveAt(i); // Удаляем из списка
                    return foundItem;   // Возвращаем
                }
            }
            return null; // Если предмет не найден (возвращаем пустоту)
        }

        // Удаляет ВСЕ предметы с указанным именем и возвращает их списком
        public List<GameItem> GetAllItems(string name)
        {
            List<GameItem> removedItems = new List<GameItem>();

            // Проходим по списку с КОНЦА, чтобы безопасно удалять элементы
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (_items[i].Name == name)
                {
                    removedItems.Add(_items[i]); // Добавляем в список на возврат
                    _items.RemoveAt(i);          // Удаляем из инвентаря
                }
            }

            return removedItems;
        }

        // Возвращает количество элементов с указанным именем
        public int GetItemsCount(string name)
        {
            int count = 0;
            foreach (var item in _items)
            {
                if (item.Name == name)
                {
                    count++;
                }
            }
            return count;
        }
    }

    // 4. Тестовая программа для проверки
    class Program
    {
        static void Main()
        {
            Inventory myInventory = new Inventory();

            myInventory.AddItem(new GameItem("Зелье лечения", Rarity.Common, "Восстанавливает 50 HP"));
            myInventory.AddItem(new GameItem("Меч", Rarity.Rare, "Острый меч"));
            myInventory.AddItem(new GameItem("Зелье лечения", Rarity.Common, "Восстанавливает 50 HP"));
            myInventory.AddItem(new GameItem("Экскалибур", Rarity.Legendary, "Меч короля Артура"));

            Console.WriteLine($"Зелий в инвентаре: {myInventory.GetItemsCount("Зелье лечения")}"); // Должно быть 2
            
            // Забираем одно зелье
            GameItem? potion = myInventory.GetItem("Зелье лечения");
            Console.WriteLine($"Забрали: {potion}");
            Console.WriteLine($"Осталось зелий: {myInventory.GetItemsCount("Зелье лечения")}"); // Должно быть 1

            // Забираем все оставшиеся зелья
            List<GameItem> allPotions = myInventory.GetAllItems("Зелье лечения");
            Console.WriteLine($"Забрали пачкой зелий: {allPotions.Count} шт.");
            Console.WriteLine($"Осталось зелий: {myInventory.GetItemsCount("Зелье лечения")}"); // Должно быть 0
            
            Console.WriteLine("Готово!");
        }
    }
}