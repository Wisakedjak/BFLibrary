using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BFL
{
    public interface IPoolCollection
    {
        /// <summary>Rents an active instance and returns its lifetime handle.</summary>
        PooledInstance<T> Acquire<T>(T prefab) where T : Component;
        /// <summary>Rents an active instance and returns its lifetime handle.</summary>
        PooledInstance<T> Acquire<T>(T prefab, Transform parent) where T : Component;
        /// <summary>Rents an active instance and returns its lifetime handle.</summary>
        PooledInstance<T> Acquire<T>(T prefab, Vector3 localPosition, Quaternion localRotation) where T : Component;
        /// <summary>Rents an active instance and returns its lifetime handle.</summary>
        PooledInstance<T> Acquire<T>(T prefab, Transform parent, Vector3 localPosition, Quaternion localRotation) where T : Component;
        /// <summary>Rents an inactive instance for setup before activation.</summary>
        PooledInstance<T> AcquireDisabled<T>(T prefab) where T : Component;
        /// <summary>Rents an inactive instance for setup before activation.</summary>
        PooledInstance<T> AcquireDisabled<T>(T prefab, Transform parent) where T : Component;
        /// <summary>Rents an inactive instance for setup before activation.</summary>
        PooledInstance<T> AcquireDisabled<T>(T prefab, Vector3 localPosition, Quaternion localRotation) where T : Component; 
        /// <summary>Rents an inactive instance for setup before activation.</summary>
        PooledInstance<T> AcquireDisabled<T>(T prefab, Transform parent, Vector3 localPosition, Quaternion localRotation) where T : Component;

        /// <summary>Creates enough reserve objects to reach the requested total capacity.</summary>
        void PreWarm<T>(T prefab, int capacity) where T : Component;
        /// <summary>Ends the current checkout and releases the instance to its pool.</summary>
        void Return<T>(T instance) where T : Component;
        /// <summary>Clears reserve instances in every prefab pool.</summary>
        void ClearAll();
        /// <summary>Destroys reserve instances while preserving active checkouts.</summary>
        void Clear<T>(T prefab) where T : Component;
    }
}
