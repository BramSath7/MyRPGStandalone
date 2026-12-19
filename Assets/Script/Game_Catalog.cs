using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;
public interface ICatalogLoader {
    void Release();
}
public class GameCatalog {
    private static GameCatalog _instance;
    public static GameCatalog Instance => _instance ??= new GameCatalog();

    private readonly Dictionary<string, Object> loadedAssets = new();
    private readonly List<ICatalogLoader> activeLoaders = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() {
        _instance?.Release();
        _instance = null;
    }

    public void RegisterLoader(ICatalogLoader loader) {
        if (!activeLoaders.Contains(loader)) {
            activeLoaders.Add(loader);
        }
    }

    public void RegisterAsset(string id, Object asset) {
        if (asset == null) return;
        if (loadedAssets.ContainsKey(id)) {
            Debug.LogWarning($"[GameCatalog] Duplikat ID ditemukan: '{id}' pada aset '{asset.name}'.");
        }
        loadedAssets[id] = asset;
    }

    // --- PUBLIC GETTERS (Satu Pintu Akses) ---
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

    // Ambil semua aset bertipe T (berguna untuk auto-register ke AbilityCatalog atau UI)
    public List<T> GetAllAssets<T>() where T : Object
    {
        var results = new List<T>();
        foreach (var asset in loadedAssets.Values)
        {
            if (asset is T typedAsset)
            {
                results.Add(typedAsset);
            }
        }
        return results;
    }

    public GameObject GetPrefab(string id) => GetAsset<GameObject>(id);
    public bool HasPrefab(string id, out GameObject prefab) => HasAsset(id, out prefab);

    // Satu pintu pembuatan Ability: cek aset ScriptableObject (C_A_Data) dulu, fallback ke AbilityCatalog (C# murni)
    public Ability CreateAbility(string id, object customRef = null)
    {
        if (string.IsNullOrEmpty(id)) return null;

        if (HasAsset<C_A_Data>(id, out var mod))
        {
            var ab = mod.Create();
            if (ab != null && customRef != null) ab.CustomRef = customRef;
            return ab;
        }

        return AbilityCatalog.Instance.Create(id, customRef);
    }

    public void Release() {
        foreach (var loader in activeLoaders) {
            loader.Release();
        }
        activeLoaders.Clear();
        loadedAssets.Clear();
    }
}

// Streaming Asset
public class StreamingAssetsCatalogLoader : ICatalogLoader {
    private readonly List<Object> runtimeCreatedAssets = new();
    private readonly List<FileEntry> streamingEntries = new();
    private bool isIndexLoaded = false;

    public StreamingAssetsCatalogLoader() {
        GameCatalog.Instance.RegisterLoader(this);
    }

    public async Task<List<T>> LoadFolderAsync<T>(string targetFolder, bool includeSubfolders = true) where T : Object {
        if (!isIndexLoaded) await LoadIndexAsync();
        List<T> loadedList = new();
        targetFolder = targetFolder.Trim('/').Replace("\\", "/");
        foreach (var entry in streamingEntries) {
            bool isMatch = string.IsNullOrEmpty(targetFolder)
                || (includeSubfolders
                    ? entry.folderPath.Equals(targetFolder, StringComparison.OrdinalIgnoreCase) || entry.folderPath.StartsWith(targetFolder + "/", StringComparison.OrdinalIgnoreCase)
                    : entry.folderPath.Equals(targetFolder, StringComparison.OrdinalIgnoreCase));

            if (!isMatch) continue;
            if (GameCatalog.Instance.HasAsset<T>(entry.fileName, out var cached)) {
                loadedList.Add(cached);
                continue;
            }
            T asset = await LoadFileAsync<T>(entry.fileName, entry.relativePath);
            if (asset != null) loadedList.Add(asset);
        }
        return loadedList;
    }

