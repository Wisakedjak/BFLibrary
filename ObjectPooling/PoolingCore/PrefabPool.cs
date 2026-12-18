
﻿using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Assertions;
using Debug = UnityEngine.Debug;

namespace BFL
{
    public abstract class PrefabPool : IPool
    {
        public Component SourcePrefab { get; protected set; }
        public int PeakActive { get; protected set; }
        public int CreatedOnDemand { get; protected set; }
        public int MaxCapacity { get; protected set; } = int.MaxValue;
        public bool CanExpand { get; protected set; } = true;
#if UNITY_EDITOR
        private static readonly List<System.WeakReference<PrefabPool>> observedPools = new List<System.WeakReference<PrefabPool>>();

        /// <summary>Fills the caller's list with live pools available to the monitor.</summary>
        public static void GetObservedPools(List<PrefabPool> results)
        {
            results.Clear();
            for (int i = observedPools.Count - 1; i >= 0; i--)
            {
                if (observedPools[i].TryGetTarget(out var pool) && pool.SourcePrefab)
                    results.Add(pool);
                else
                    observedPools.RemoveAt(i);
            }
        }

        /// <summary>Registers this pool weakly with the Editor monitor.</summary>
        protected void RegisterForInspection() => observedPools.Add(new System.WeakReference<PrefabPool>(this));
#endif
        public abstract int TotalCount { get; }
        public abstract int ActiveCount { get; }
        public abstract int ReserveCount { get; }

        /// <summary>Ends the current checkout and releases the instance to its pool.</summary>
        public abstract void Return(GameObject gameObject);
        /// <summary>Destroys reserve instances while preserving active checkouts.</summary>
        public abstract void Clear();
        /// <summary>Releases pool resources and ends tracked lifetimes.</summary>
        public abstract void Dispose();
    }

    /// <summary>
    /// A pool that creates and tracks instances of a single prefab.
    /// </summary>
    public class PrefabPool<T> : PrefabPool, IPool<T> where T : Component
    {
        public override int TotalCount => ActiveCount + ReserveCount + inTransition;
        private int inTransition;
        public override int ActiveCount => activeInstances.Count;
        public override int ReserveCount => reserveInstances.Count;

        private readonly T prefab;
        private readonly Transform poolRoot;
        private bool isDisposed;
        private Vector3 prefabScale;

        private readonly List<PooledPrefabInstance<T>> activeInstances = new List<PooledPrefabInstance<T>>();
        private readonly Stack<T> reserveInstances = new Stack<T>();

        // TODO: Replace with reusable lists
        private readonly Dictionary<GameObject, IPooledComponent[]> pooledComponentMap =
            new Dictionary<GameObject, IPooledComponent[]>();

        private readonly bool hasTrailRenderers;

        private readonly Dictionary<GameObject, TrailRenderer[]> trailRendererMap =
            new Dictionary<GameObject, TrailRenderer[]>();

        /// <summary>
        /// Create a new prefab pool. Will create a new GameObject under the root
        /// transform under which all prefab instances will be constructed
        /// </summary>
        public PrefabPool(T prefab, Transform root)
        {
            Assert.IsNotNull(prefab);
            Assert.IsNotNull(root);

            this.prefab = prefab;
            SourcePrefab = prefab;
#if UNITY_EDITOR
            RegisterForInspection();
#endif
            hasTrailRenderers = prefab.GetComponentInChildren<TrailRenderer>(true) != null;
            prefabScale = prefab.transform.localScale;

            poolRoot = new GameObject($"PrefabPool ({prefab.name})").transform;
            poolRoot.SetParent(root, worldPositionStays: false);
        }

        /// <summary>
        /// Retrieve an instance of the configured prefab from the pool, creating a new instance if necessary.
        /// Activates the instance and throws if configured capacity is exhausted.
        /// </summary>
        public PooledInstance<T> Acquire()
        {
            return Acquire(true, null, Vector3.zero, Quaternion.identity);
        }

        /// <summary>
        /// Retrieve an instance of the configured prefab from the pool, creating a new instance if necessary.
        /// Applies the requested parent and pose before optional activation.
        /// </summary>
        public PooledInstance<T> Acquire(
            bool activate,
            Transform parent, 
            Vector3 localPosition, 
            Quaternion localRotation)
        {
            if (TryAcquire(out var result, activate, parent, localPosition, localRotation))
                return result;
            throw new System.InvalidOperationException("Pool capacity exhausted. Use TryAcquire for optional spawns.");
        }

