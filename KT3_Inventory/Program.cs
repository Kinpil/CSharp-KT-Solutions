using System;
using System.Collections.Generic;

namespace KT3
{
    public enum Rarity
    {
        Common,
        Rare,
        Special,
        Legendary
    }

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

        public override string ToString()
        {
            return $"[{Rarity}] {Name} - {Description}";
        }
    }

    public class Inventory
    {
        private List<GameItem> _items;

        public Inventory()
        {
            _items = new List<GameItem>();
        }

        public void AddItem(GameItem item)
        {
            if (item != null)
            {
                _items.Add(item);
            }
        }

        public GameItem? GetItem(string name)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Name == name)
                {
                    GameItem foundItem = _items[i];
                    _items.RemoveAt(i); 
                    return foundItem;   
                }
            }
            return null; 
        }

        public List<GameItem> GetAllItems(string name)
        {
            List<GameItem> removedItems = new List<GameItem>();

            // Проходим с конца, чтобы не сбить индексы при удалении
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (_items[i].Name == name)
                {
                    removedItems.Add(_items[i]); 
                    _items.RemoveAt(i);          
                }
            }

            return removedItems;
        }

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

    class Program
    {
        static void Main()
        {
            Inventory myInventory = new Inventory();

            myInventory.AddItem(new GameItem("Зелье лечения", Rarity.Common, "Восстанавливает 50 HP"));
            myInventory.AddItem(new GameItem("Меч", Rarity.Rare, "Острый меч"));
            myInventory.AddItem(new GameItem("Зелье лечения", Rarity.Common, "Восстанавливает 50 HP"));
            myInventory.AddItem(new GameItem("Экскалибур", Rarity.Legendary, "Меч короля Артура"));

            Console.WriteLine($"Зелий в инвентаре: {myInventory.GetItemsCount("Зелье лечения")}");
            
            GameItem? potion = myInventory.GetItem("Зелье лечения");
            Console.WriteLine($"Забрали: {potion}");
            Console.WriteLine($"Осталось зелий: {myInventory.GetItemsCount("Зелье лечения")}");

            List<GameItem> allPotions = myInventory.GetAllItems("Зелье лечения");
            Console.WriteLine($"Забрали пачкой зелий: {allPotions.Count} шт.");
            Console.WriteLine($"Осталось зелий: {myInventory.GetItemsCount("Зелье лечения")}");
            
            Console.WriteLine("Готово!");
        }
    }
}