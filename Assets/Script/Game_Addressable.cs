using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class Game_Addressable : MonoBehaviour {
    public static Game_Addressable Instance;
    private Dictionary<AssetReference, AsyncOperationHandle> _loadedHandles = new();
    private void Awake() {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }
}

public class GameAsset {
    Dictionary<object, object> cache = new();
    public async Task<T> Load<T>(AssetReferenceT<T> reference) where T : Object
    {
        if (cache.TryGetValue(reference.RuntimeKey, out var obj)) {
            return (T)obj;
        }
        var handle = reference.LoadAssetAsync();
        var result = await handle.Task;
        cache[reference.RuntimeKey] = result;
        return result;
    }
}