#nullable enable
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace DeepForestLabs
{
    public interface IGameObjectManager
    {
        GameObject? Prefab { get; }
        
        GameObjectAssetRef AssetRef { get; }
        
        UniTask<GameObject> Checkout(CancellationToken token);
        UniTask<GameObject> Checkout(Transform? parent, CancellationToken token);
        UniTask<GameObject> Checkout(Transform? parent, bool worldPositionStays, CancellationToken token);
        
        UniTask<GameObject> Create(CancellationToken token);
        UniTask<GameObject> Create(Transform? parent, CancellationToken token);
        UniTask<GameObject> Create(Transform? parent, bool worldPositionStays, CancellationToken token);
        
        /// <summary>
        /// Loads the prefab and tops the pool up until <paramref name="count"/> instances exist, pooled or checked
        /// out. Creates at most one inactive instance per frame. With <see cref="GameObjectManagerOptions.UseCreate"/>
        /// there is no pool, so it only loads the prefab.
        /// </summary>
        UniTask Prewarm(int count, CancellationToken token);
    }

    public interface IGameObjectManagerT<T> where T : Component
    {
        T? Prefab { get; }
        
        GameObjectAssetRefT<T> AssetRef { get; }
        
        UniTask<T> Checkout(CancellationToken token);
        UniTask<T> Checkout(Transform? parent, CancellationToken token);
        UniTask<T> Checkout(Transform? parent, bool worldPositionStays, CancellationToken token);
        
        UniTask<T> Create(CancellationToken token);
        UniTask<T> Create(Transform? parent, CancellationToken token);
        UniTask<T> Create(Transform? parent, bool worldPositionStays, CancellationToken token);
        
        /// <summary>
        /// Loads the prefab and tops the pool up until <paramref name="count"/> instances exist, pooled or checked
        /// out. Creates at most one inactive instance per frame. With <see cref="GameObjectManagerOptions.UseCreate"/>
        /// there is no pool, so it only loads the prefab.
        /// </summary>
        UniTask Prewarm(int count, CancellationToken token);
    }
}
#nullable disable