    public async Task<T> LoadFileAsync<T>(string id, string relativeFilePath) where T : Object {
        string fullPath = Path.Combine(Application.streamingAssetsPath, relativeFilePath);
        if (!fullPath.Contains("://") && !fullPath.Contains(":///")) fullPath = "file://" + fullPath;

        Type targetType = typeof(T);
        Object resultAsset = null;

        if (targetType == typeof(AudioClip)) {
            AudioType audioType = Path.GetExtension(relativeFilePath).ToLower() switch
            {
                ".ogg" => AudioType.OGGVORBIS,
                ".mp3" => AudioType.MPEG,
                ".wav" => AudioType.WAV,
                _ => AudioType.UNKNOWN
            };
            using UnityWebRequest uwr = UnityWebRequestMultimedia.GetAudioClip(fullPath, audioType);
            await SendRequestAsync(uwr);
            if (uwr.result == UnityWebRequest.Result.Success) resultAsset = DownloadHandlerAudioClip.GetContent(uwr);
        }
        else if (targetType == typeof(Texture2D) || targetType == typeof(Sprite)) {
            using UnityWebRequest uwr = UnityWebRequestTexture.GetTexture(fullPath);
            await SendRequestAsync(uwr);
            if (uwr.result == UnityWebRequest.Result.Success) {
                Texture2D tex = DownloadHandlerTexture.GetContent(uwr);
                if (targetType == typeof(Sprite)) {
                    runtimeCreatedAssets.Add(tex);
                    resultAsset = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                }
                else {
                    resultAsset = tex;
                }
            }
        }
        else if (targetType == typeof(TextAsset)) {
            using UnityWebRequest uwr = UnityWebRequest.Get(fullPath);
            await SendRequestAsync(uwr);
            if (uwr.result == UnityWebRequest.Result.Success) resultAsset = new TextAsset(uwr.downloadHandler.text);
        }

        if (resultAsset != null) {
            resultAsset.name = id;
            runtimeCreatedAssets.Add(resultAsset);
            GameCatalog.Instance.RegisterAsset(id, resultAsset);
        }
        return resultAsset as T;
    }

    private async Task LoadIndexAsync()
    {
        streamingEntries.Clear();
        string indexPath = Path.Combine(Application.streamingAssetsPath, "streaming_index.json");
        if (!indexPath.Contains("://") && !indexPath.Contains(":///")) indexPath = "file://" + indexPath;

        using UnityWebRequest uwr = UnityWebRequest.Get(indexPath);
        await SendRequestAsync(uwr);

        if (uwr.result == UnityWebRequest.Result.Success)
        {
            var manifest = JsonUtility.FromJson<StreamingManifest>(uwr.downloadHandler.text);
            streamingEntries.AddRange(manifest.files);
            isIndexLoaded = true;
        }
    }

    private async Task SendRequestAsync(UnityWebRequest uwr)
    {
        var op = uwr.SendWebRequest();
        while (!op.isDone) await Task.Yield();
    }

    public void Release()
    {
        foreach (var asset in runtimeCreatedAssets)
        {
            if (asset != null) Object.Destroy(asset);
        }
        runtimeCreatedAssets.Clear();
        streamingEntries.Clear();
        isIndexLoaded = false;
    }
}
public class ResourcesCatalogLoader : ICatalogLoader {
    private static readonly HashSet<string> loadedFolders = new();
    public ResourcesCatalogLoader() {
        GameCatalog.Instance.RegisterLoader(this);
    }
    public void LoadFolder(string folderPath = "") {
        if (loadedFolders.Contains(folderPath)){
            return;
        }

        Object[] assets = Resources.LoadAll<Object>(folderPath);
        foreach (Object asset in assets) {
            if (asset == null) continue;
            if (asset is Texture2D) continue;
            string key = (asset is ICatalog catalog && !string.IsNullOrWhiteSpace(catalog.ID)) ? catalog.ID : asset.name;
            GameCatalog.Instance.RegisterAsset(key, asset);
            Debug.Log($"Loaded {asset.name}");
        }
        loadedFolders.Add(folderPath);
    }
    public void Release() {
        loadedFolders.Clear();
        Resources.UnloadUnusedAssets();
    }
}


[Serializable]
public class StreamingManifest {
    public List<FileEntry> files = new();
}

[Serializable]
public class FileEntry {
    public string fileName;
    public string folderPath;
    public string relativePath;
}