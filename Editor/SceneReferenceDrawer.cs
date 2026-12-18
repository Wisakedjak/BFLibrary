using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BFL.EditorTools
{
    [CustomPropertyDrawer(typeof(SceneReference))]
    internal sealed class SceneReferenceDrawer : PropertyDrawer
    {
        /// <summary>Reserves a second row for a scene validation message when needed.</summary>
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
            => EditorGUIUtility.singleLineHeight * (Warning(property) == null ? 1 : 3) + 2;

        /// <summary>Displays the scene asset picker, serializes the runtime path and reports build-list issues.</summary>
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            var asset = property.FindPropertyRelative("asset");
            var path = property.FindPropertyRelative("path");
            var row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            EditorGUI.BeginChangeCheck();
            var selected = EditorGUI.ObjectField(row, label, asset.objectReferenceValue, typeof(SceneAsset), false);
            if (EditorGUI.EndChangeCheck())
            {
                asset.objectReferenceValue = selected;
                path.stringValue = selected ? AssetDatabase.GetAssetPath(selected) : "";
            }
            else if (selected && !asset.hasMultipleDifferentValues && !path.hasMultipleDifferentValues)
            {
                string actual = AssetDatabase.GetAssetPath(selected);
                if (actual != path.stringValue) path.stringValue = actual;
            }
            string warning = Warning(property);
            if (warning != null)
            {
                row.y += row.height + 2;
                row.height *= 2;
                EditorGUI.HelpBox(row, warning, MessageType.Warning);
            }
            EditorGUI.EndProperty();
        }

        /// <summary>Explains missing assignments or scenes excluded from the active build list.</summary>
        private static string Warning(SerializedProperty property)
        {
            var asset = property.FindPropertyRelative("asset");
            if (asset.hasMultipleDifferentValues) return null;
            if (!asset.objectReferenceValue) return "Assign a scene asset.";
            string path = AssetDatabase.GetAssetPath(asset.objectReferenceValue);
            return SceneUtility.GetBuildIndexByScenePath(path) < 0 ? "Enable this scene in the active build scene list." : null;
        }
    }
}
