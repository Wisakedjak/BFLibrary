using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BFL
{
    public static class SaveLoadSystem
    {
        /// <summary>
        /// Saves any serialized class on the specified savepath.
        /// </summary>
        public static void Save<T>(this T save, string savePath)
            where T : class
        {
            if (save == null) throw new ArgumentNullException(nameof(save));
            if (string.IsNullOrEmpty(savePath)) throw new ArgumentException("A save key is required.", nameof(savePath));
            var data = JsonUtility.ToJson(save);
            PlayerPrefs.SetString(savePath, data);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Loads and returns the saved class on the specified savepath.
        /// If no save is found, it will return a new instance of the class.
        /// </summary>
        /// <returns>Loaded serialized save class</returns>
        public static T Load<T>(string path) where T : class, new()
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("A save key is required.", nameof(path));
            if (PlayerPrefs.HasKey(path))
                return JsonUtility.FromJson<T>(PlayerPrefs.GetString(path)) ?? throw new FormatException("Empty save data.");

            var data = new T();
            data.Save(path);
            return data;
        }

        /// <summary>Loads legacy two-type-argument calls using a string key.</summary>
        [Obsolete("Use Load<T>(string path).")]
        public static T Load<T, TSt>(TSt path) where T : class, new()
        {
            if (!(path is string key)) throw new ArgumentException("A string key is required.", nameof(path));
            return Load<T>(key);
        }
    }
}
