using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
public class A_Inventory {
    public static A_Inventory Instance { get; private set; }

    private readonly Dictionary<string, ItemCollection> items = new();
    private Func<string, Data_Item> resolver;

    public IReadOnlyDictionary<string, ItemCollection> Items => items;
    public List<ItemCollection> GetItems => items.Values.ToList();

    public event Action<ItemCollection> OnItemRegistered;
    public event Action<ItemCollection, int> OnItemAdded;

    public A_Inventory(Func<string, Data_Item> dataResolver = null) {
        Instance = this;
        resolver = dataResolver;
    }

    public void SetResolver(Func<string, Data_Item> dataResolver) {
        resolver = dataResolver;
    }

    public void Clear() {
        items.Clear();
    }

    public ItemCollection Get(string id) {
        if (string.IsNullOrEmpty(id)) return null;
        return items.TryGetValue(id, out var entry) ? entry : null;
    }
    public T Get<T>(string id) where T : ItemCollection
    {
        return Get(id) as T;
    }
    //
    public int GetCount(string id) => Get(id)?.Current ?? 0;
    public bool Has(string id, int amount = 1) => amount > 0 && GetCount(id) >= amount;
    public void RegisterEntry(ItemCollection entry) {
        if (entry == null || string.IsNullOrEmpty(entry.ID)) return;
        if (entry.Data == null)
        {
            var data = resolver?.Invoke(entry.ID);
            if (data != null) entry.Bind(data);
        }
        items[entry.ID] = entry;
        OnItemRegistered?.Invoke(entry);
    }
    public int Add(Data_Item data, int amount = 1) {
        if (data == null || string.IsNullOrEmpty(data.ID) || amount <= 0) return 0;
        var entry = GetOrCreate(data.ID, data);
        int added = entry.Gain(amount);
        if (added > 0) OnItemAdded?.Invoke(entry, added);
        return added;
    }

    public int Add(string id, int amount = 1) {
        if (string.IsNullOrEmpty(id) || amount <= 0) return 0;
        var data = resolver?.Invoke(id);
        var entry = GetOrCreate(id, data);
        int added = entry.Gain(amount);
        if (added > 0) OnItemAdded?.Invoke(entry, added);
        return added;
    }

    public bool Spend(string id, int amount = 1) {
        var entry = Get(id);
        return entry != null && entry.Spend(amount);
    }

    public bool Spend(Data_Item data, int amount = 1) {
        return data != null && Spend(data.ID, amount);
    }

    private ItemCollection GetOrCreate(string id, Data_Item data) {
        if (items.TryGetValue(id, out var entry) && entry != null)  {
            if (entry.Data == null && data != null) {
                entry.Bind(data);
            }
            return entry;
        }

        entry = data != null ? new ItemCollection(data, 0) : new ItemCollection { ID = id, Current = 0 };

        items[id] = entry;
        OnItemRegistered?.Invoke(entry);
        return entry;
    }
}

[Serializable]
public class ItemCollection {
    public string ID;
    public int Current;

    public Data_Item Data { get; private set; }
    public string Name => Data != null ? Data.Name : ID;
    public Sprite Icon => Data != null ? Data.Icon : null;
    public int Limit => Data != null ? Data.Limit : int.MaxValue;

    public event Action<int> OnCurrentChanged;

    public ItemCollection() { }

    public ItemCollection(Data_Item data, int initial = 0) {
        Bind(data);
        Current = Mathf.Clamp(initial, 0, Limit);
    }

    public void Bind(Data_Item data) {
        Data = data;
        if (data != null) {
            ID = data.ID;
        }
    }

    public int Gain(int amount) {
        if (amount <= 0) return 0;
        int space = Mathf.Max(0, Limit - Current);
        int added = Mathf.Min(amount, space);
        if (added <= 0) return 0;

        Current += added;
        OnCurrentChanged?.Invoke(Current);
        GameNotify.GainItem(this, Current);
        return added;
    }

    public bool Spend(int amount) {
        if (amount <= 0 || Current < amount) return false;

        Current -= amount;
        OnCurrentChanged?.Invoke(Current);
        return true;
    }
}

public abstract class Data_Item : ScriptableObject {
    public string ID;
    public string Name;
    [TextArea] public string Detail;
    public ItemType Type;
    public int Limit = 99999999;
    [SpritePreview]
    public Sprite Icon;
    protected virtual void OnValidate()
    {
        if (string.IsNullOrWhiteSpace(ID))
        {
            ID = name;
        }
        Limit = Mathf.Max(1, Limit);
    }
}