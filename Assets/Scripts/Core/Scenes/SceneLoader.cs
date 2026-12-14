using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Core.Scenes
{
    /// <summary>
    /// 主线程场景服务。Load 只叠加场景，SwitchAsync 切换活动场景并回收旧场景。
    /// 所有加载都采用 Additive，避免 Unity 的 Single 模式连同常驻场景一起卸载。
    /// </summary>
    public sealed class SceneLoader
    {
        private readonly HashSet<Scene> _persistent = new();
        private bool _busy;
        private Scene _pendingLoad;

        public Scene ActiveScene => SceneManager.GetActiveScene();
        public bool IsBusy => _busy || (_pendingLoad.IsValid() && !_pendingLoad.isLoaded);

        /// <summary>按场景实例注册，重新加载的同名场景不会继承上一实例的注册。</summary>
        public bool RegisterPersistent(Scene scene)
        {
            RequireLoaded(scene);
            _persistent.RemoveWhere(item => !item.IsValid() || !item.isLoaded);
            return _persistent.Add(scene);
        }

        public bool UnregisterPersistent(Scene scene) => _persistent.Remove(scene);
        public bool IsPersistent(Scene scene) => scene.IsValid() && scene.isLoaded && _persistent.Contains(scene);

        /// <summary>接受场景名或完整的 Assets/.../*.unity 路径。</summary>
        public static Scene Find(string nameOrPath)
        {
            if (string.IsNullOrWhiteSpace(nameOrPath))
                throw new ArgumentException("场景名不能为空。", nameof(nameOrPath));

            return nameOrPath.Contains('/')
                ? SceneManager.GetSceneByPath(nameOrPath)
                : SceneManager.GetSceneByName(nameOrPath);
        }

        /// <summary>使用 Unity 同步加载入口。引擎在下一帧完成激活，需要等待就绪时使用 LoadAsync。</summary>
        public Scene Load(string nameOrPath)
        {
            RequireIdle();
            Scene scene = FindOrValidate(nameOrPath);
            if (scene.isLoaded)
                return scene;

            _pendingLoad = SceneManager.LoadScene(nameOrPath, new LoadSceneParameters(LoadSceneMode.Additive));
            return _pendingLoad;
        }

        public UniTask<Scene> LoadAsync(string nameOrPath, IProgress<float> progress = null) =>
            LoadAsync(nameOrPath, false, progress);

        /// <summary>目标就绪后才切换。重复进入当前场景时复用实例，保留所有注册过的常驻场景。</summary>
        public UniTask<Scene> SwitchAsync(string nameOrPath, IProgress<float> progress = null) =>
            LoadAsync(nameOrPath, true, progress);

        private async UniTask<Scene> LoadAsync(string nameOrPath, bool replace, IProgress<float> progress)
        {
            RequireIdle();
            _busy = true;
            try
            {
                Scene target = FindOrValidate(nameOrPath);
                if (!target.isLoaded)
                {
                    AsyncOperation load = SceneManager.LoadSceneAsync(nameOrPath, LoadSceneMode.Additive);
                    await load.ToUniTask(progress);
                    target = Find(nameOrPath);
                    RequireLoaded(target);
                }

                if (replace)
                {
                    Activate(target);
                    for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                    {
                        Scene old = SceneManager.GetSceneAt(i);
                        if (old != target && old.isLoaded && !IsPersistent(old))
                            await SceneManager.UnloadSceneAsync(old);
                    }
                }

                progress?.Report(1f);
                return target;
            }
            finally
            {
                _busy = false;
            }
        }

        public void SetActive(Scene scene)
        {
            RequireIdle();
            RequireLoaded(scene);
            Activate(scene);
        }

        public async UniTask UnloadAsync(Scene scene)
        {
            RequireIdle();
            RequireLoaded(scene);
            if (IsPersistent(scene))
                throw new InvalidOperationException($"请先取消常驻注册再卸载 {scene.name}。");
            if (SceneManager.loadedSceneCount <= 1)
                throw new InvalidOperationException("无法卸载最后一个场景。");

            _busy = true;
            try
            {
                await SceneManager.UnloadSceneAsync(scene);
            }
            finally
            {
                _busy = false;
            }
        }

        private static void Activate(Scene scene)
        {
            if (SceneManager.GetActiveScene() != scene && !SceneManager.SetActiveScene(scene))
                throw new InvalidOperationException($"无法激活场景 {scene.name}。");
        }

        private static Scene FindOrValidate(string nameOrPath)
        {
            Scene scene = Find(nameOrPath);
            if (!scene.isLoaded && !Application.CanStreamedLevelBeLoaded(nameOrPath))
                throw new ArgumentException($"无法加载场景 {nameOrPath}，请检查构建场景列表。", nameof(nameOrPath));
            return scene;
        }

        private void RequireIdle()
        {
            if (IsBusy)
                throw new InvalidOperationException("已有场景操作正在进行，请先等待它完成。");
        }

        private static void RequireLoaded(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                throw new ArgumentException("需要已加载的有效场景。", nameof(scene));
        }
    }
}
