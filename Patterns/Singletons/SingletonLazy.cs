using UnityEngine;

namespace BFL
{
    /// <summary>
    /// Generic lazy singleton class, made for <see cref="MonoBehaviour">MonoBehaviours</see>.
    /// Survives scene loading and if <see cref="Instance"/> is invalid, then <see cref="Instance"/> will be created!
    /// </summary>
    /// <remarks>Inheriting classes must call base.Awake() if overriding Awake!</remarks>
    /// <typeparam name="T">Type.</typeparam>
    public abstract class SingletonLazy<T> : CustomBehaviour where T : CustomBehaviour
    {
        /// <summary>
        /// Static instance.
        /// </summary>
        public static T Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<T>();
                    if (!_instance) _instance = new GameObject(typeof(T).Name).AddComponent<T>();
                }

                return _instance;
            }    
        }
        
        private static T _instance;

        /// <summary>Preserves the selected lazy service and discards duplicates.</summary>
        protected virtual void Awake()
        {
            if (_instance && _instance != this as T)
            {
                gameObject.Destroy();
            }
            else
            {
                _instance = this as T;
                DontDestroyOnLoad(gameObject);
            }
        }
    }
}
