using System;
using UnityEngine;
using UnityEngine.Assertions;

namespace BFL
{
    /// <summary>
    /// Markup component that tracks what PrefabPool a component came from.
    /// </summary>
    [AddComponentMenu("")]
    public class PooledObject : MonoBehaviour, IPooledComponent
    {
        /// <summary>Clears parent-destruction subscriptions for the new runtime session.</summary>
        [RuntimeInitializeOnLoadMethod]
        private static void OnRuntimeLoad()
        {
            OnParentDestroyed = null;
        }

        // TODO: Replace with List-based Action implementation to prevent heavy allocations
        private static event Action<Transform> OnParentDestroyed;

        private bool isSubscribedToCallbacks;

        public PrefabPool Pool { get; private set; }

        /// <summary>Removes the parent destruction subscription.</summary>
        private void OnDestroy()
        {
            // Don't remain subscribed if we get destroyed without being returned
            UnsubscribeFromCallbacks();
        }

        /// <summary>Subscribes this checkout to parent destruction notifications.</summary>
        void IPooledComponent.OnAcquire()
        {
            SubscribeToCallbacks();
        }

        /// <summary>Unsubscribes this checkout from parent destruction notifications.</summary>
        void IPooledComponent.OnReturn()
        {
            UnsubscribeFromCallbacks();
        }

        /// <summary>Registers the parent destruction listener once.</summary>
        private void SubscribeToCallbacks()
        {
            if (!isSubscribedToCallbacks)
            {
                OnParentDestroyed += HandleOnParentDestroyed;
                isSubscribedToCallbacks = true;
            }
        }

        /// <summary>Removes the parent destruction listener if registered.</summary>
        private void UnsubscribeFromCallbacks()
        {
            if (isSubscribedToCallbacks)
            {
                OnParentDestroyed -= HandleOnParentDestroyed;
                isSubscribedToCallbacks = false;
            }
        }

        /// <summary>Returns this object when its containing parent is being destroyed.</summary>
        private void HandleOnParentDestroyed(Transform parent)
        {
            if (transform.IsChildOf(parent))
            {
                ReturnOrDestroy(gameObject);
            }
        }
        
        /// <summary>Assigns the pool that created this instance.</summary>
        internal void SetPool(PrefabPool pool)
        {
            Debug.Assert(Pool == null);
            Pool = pool;
        }

        /// <summary>
        /// Returns the given object to its pool if it is pooled
        /// or destroys it if it is not pooled.
        /// </summary>
        public static void ReturnOrDestroy(GameObject gameObject)
        {
            Assert.IsNotNull(gameObject);
            ReturnOrDestroy(gameObject.transform);
        }

        /// <summary>
        /// Returns the given object to its pool if it is pooled
        /// or destroys it if it is not pooled.
        /// </summary>
        public static void ReturnOrDestroy<T>(T instance) where T : Component
        {
            var pooledObject = instance.GetComponent<PooledObject>();
            if (pooledObject == null)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    DestroyImmediate(instance.gameObject);
                    return;
                }
#endif
                // There is no pool to return to, so simply destroy this object
                Destroy(instance.gameObject);
                return;
            }

            pooledObject.Pool.Return(instance.gameObject);
        }

        /// <summary>
        /// Notifies pooled objects that an object that pooled objects might be parented to has been destroyed,
        /// giving them a chance to return to the pool rather than be destroyed.
        ///
        /// Must be called manually from OnDestroy() on objects that are likely to have pooled objects parented to them.
        /// </summary>
        public static void NotifyParentDestroyed(GameObject parent)
        {
            OnParentDestroyed?.Invoke(parent.transform);
        }

#if UNITY_EDITOR
        /// <summary>Rejects manual installation of the runtime-only pool marker.</summary>
        private void Reset()
        {
            Debug.LogError(
                $"{nameof(PooledObject)} components should only be added to GameObjects at runtime. ({this})", this);
            DestroyImmediate(this);
        }
#endif
    }
}
