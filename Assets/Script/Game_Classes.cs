using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
public class GameCatalog {
    private static GameCatalog _instance;
    public static GameCatalog Instance => _instance ??= new GameCatalog();
    private readonly Dictionary<string, Object> loadedAssets = new();
    private readonly List<AsyncOperationHandle> loadHandles = new();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic()
    {
        _instance?.Release();
        _instance = null;
    }
    public async Task InitAsync(params string[] addressablesLabels)
    {
        await Addressables.InitializeAsync().Task;

        if (addressablesLabels == null || addressablesLabels.Length == 0)
        {
            addressablesLabels = new[] { "Preload" };
        }

        foreach (string label in addressablesLabels)
        {
            await LoadLabelAsync<Object>(label);
        }
    }
    public async Task LoadLabelAsync<T>(string label) where T : Object {
        var handle = Addressables.LoadAssetsAsync<T>(label, asset => {
            if (asset == null) return;
            string key = asset.name;
            if (asset is ICatalog catalog) {
                if (!string.IsNullOrWhiteSpace(catalog.ID)) { 
                    key = catalog.ID; 
                }
            } else { 
                Debug.LogWarning($"[GameCatalog] Aset '{asset.name}' memiliki ID kosong, fallback ke nama file"); 
            }
            if (loadedAssets.ContainsKey(key)){
                Debug.LogWarning($"[GameCatalog] Duplikat ID ditemukan: '{key}' pada aset '{asset.name}'.");
            }
            loadedAssets[key] = asset;
        });

        loadHandles.Add(handle);
        await handle.Task;
    }
    public T GetAsset<T>(string id) where T : Object {
        if (loadedAssets.TryGetValue(id, out var asset) && asset is T typedAsset) {
            return typedAsset;
        }
        return null;
    }
    public bool HasAsset<T>(string id, out T asset) where T : Object {
        if (loadedAssets.TryGetValue(id, out var rawAsset) && rawAsset is T typedAsset) {
            asset = typedAsset;
            return true;
        }
        asset = null;
        return false;
    }
    //
    public void InitializeFromResources(string folderPath = "") {
        loadedAssets.Clear();
        Object[] assets = Resources.LoadAll<Object>(folderPath);
        foreach (Object asset in assets) {
            if (asset == null) continue;
            string key = asset.name;
            if (asset is ICatalog catalogItem && !string.IsNullOrWhiteSpace(catalogItem.ID)) {
                key = catalogItem.ID;
            }
            if (loadedAssets.ContainsKey(key)) {
                Debug.LogWarning($"[GameCatalog] duplikat id");
            }
            loadedAssets[key] = asset;
        }
    }
    public GameObject GetPrefab(string id) => GetAsset<GameObject>(id);
    public bool HasPrefab(string id, out GameObject prefab) => HasAsset(id, out prefab);
    public void Release() {
        foreach (var handle in loadHandles) {
            if (handle.IsValid()) {
                Addressables.Release(handle);
            }
        }
        loadHandles.Clear();
        loadedAssets.Clear();
    }
}

[System.Serializable]
public class Level {
    public int CurrentLevel = 1;
    public int MaxLevel = 100;
    public float CurrentExp = 0;
    public float ReqExp => 100f * Mathf.Pow(CurrentLevel, 1.5f);
    public event System.Action<int> OnLevelChanged;
    public event System.Action<float, float> OnExpChanged;
    public void AddExp(float amount) {
        if (CurrentLevel >= MaxLevel) return;
        int previous = CurrentLevel;
        CurrentExp += amount;
        while (CurrentExp >= ReqExp) {
            CurrentExp -= ReqExp;
            CurrentLevel++;
            if (CurrentLevel >= MaxLevel) {
                CurrentLevel = MaxLevel;
                CurrentExp = 0;
                break;
            }
        }
        if (CurrentLevel != previous) {
            OnLevelChanged?.Invoke(CurrentLevel);
        }
        OnExpChanged?.Invoke(CurrentExp, ReqExp);
    }
    public void SetLevel(int targetLevel, bool resetExp = true) {
        int clampedLevel = Mathf.Clamp(targetLevel, 1, MaxLevel);
        bool isChanged = CurrentExp != clampedLevel;
        CurrentLevel = clampedLevel;
        if (resetExp || CurrentLevel >= MaxLevel) {
            CurrentExp = 0;
        }
        if (isChanged) {
            OnLevelChanged?.Invoke(CurrentLevel);
        }
        OnExpChanged?.Invoke(CurrentExp, ReqExp);
    }
}


[System.Serializable]
public class ItemCollection {
    public string Name;
    public Sprite Icon;

    public int Current;
    public int Limit = 999;
    public event System.Action<int> OnChanged;
    public void Gain(int amount) {
        Current = Mathf.Min(Current + amount, Limit);
        OnChanged?.Invoke(Current);
        GameNotify.GainItem(this, Current);
    }
    public bool Spend(int amount) {
        if (Current < amount) return false;
        Current -= amount;
        OnChanged?.Invoke(Current);
        return true;
    }
}
