using System;
using System.Collections.Generic;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace Core.AssetLoading
{
    /// <summary>
    /// SceneLoader is a utility class for loading and unloading scenes asynchronously using Unity's Addressables system.
    /// It manages a queue of scene loading and unloading operations to ensure that only one operation is performed at a time.
    /// </summary>
    public class SceneLoader
    {
        private bool _busy;
        private readonly Queue<Action> _pending = new();

        public void LoadAsync(AssetReferenceScene sceneReference, LoadSceneMode mode,
            Action<AsyncOperationHandle<SceneInstance>> onLoaded, Action<string> onFailed = null)
        {
            Enqueue(() =>
            {
                AsyncOperationHandle<SceneInstance> handle = sceneReference.LoadSceneAsync(mode);
                handle.Completed += op =>
                {
                    if (op.Status == AsyncOperationStatus.Succeeded)
                    {
                        onLoaded?.Invoke(op);
                    }
                    else
                    {
                        onFailed?.Invoke(op.OperationException?.Message ?? "unknown error");
                    }

                    CompleteCurrentAndRunNext();
                };
            });
        }

        public void UnloadAsync(AsyncOperationHandle<SceneInstance> handle, Action onUnloaded = null)
        {
            Enqueue(() =>
            {
                Addressables.UnloadSceneAsync(handle).Completed += _ =>
                {
                    onUnloaded?.Invoke();
                    CompleteCurrentAndRunNext();
                };
            });
        }

        private void Enqueue(Action operation)
        {
            _pending.Enqueue(operation);
            TryRunNext();
        }

        private void TryRunNext()
        {
            if (_busy || _pending.Count == 0)
            {
                return;
            }

            _busy = true;
            Action next = _pending.Dequeue();
            next();
        }

        private void CompleteCurrentAndRunNext()
        {
            _busy = false;
            TryRunNext();
        }
    }
}