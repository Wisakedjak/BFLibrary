using System;
using System.Collections.Generic;
using UnityEngine;

namespace BFL
{
    internal static class VariableSession
    {
        internal static int Generation { get; private set; }

        /// <summary>Starts a fresh runtime session even when domain reload is disabled.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Begin() => Generation++;
    }

    /// <summary>A typed asset with an Inspector default and a separate observable runtime value.</summary>
    public abstract class GameVariable<T> : ScriptableObject
    {
        [SerializeField] private T initialValue;
        [NonSerialized] private int generation = -1;
        [NonSerialized] private T current;
        private Action<T,T> changed;

        public event Action<T,T> Changed
        {
            add { EnsureSession(); changed += value; }
            remove { EnsureSession(); changed -= value; }
        }

        public T Value
        {
            get { EnsureSession(); return current; }
            set
            {
                EnsureSession();
                if (EqualityComparer<T>.Default.Equals(current, value)) return;
                var previous = current;
                current = value;
                changed?.Invoke(previous, value);
            }
        }

        /// <summary>Restores the serialized initial value and notifies listeners if the value changed.</summary>
        public void ResetValue() => Value = initialValue;

        /// <summary>Initializes session state without modifying serialized asset data.</summary>
        private void EnsureSession()
        {
            if (generation == VariableSession.Generation) return;
            current = initialValue;
            changed = null;
            generation = VariableSession.Generation;
        }
    }
}
