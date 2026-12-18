using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Assertions;

namespace BFL
{
    /// <summary>
    /// A collection of pools that creates and tracks instances of multiple prefabs.
    /// </summary>
    public class PrefabPoolCollection : IPoolCollection, IDisposable
    {
        private readonly Dictionary<Component, PrefabPool> prefabPools = new Dictionary<Component, PrefabPool>();

        private readonly Transform root;
        private bool isDisposed;

        /// <summary>
        /// Create a PrefabPoolCollection using the provided transform as the parent for all inactive prefab instances.
        /// </summary>
        public PrefabPoolCollection(Transform root)
        {
            this.root = root;
        }

        /// <summary>
        /// Create a PrefabPoolCollection using a root-level transform as the parent for all inactive prefab instances. 
        /// </summary>
        public PrefabPoolCollection(string rootName, bool dontDestroyOnLoad = false)
        {
            var rootObject = new GameObject($"Pool Collection ({rootName})");
            if (dontDestroyOnLoad)
            {
                GameObject.DontDestroyOnLoad(rootObject);
            }

            this.root = rootObject.transform;
        }

        #region Public API

        /// <summary>Sets the allocation policy for a single prefab in this collection.</summary>
        public void Configure<T>(T prefab, int maxCapacity, bool canExpand = true) where T : Component
            => GetOrCreatePool(prefab).Configure(maxCapacity, canExpand);

        /// <summary>Attempts an optional spawn and returns false when the prefab budget is exhausted.</summary>
        public bool TryAcquire<T>(T prefab, out PooledInstance<T> result, bool activate = true,
            Transform parent = null, Vector3 localPosition = default, Quaternion? localRotation = null) where T : Component
            => GetOrCreatePool(prefab).TryAcquire(out result, activate, parent, localPosition, localRotation);

        /// <summary>Rents an active instance and returns its lifetime handle.</summary>
        public PooledInstance<T> Acquire<T>(T prefab) where T : Component
        {
            return Acquire(prefab, null, Vector3.zero, Quaternion.identity);
        }

        /// <summary>Rents an active instance and returns its lifetime handle.</summary>
        public PooledInstance<T> Acquire<T>(T prefab, Transform parent) where T : Component
        {
            return Acquire(prefab, parent, Vector3.zero, Quaternion.identity);
        }

        /// <summary>Rents an active instance and returns its lifetime handle.</summary>
        public PooledInstance<T> Acquire<T>(T prefab, Vector3 localPosition, Quaternion localRotation)
            where T : Component
        {
            return Acquire(prefab, null, localPosition, localRotation);
        }

        /// <summary>Rents an active instance and returns its lifetime handle.</summary>
        public PooledInstance<T> Acquire<T>(T prefab, Transform parent, Vector3 localPosition, Quaternion localRotation)
            where T : Component
        {
            return AcquireInternal(prefab, true, parent, localPosition, localRotation);
        }

        /// <summary>Rents an inactive instance for setup before activation.</summary>
        public PooledInstance<T> AcquireDisabled<T>(T prefab) where T : Component
        {
            return AcquireDisabled(prefab, null, Vector3.zero, Quaternion.identity);
        }

        /// <summary>Rents an inactive instance for setup before activation.</summary>
        public PooledInstance<T> AcquireDisabled<T>(T prefab, Transform parent) where T : Component
        {
            return AcquireDisabled(prefab, parent, Vector3.zero, Quaternion.identity);
        }

        /// <summary>Rents an inactive instance for setup before activation.</summary>
        public PooledInstance<T> AcquireDisabled<T>(T prefab, Vector3 localPosition, Quaternion localRotation)
            where T : Component
        {
            return AcquireDisabled(prefab, null, localPosition, localRotation);
        }

        /// <summary>Rents an inactive instance for setup before activation.</summary>
        public PooledInstance<T> AcquireDisabled<T>(T prefab, Transform parent, Vector3 localPosition,
            Quaternion localRotation) where T : Component
        {
            return AcquireInternal(prefab, false, parent, localPosition, localRotation);
        }

        /// <summary>Creates enough reserve objects to reach the requested total capacity.</summary>
        public void PreWarm<T>(T prefab, int capacity) where T : Component
        {
            Assert.IsFalse(isDisposed);
            if (prefab == null)
            {
                Debug.LogWarning($"Canont prewarm a pool with a null prefab.");
                return;
            }

            var pool = GetOrCreatePool(prefab);
            pool.PreWarm(capacity);
        }

        /// <summary>Ends the current checkout and releases the instance to its pool.</summary>
        public void Return<T>(T instance) where T : Component
        {
            // Returning doesn't actually require any data from PrefabPoolCollection,
            // but is included here so that Acquire() and Return() are accessible from the same API
            PooledObject.ReturnOrDestroy(instance);
        }

        /// <summary>
        /// Destroys all instances of all prefabs that are not currently acquired by an external system.
        /// </summary>
        public void ClearAll()
        {
            foreach (var pool in prefabPools.Values)
            {
                pool.Clear();
            }
        }

        /// <summary>
        /// Destroys all instances of the prefab that are not currently acquired by an external system.
        /// </summary>
        public void Clear<T>(T prefab) where T : Component
        {
            if (prefabPools.TryGetValue(prefab, out var pool))
            {
                pool.Clear();
            }
        }

        /// <summary>Releases pool resources and ends tracked lifetimes.</summary>
        public void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            foreach (var pool in prefabPools.Values)
            {
                pool.Dispose();
            }

            prefabPools.Clear();

            isDisposed = true;
        }

        #endregion

        #region Internals

        /// <summary>Resolves the prefab pool and rents an instance with the requested pose and activation.</summary>
        private PooledInstance<T> AcquireInternal<T>(T prefab,
            bool activate, 
            Transform parent, 
            Vector3 localPosition,
            Quaternion localRotation) where T : Component
        {
            if (prefab == null)
            {
                Debug.LogError("Cannot create a pool for a null prefab.");
                return null;
            }

            Assert.IsFalse(isDisposed);

            var pool = GetOrCreatePool(prefab);
            var pooledInstance = pool.Acquire(activate, parent, localPosition, localRotation);

            return pooledInstance;
        }

        #endregion

        #region Helpers

        /// <summary>Returns the existing pool for a prefab or creates it under the collection root.</summary>
        private PrefabPool<T> GetOrCreatePool<T>(T prefab) where T : Component
        {
            if (isDisposed) throw new ObjectDisposedException(nameof(PrefabPoolCollection));
            if (!prefab) throw new ArgumentNullException(nameof(prefab));
            if (!prefabPools.TryGetValue(prefab, out var pool))
            {
                pool = new PrefabPool<T>(prefab, root);
                prefabPools[prefab] = pool;
            }

            return (PrefabPool<T>)pool;
        }

        #endregion
    }
}
