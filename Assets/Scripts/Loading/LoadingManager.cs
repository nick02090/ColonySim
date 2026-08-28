using Core.AssetLoading;
using UnityEngine;

namespace ColonySim.Loading
{
    /// <summary>
    /// Owns the persistent Loading scene. Today just loads the starting map
    /// through MapLoader; will grow to run the host/join flow before
    /// handing off to a map load.
    /// </summary>
    public class LoadingManager : MonoBehaviour
    {
        [SerializeField] private AssetReferenceScene startingMap;

        private MapLoader _mapLoader;

        private void Awake()
        {
            _mapLoader = new MapLoader(new SceneLoader());
        }

        private void Start()
        {
            _mapLoader.LoadMap(
                startingMap,
                () => Debug.Log("LoadingManager: map loaded."),
                error => Debug.LogError($"LoadingManager: failed to load map ({error})."));
        }
    }
}