        /// <summary>Sets the total allocation budget and whether acquiring may instantiate additional objects.</summary>
        public void Configure(int maxCapacity, bool canExpand = true)
        {
            if (maxCapacity < 0 || maxCapacity < TotalCount)
                throw new System.ArgumentOutOfRangeException(nameof(maxCapacity), "Capacity must cover existing objects.");
            MaxCapacity = maxCapacity;
            CanExpand = canExpand;
        }

        /// <summary>Attempts to rent an instance without exceeding the configured budget.</summary>
        public bool TryAcquire(out PooledInstance<T> result, bool activate = true, Transform parent = null,
            Vector3 localPosition = default, Quaternion? localRotation = null)
        {
            result = null;
            Assert.IsFalse(isDisposed);
            Assert.IsNotNull(poolRoot);

            T instance = null;
            while (reserveInstances.Count > 0 && !reserveInstances.Peek()) reserveInstances.Pop();
            if (reserveInstances.Count > 0)
            {
                instance = reserveInstances.Pop();
            }
            else
            {
                if (!CanExpand) return false;
                if (TotalCount >= MaxCapacity)
                {
                    activeInstances.RemoveAll(lease => !lease.RawInstance);
                    if (TotalCount >= MaxCapacity) return false;
                }
                instance = CreateInstance();
                CreatedOnDemand++;
            }

            var pooledInstance = new PooledPrefabInstance<T>(instance, this);

            // Track the new instance and its lifecycle token
            activeInstances.Add(pooledInstance);
            PeakActive = Mathf.Max(PeakActive, ActiveCount);

            // Unparent from the disabled root and reparent to the new parent (if any)
            var instanceTransform = instance.transform;
            instanceTransform.SetParent(parent, worldPositionStays: false);
            
            // Set our new position and rotation before running OnAcquire()
            instanceTransform.localPosition = localPosition;
            instanceTransform.localRotation = localRotation ?? Quaternion.identity;

            // Run editor check to make sure no one is adding or removing IPooledComponents after acquisition
            EditorEnsurePooledComponentsMatchCachedValues(instance.gameObject);

            // Notify any IPooledComponents that they've been acquired
            var pooledComponents = pooledComponentMap[instance.gameObject];
            foreach (var component in pooledComponents)
            {
                if (component != null)
                {
                    component.OnAcquire();
                }
            }

            // Clear any old vertices from our trail renderers
            if (hasTrailRenderers)
            {
                var trailRenderers = trailRendererMap[instance.gameObject];
                foreach (var renderer in trailRenderers)
                {
                    renderer.Clear();
                }
            }

            if (activate)
            {
                pooledInstance.Instance.gameObject.SetActive(true);    
            }
            
            result = pooledInstance;
            return true;
        }

        /// <summary>Ends the current checkout and releases the instance to its pool.</summary>
        public override void Return(GameObject gameObject)
        {
            Assert.IsNotNull(gameObject);
            var instance = gameObject.GetComponent<T>();
            Assert.IsNotNull(instance);

            Return(instance);
        }

        /// <summary>Ends the current checkout and releases the instance to its pool.</summary>
        public void Return(T instance)
        {
            if (isDisposed || poolRoot == null)
            {
                // We can't return this instance to our pool -- just destroy it
                Object.Destroy(instance.gameObject);
                return;
            }

            Assert.IsNotNull(instance);

            if (reserveInstances.Contains(instance))
            {
                // Someone else has already returned this object
                return;
            }

#if UNITY_ASSERTIONS
            // Check that this is the right pool to be returning to
            var pooledObjectForAssertions = instance.GetComponent<PooledObject>();
            Assert.IsNotNull(
                pooledObjectForAssertions,
                $"Component {instance} cannot be returned as it was not instantiated by a pool.");
            Assert.AreEqual(
                this,
                pooledObjectForAssertions.Pool,
                $"Component {instance} cannot be returned as it was instantiated by a different pool.");
            Assert.AreEqual(
                prefab.GetType(),
                instance.GetType(),
                $"Component {instance} cannot be returned as it is of type {instance.GetType()}, but this pool expects type {prefab.GetType()}.");
#endif

            int instanceIndex = -1;
            for (int i = activeInstances.Count - 1; i >= 0; i--)
            {
                if (activeInstances[i].RawInstance == instance)
                {
                    instanceIndex = i;
                    break;
                }
            }

            if (instanceIndex < 0)
                throw new System.InvalidOperationException("The instance is not active in this pool.");

            var pooledInstance = activeInstances[instanceIndex];
            activeInstances.RemoveAt(instanceIndex);
            inTransition++;
            try
            {
                FinishReturn(instance, pooledInstance);
            }
            finally { inTransition--; }
        }

