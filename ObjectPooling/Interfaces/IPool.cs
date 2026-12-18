using System;

namespace BFL 
{
    public interface IPool : IDisposable
    {
        int TotalCount { get; }
        int ActiveCount { get; }
        int ReserveCount { get; }
        /// <summary>Destroys reserve instances while preserving active checkouts.</summary>
        void Clear();
    }

    public interface IPool<T> : IPool where T : class
    {
        /// <summary>Rents an active instance and returns its lifetime handle.</summary>
        PooledInstance<T> Acquire();
        /// <summary>Ends the current checkout and releases the instance to its pool.</summary>
        void Return(T obj);
        /// <summary>Creates enough reserve objects to reach the requested total capacity.</summary>
        void PreWarm(int capacity);
    }
}
