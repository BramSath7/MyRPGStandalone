using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class A_Inventory {
    public static A_Inventory Instance { get; private set; }
    public Dictionary<string, ItemCollection> Items = new();
    public List<ItemCollection> GetItems => Items.Values.ToList();
    public A_Inventory() {
        Instance = this;
    }
    public void Init() {
        Items.Clear();
    }
    public void AddItem(string key, ItemCollection value) {
        Items[key] = value;
    }
    public ItemCollection GetItem(string key)
        => Items.TryGetValue(key, out var item) ? item : null;
    public T GetItem<T>(string key) where T : ItemCollection
        => Items.TryGetValue(key, out var item) ? item as T : null;
    public int TryAddAmount(string key, int amount) {
        if (string.IsNullOrEmpty(key) || amount <= 0) return 0;

        if (!Items.TryGetValue(key, out ItemCollection item) || item == null) {
            item = new ItemCollection {
                Name = key,
                Current = 0,
                Limit = int.MaxValue
            };
            Items[key] = item;
        }
        int space = Mathf.Max(0, item.Limit - item.Current);
        int added = Mathf.Min(amount, space);
        item.Current += added;
        return added;
    }

    public bool TryConsumeAmount(string key, int amount) {
        if (string.IsNullOrEmpty(key) || amount <= 0) return false;
        if (!Items.TryGetValue(key, out ItemCollection item) || item == null) return false;
        if (item.Current < amount) return false;
        item.Current -= amount;
        return true;
    }

}
