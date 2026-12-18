
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BFL
{
    /// <summary>
    /// A singleton MonoBehaviour that wraps a PrefabPoolCollection
    /// and can be used to spawn instances of commonly used prefabs
    /// from a single shared source.
    /// </summary>
    public class GlobalPool : MonoBehaviour, IPoolCollection
    {
        [SerializeField] private bool clearOnSceneUnload = false;

        private PrefabPoolCollection prefabPoolCollection;

        public static GlobalPool Instance { get; private set; }

        /// <summary>Configures capacity and on-demand expansion for a prefab in the shared pool.</summary>
        public void Configure<T>(T prefab, int maxCapacity, bool canExpand = true) where T : Component
            => prefabPoolCollection.Configure(prefab, maxCapacity, canExpand);

        /// <summary>Attempts a spawn and leaves result null when the prefab has no available capacity.</summary>
        public bool TryAcquire<T>(T prefab, out PooledInstance<T> result, bool activate = true,
            Transform parent = null, Vector3 localPosition = default, Quaternion? localRotation = null) where T : Component
            => prefabPoolCollection.TryAcquire(prefab, out result, activate, parent, localPosition, localRotation);

        /// <summary>Registers the shared pool and starts listening for scene unloads.</summary>
        private void Awake()
        {
            if (Instance != null)
            {
                Debug.LogError("Multiple GlobalPools detected! Deleting...");
                Object.Destroy(this);
                return;
            }

            Instance = this;
            prefabPoolCollection = new PrefabPoolCollection(transform);
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        /// <summary>Clears reserve instances when scene-unload cleanup is enabled.</summary>
        private void OnSceneUnloaded(Scene scene)
        {
            if (clearOnSceneUnload)
            {
                prefabPoolCollection.ClearAll();
            }
        }

        /// <summary>Unsubscribes scene events and disposes the shared collection.</summary>
        private void OnDestroy()
        {
            SceneManager.sceneUnloaded -= OnSceneUnloaded;

            prefabPoolCollection?.Dispose();
            prefabPoolCollection = null;

            if (Instance == this) Instance = null;
        }

        /// <summary>Rents an active instance and returns its lifetime handle.</summary>
        public PooledInstance<T> Acquire<T>(T prefab) where T : Component
        {
            return prefabPoolCollection.Acquire(prefab);
        }

        /// <summary>Rents an active instance and returns its lifetime handle.</summary>
        public PooledInstance<T> Acquire<T>(T prefab, Transform parent) where T : Component
        {
            return prefabPoolCollection.Acquire(prefab, parent);
        }

        /// <summary>Rents an active instance and returns its lifetime handle.</summary>
        public PooledInstance<T> Acquire<T>(T prefab, Vector3 localPosition, Quaternion localRotation)
            where T : Component
        {
            return prefabPoolCollection.Acquire(prefab, localPosition, localRotation);
        }

        /// <summary>Rents an active instance and returns its lifetime handle.</summary>
        public PooledInstance<T> Acquire<T>(T prefab, Transform parent, Vector3 localPosition, Quaternion localRotation)
            where T : Component
        {
            return prefabPoolCollection.Acquire(prefab, parent, localPosition, localRotation);
        }

        /// <summary>Rents an inactive instance for setup before activation.</summary>
        public PooledInstance<T> AcquireDisabled<T>(T prefab) where T : Component
        {
            return prefabPoolCollection.AcquireDisabled(prefab);
        }

        /// <summary>Rents an inactive instance for setup before activation.</summary>
        public PooledInstance<T> AcquireDisabled<T>(T prefab, Transform parent) where T : Component
        {
            return prefabPoolCollection.AcquireDisabled(prefab, parent);
        }

        /// <summary>Rents an inactive instance for setup before activation.</summary>
        public PooledInstance<T> AcquireDisabled<T>(T prefab, Vector3 localPosition, Quaternion localRotation)
            where T : Component
        {
            return prefabPoolCollection.AcquireDisabled(prefab, localPosition, localRotation);
        }

        /// <summary>Rents an inactive instance for setup before activation.</summary>
        public PooledInstance<T> AcquireDisabled<T>(T prefab, Transform parent, Vector3 localPosition,
            Quaternion localRotation) where T : Component
        {
            return prefabPoolCollection.AcquireDisabled(prefab, parent, localPosition, localRotation);
        }

        /// <summary>Creates enough reserve objects to reach the requested total capacity.</summary>
        public void PreWarm<T>(T prefab, int capacity) where T : Component
        {
            prefabPoolCollection.PreWarm(prefab, capacity);
        }

        /// <summary>Ends the current checkout and releases the instance to its pool.</summary>
        public void Return<T>(T instance) where T : Component
        {
            prefabPoolCollection.Return(instance);
        }

        /// <summary>Clears reserve instances in every prefab pool.</summary>
        public void ClearAll()
        {
            prefabPoolCollection.ClearAll();
        }

        /// <summary>Destroys reserve instances while preserving active checkouts.</summary>
        public void Clear<T>(T prefab) where T : Component
        {
            prefabPoolCollection.Clear(prefab);
        }
    }
}
