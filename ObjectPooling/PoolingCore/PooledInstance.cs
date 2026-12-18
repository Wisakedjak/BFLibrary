using System;
using UnityEngine;
using UnityEngine.Assertions;

namespace BFL
{
    internal interface IPooledLifetime
    {
        bool IsValid { get; }
        /// <summary>Marks this checkout as ended.</summary>
        void MarkInvalid();
    }

    /// <summary>
    /// Wrapper class that is returned from the pool to represent a single pooled lifetime of an object.
    /// When the object is returned to the pool, this wrapper will get disposed and marked as invalid.
    /// </summary>
    public abstract class PooledInstance : IPooledLifetime
    {
        private readonly IPool pool;
        public IPool Pool => pool;

        private bool isValid;
        public virtual bool IsValid => isValid;

        /// <summary>Creates a handle for one checkout from the given pool.</summary>
        public PooledInstance(IPool pool)
        {
            Debug.Assert(pool != null);
            this.pool = pool;
            isValid = true;
        }

        // Explicitly implement the IPooledLifetime interface so this has to be called very intentionally
        /// <summary>Marks this checkout as ended.</summary>
        void IPooledLifetime.MarkInvalid()
        {
            Assert.IsTrue(isValid);
            isValid = false;
        }

        // Implicitly convert pooled instances to bools by comparing against null. This matches Unity's 
        // default behavior when casting a UnityEngine.Object to a bool
        /// <summary>Tests whether the handle represents a live checkout.</summary>
        public static implicit operator bool(PooledInstance pooledInstance)
        {
            return pooledInstance != null;
        }

        // Mirror Unity's default behavior where comparing against null can be used to check if an object is still valid or not
        /// <summary>Compares checkout identities with Unity-style null semantics.</summary>
        public static bool operator ==(PooledInstance x, PooledInstance y) => CompareInstances(x, y);

        /// <summary>Compares checkout identities with Unity-style null semantics.</summary>
        public static bool operator !=(PooledInstance x, PooledInstance y) => !CompareInstances(x, y);

        /// <summary>Tests equality using the same semantics as the type's comparison contract.</summary>
        public override bool Equals(System.Object obj)
        {
            return ReferenceEquals(this, obj);
        }

        /// <summary>Returns a hash consistent with Equals.</summary>
        public override int GetHashCode()
        {
            return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
        }

        /// <summary>Compares handles by identity and treats an invalid handle as null.</summary>
        private static bool CompareInstances(PooledInstance x, PooledInstance y)
        {
            if (ReferenceEquals(x, y))
            {
                // These are either both null or are the same object
                return true;
            }

            if (ReferenceEquals(null, x))
            {
                // x is null -- check if y is invalid (and thus should return true when compared to null)
                return !y.IsValid;
            }

            if (ReferenceEquals(null, y))
            {
                // y is null -- check if x is invalid (and thus should return true when compared to null)
                return !x.IsValid;
            }

            // Neither are null -- actually invoke standard equality comparison
            // (It's expected that this should return false, since we failed the ReferenceEquals
            // check at the top of the function.)
            return x.Equals(y);
        }
    }

    /// <summary>
    /// Wrapper class that is returned from the pool to represent a single pooled lifetime of an object instance.
    /// When the instance is returned to the pool, this wrapper will get disposed and marked as invalid.
    /// </summary>
    public class PooledInstance<T> : PooledInstance where T : class
    {
        private readonly T instance;

        public T Instance
        {
            get
            {
                if (IsValid)
                {
                    return instance;
                }

                throw new InvalidOperationException(
                    $"Attempting to retrieve instance {instance} from {nameof(PooledInstance)} that is no longer valid.");
            }
        }

        /// <summary>Creates a handle for one checkout from the given pool.</summary>
        public PooledInstance(T instance, IPool pool) : base(pool)
        {
            Assert.IsNotNull(instance);
            this.instance = instance;
        }

        /// <summary>Returns the backing reference without checking its lifetime.</summary>
        protected T GetRawInstance() => instance;

        // Implicitly convert pooled instances to their backing type so that users can assign directly
        // to the backing type if they want to. (This will deprive them of access to checking if their instance
        // is still valid or if something has returned it to the pool, however.)
        /// <summary>Resolves a valid handle to its object or null.</summary>
        public static implicit operator T(PooledInstance<T> pooledInstance)
        {
            if (pooledInstance != null)
            {
                return pooledInstance.Instance;
            }

            return null;
        }


    }

    /// <summary>
    /// Wrapper class that is returned from the pool to represent a single pooled lifetime of a prefab instance.
    /// When the instance is returned to the pool, this wrapper will get disposed and marked as invalid.
    /// </summary>
    public class PooledPrefabInstance<T> : PooledInstance<T> where T : UnityEngine.Object
    {
        // If our instance gets destroyed, mark ourselves as invalid
        // Must be performed in here rather than the more generic PooledInstance
        // to invoke UnityEngine.Object's special comparison to null
        public override bool IsValid => base.IsValid && GetRawInstance() != null;

        public T RawInstance => GetRawInstance();

        /// <summary>Creates a checkout handle that also detects destruction of its Unity object.</summary>
        public PooledPrefabInstance(T instance, IPool pool) : base(instance, pool)
        {
        }
    }
}
