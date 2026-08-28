using UnityEditor;
using UnityEngine;

namespace Core.EntityPrefabs.Editor
{
    /// <summary>
    /// Custom editor for <see cref="EntityPrefabCatalogAsset"/> that displays the entries in a read-only list and
    /// provides a button to rebuild the catalog.
    /// </summary>
    [CustomEditor(typeof(EntityPrefabCatalogAsset))]
    public class EntityPrefabCatalogAssetEditor : UnityEditor.Editor
    {
        private SerializedProperty _label;
        private SerializedProperty _keysPath;
        private SerializedProperty _keysNamespace;
        private SerializedProperty _entries;

        private void OnEnable()
        {
            _label = serializedObject.FindProperty("entitiesLabel");
            _keysPath = serializedObject.FindProperty("generatedKeysPath");
            _keysNamespace = serializedObject.FindProperty("generatedKeysNamespace");
            _entries = serializedObject.FindProperty("entries");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(_label);
            EditorGUILayout.PropertyField(_keysPath);
            EditorGUILayout.PropertyField(_keysNamespace);
            EditorGUILayout.Space();

            EditorGUILayout.LabelField($"Entries ({_entries.arraySize})", EditorStyles.boldLabel);
            for (int i = 0; i < _entries.arraySize; i++)
            {
                SerializedProperty row = _entries.GetArrayElementAtIndex(i);
                string key = row.FindPropertyRelative("key").stringValue;
                string guid = row.FindPropertyRelative("prefabGuid").stringValue;
                string group = row.FindPropertyRelative("group").stringValue;

                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField("Key", key);
                    EditorGUILayout.LabelField("Group", group);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField("GUID", guid);
                        if (GUILayout.Button("Select", GUILayout.Width(60)))
                        {
                            string path = AssetDatabase.GUIDToAssetPath(guid);
                            Object asset = AssetDatabase.LoadAssetAtPath<Object>(path);
                            if (asset != null)
                            {
                                EditorGUIUtility.PingObject(asset);
                                Selection.activeObject = asset;
                            }
                            else
                            {
                                Debug.LogWarning($"No asset for GUID {guid} - rebuild the catalog.");
                            }
                        }
                    }
                }
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("Rebuild Entity Prefab Catalog"))
            {
                EntityPrefabCatalogBuilder.Rebuild();
            }

            serializedObject.ApplyModifiedProperties();
        }
    }
}