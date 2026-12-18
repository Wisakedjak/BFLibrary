using System.Collections.Generic;

namespace BFL
{
    public static class GlobalVariableSystem
    {

        private static readonly object lockObject = new object();
        private static readonly Dictionary<string, object> variablesDictionary = new Dictionary<string, object>();

        /// <summary>
        /// The snapshot of the key-value storage (dictionary).
        /// </summary>
        /// <value>Gets a snapshot of the variables dictionary</value>
        public static Dictionary<string, object> VariablesDictionary => GetAll();

        /// <summary>
        /// Retrieves all global variables.
        /// </summary>
        /// <returns>The global variables dictionary object.</returns>
        public static Dictionary<string, object> GetAll()
        {
            lock (lockObject) return new Dictionary<string, object>(variablesDictionary);
        }

        /// <summary>
        /// Gets a variable and casts it to the provided type argument.
        /// </summary>
        /// <typeparam name="T">The type of the variable</typeparam>
        /// <param name="key">The variable key</param>
        /// <returns>The casted variable value</returns>
        public static T Get<T>(string key)
        {
            return TryGet<T>(key, out var value) ? value : default;
        }

        /// <summary>Attempts a typed read and returns false for missing or incompatible values.</summary>
        public static bool TryGet<T>(string key, out T value)
        {
            lock (lockObject)
            {
                if (variablesDictionary.TryGetValue(key, out var stored))
                {
                    if (stored is T typed)
                    {
                        value = typed;
                        return true;
                    }
                    if (stored == null && default(T) is null)
                    {
                        value = default;
                        return true;
                    }
                }
                value = default;
                return false;
            }
        }

        /// <summary>
        /// Sets the variable, the existing value gets overridden.
        /// </summary>
        /// <remarks>It uses a lock under the hood to ensure consistensy between threads</remarks>
        /// <param name="key">The variable name/key</param>
        /// <param name="value">The variable value</param>
        public static void Set(string key, object value)
        {
            lock (lockObject)
            {
                variablesDictionary[key] = value;
            }
        }

    }
}
