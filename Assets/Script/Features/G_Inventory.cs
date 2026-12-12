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
}
