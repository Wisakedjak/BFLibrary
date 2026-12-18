using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BFL
{
    /// <summary>A scene selected in the Inspector and resolved against the running player's build list.</summary>
    [Serializable]
    public sealed class SceneReference
    {
        [SerializeField] private string path;
#if UNITY_EDITOR
        [SerializeField] private UnityEditor.SceneAsset asset;
#endif
        public string Path => path;
        public int BuildIndex => string.IsNullOrEmpty(path) ? -1 : SceneUtility.GetBuildIndexByScenePath(path);

        /// <summary>Starts loading the referenced scene, returning false if it is absent from the build.</summary>
        public bool TryLoadAsync(out AsyncOperation operation, LoadSceneMode mode = LoadSceneMode.Single)
        {
            int index = BuildIndex;
            operation = index < 0 ? null : SceneManager.LoadSceneAsync(index, mode);
            return operation != null;
        }
    }
}
