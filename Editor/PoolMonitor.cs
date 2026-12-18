using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BFL.EditorTools
{
    public sealed class PoolMonitor : EditorWindow
    {
        private readonly List<PrefabPool> pools = new List<PrefabPool>();
        private Vector2 scroll;

        /// <summary>Opens the pool monitor window.</summary>
        [MenuItem("Window/BFL/Pool Monitor")]
        private static void Open() => GetWindow<PoolMonitor>("BFL Pool Monitor");

        /// <summary>Refreshes the live pool display.</summary>
        private void OnInspectorUpdate() => Repaint();

        /// <summary>Displays allocation policy and utilization for each observed pool.</summary>
        private void OnGUI()
        {
            PrefabPool.GetObservedPools(pools);
            if (pools.Count == 0)
                EditorGUILayout.HelpBox("Acquire or prewarm a prefab in Play Mode to see its pool.", MessageType.Info);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var pool in pools)
            {
                EditorGUILayout.ObjectField(pool.SourcePrefab, typeof(Component), true);
                string capacity = pool.MaxCapacity == int.MaxValue ? "Unlimited" : pool.MaxCapacity.ToString();
                EditorGUILayout.LabelField($"Capacity {capacity}    On-demand growth {(pool.CanExpand ? "enabled" : "disabled")}");
                EditorGUILayout.LabelField($"Active {pool.ActiveCount}    Reserve {pool.ReserveCount}    Peak {pool.PeakActive}    Created on demand {pool.CreatedOnDemand}");
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
