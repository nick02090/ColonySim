using System;
using UnityEditor;
using UnityEngine.AddressableAssets;
using Object = UnityEngine.Object;

namespace Core.AssetLoading
{
    /// <summary>
    /// AssetReferenceScene is a specialized AssetReference for referencing scene assets in Unity's Addressables system.
    /// </summary>
    [Serializable]
    public class AssetReferenceScene : AssetReference
    {
        public override bool ValidateAsset(Object obj)
        {
#if UNITY_EDITOR
            return obj is SceneAsset;
#else
            return true;
#endif
        }

        public override bool ValidateAsset(string path)
        {
#if UNITY_EDITOR
            return AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(SceneAsset);
#else
            return true;
#endif
        }
    }
}