        /// <summary>Runs return callbacks and transfers the checkout into reserve.</summary>
        private void FinishReturn(T instance, PooledPrefabInstance<T> pooledInstance)
        {
            // Notify any IPooledComponents that they're being returned
            var pooledComponents = pooledComponentMap[instance.gameObject];
            foreach (var component in pooledComponents)
            {
                if (component != null)
                {
                    component.OnReturn();
                }
            }

            // Disable the object again so we don't pay additional costs for reparenting (e.g. recalculating UI layouts)
            instance.gameObject.SetActive(false);

            // Reparent under the disabled root and reset scale
            instance.transform.SetParent(poolRoot, false);
            instance.transform.localScale = prefabScale;

            if (pooledInstance.IsValid)
            {
                reserveInstances.Push(instance);

                // Mark that this lifecycle has ended
                ((IPooledLifetime)pooledInstance).MarkInvalid();
            }
        }

        /// <summary>
        /// Allocates new instances of the prefab until we have at least the specified capacity spawned.
        /// </summary>
        /// <param name="capacity"></param>
        public void PreWarm(int capacity)
        {
            Assert.IsFalse(isDisposed);
            if (capacity < 0 || capacity > MaxCapacity)
                throw new System.ArgumentOutOfRangeException(nameof(capacity));

            while (TotalCount < capacity)
            {
                reserveInstances.Push(CreateInstance());
            }
        }

        /// <summary>
        /// Destroys all instances of the prefab that are not currently acquired by an external system.
        /// </summary>
        public override void Clear()
        {
            foreach (var instance in reserveInstances)
            {
                pooledComponentMap.Remove(instance.gameObject);

                if (hasTrailRenderers)
                {
                    trailRendererMap.Remove(instance.gameObject);
                }

                Object.Destroy(instance.gameObject);
            }

            reserveInstances.Clear();
        }

        /// <summary>Releases pool resources and ends tracked lifetimes.</summary>
        public override void Dispose()
        {
            if (isDisposed)
            {
                return;
            }

            if (poolRoot)
            {
                Object.Destroy(poolRoot.gameObject);
            }

            foreach (var lease in activeInstances)
                ((IPooledLifetime)lease).MarkInvalid();
            activeInstances.Clear();
            SourcePrefab = null;
            reserveInstances.Clear();
            pooledComponentMap.Clear();

            isDisposed = true;
        }

        /// <summary>Clones the prefab and caches its pooling callbacks and trail renderers.</summary>
        private T CreateInstance()
        {
            if (prefab == null)
            {
                Debug.LogError("Cannot instantiate pooled element for null prefab.");
                return null;
            }

            // Instantiate the instance, allowing Awake() and Start() to run
            T instance;
            inTransition++;
            try { instance = Object.Instantiate(prefab, poolRoot); }
            finally { inTransition--; }
            instance.gameObject.SetActive(false);

            var pooledObject = instance.gameObject.AddComponent<PooledObject>();
            pooledObject.SetPool(this);

            pooledComponentMap[instance.gameObject] = instance.GetComponentsInChildren<IPooledComponent>(true);

            if (hasTrailRenderers)
            {
                trailRendererMap[instance.gameObject] = instance.GetComponentsInChildren<TrailRenderer>(true);
            }

            return instance;
        }

        /// <summary>Checks the instance's pooled component count against its creation-time cache.</summary>
        [Conditional("UNITY_EDITOR")]
        private void EditorEnsurePooledComponentsMatchCachedValues(GameObject instance)
        {
            var pooledComponents = instance.GetComponentsInChildren<IPooledComponent>(true);
            var cachedPooledComponentCount = pooledComponentMap[instance].Length;
            if (cachedPooledComponentCount != pooledComponents.Length)
            {
                Debug.LogError(
                    $"Pooled instance {instance} has a different number of {nameof(IPooledComponent)} instances ({pooledComponents.Length}) than its prefab ({cachedPooledComponentCount}).\n" +
                    $"Adding or removing {nameof(IPooledComponent)}s at runtime is not currently supported.");
            }
        }
    }
}
