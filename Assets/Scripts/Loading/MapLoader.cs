using System;
using Core.AssetLoading;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace ColonySim.Loading
{
    /// <summary>
    /// MapLoader is a utility class for managing the loading and unloading of map scenes.
    /// </summary>
    public class MapLoader
    {
        private readonly SceneLoader _sceneLoader;
        private AsyncOperationHandle<SceneInstance>? _currentMap;

        public MapLoader(SceneLoader sceneLoader)
        {
            _sceneLoader = sceneLoader;
        }

        public void LoadMap(AssetReferenceScene map, Action onLoaded = null, Action<string> onFailed = null)
        {
            if (_currentMap.HasValue)
            {
                AsyncOperationHandle<SceneInstance> previous = _currentMap.Value;
                _currentMap = null;
                _sceneLoader.UnloadAsync(previous, () => LoadNewMap(map, onLoaded, onFailed));
            }
            else
            {
                LoadNewMap(map, onLoaded, onFailed);
            }
        }

        private void LoadNewMap(AssetReferenceScene map, Action onLoaded, Action<string> onFailed)
        {
            _sceneLoader.LoadAsync(map, LoadSceneMode.Additive, handle =>
            {
                _currentMap = handle;
                onLoaded?.Invoke();
            }, onFailed);
        }
    }
}