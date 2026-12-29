using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.Pool;

namespace Core.Pooling
{
    /// <summary>
    /// Keyless auto-recycling VFX pool: one pool per prefab, instances return themselves
    /// via VfxRecycler once their particles finish, so callers never need to release.
    /// </summary>
    public static class VfxPool
    {
        static readonly Dictionary<GameObject, ObjectPool<GameObject>> pools = new();
        static Transform? root;

        static Transform Root => root != null ? root : root = CreateRoot();

        public static GameObject? Spawn(GameObject? prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;
            var obj = GetPool(prefab).Get();
            obj.transform.SetPositionAndRotation(position, rotation);
            return obj;
        }

        public static void Release(GameObject prefab, GameObject obj) => GetPool(prefab).Release(obj);

        static ObjectPool<GameObject> GetPool(GameObject prefab)
        {
            if (pools.TryGetValue(prefab, out var pool)) return pool;

            pool = new ObjectPool<GameObject>(
                createFunc: () =>
                {
                    var obj = UnityEngine.Object.Instantiate(prefab, Root);
                    // Defensive for arbitrary prefabs; pooled copies must only be recycled by VfxRecycler.
                    foreach (var ps in obj.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        var main = ps.main;
                        main.stopAction = ParticleSystemStopAction.None;
                    }
                    var recycler = obj.GetComponent<VfxRecycler>();
                    if (recycler == null) recycler = obj.AddComponent<VfxRecycler>();
                    recycler.Init(prefab);
                    return obj;
                },
                actionOnGet: obj => obj.SetActive(true),
                actionOnRelease: obj => obj.SetActive(false),
                actionOnDestroy: UnityEngine.Object.Destroy,
                defaultCapacity: 4,
                maxSize: 32
            );
            pools.Add(prefab, pool);
            return pool;
        }

        static Transform CreateRoot()
        {
            var go = new GameObject("VfxPool");
            UnityEngine.Object.DontDestroyOnLoad(go);
            return go.transform;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            pools.Clear();
            root = null;
        }
    }

    public sealed class VfxRecycler : MonoBehaviour
    {
        const float PollInterval = 0.25f;

        GameObject? prefab;
        ParticleSystem? particles;
        float duration;
        CancellationTokenSource? recycleCts;

        public void Init(GameObject prefab)
        {
            this.prefab = prefab;
            particles = GetComponent<ParticleSystem>();
            duration = particles != null
                ? Mathf.Max(particles.main.duration, particles.main.startLifetime.constantMax)
                : 1f;
            // AddComponent ran OnEnable before Init could assign prefab/particles.
            if (isActiveAndEnabled) BeginCycle();
        }

        void OnEnable()
        {
            if (prefab != null) BeginCycle();
        }

        void BeginCycle()
        {
            if (particles != null) particles.Play(false);
            DisposeCts();
            recycleCts = new CancellationTokenSource();
            _ = ReleaseWhenDeadAsync(recycleCts.Token);
        }

        void OnDisable() => DisposeCts();

        void OnDestroy() => DisposeCts();

        void DisposeCts()
        {
            recycleCts?.Cancel();
            recycleCts?.Dispose();
            recycleCts = null;
        }

        async Awaitable ReleaseWhenDeadAsync(CancellationToken ct)
        {
            try
            {
                float minEndTime = Time.time + duration;
                while (Time.time < minEndTime)
                    await Awaitable.WaitForSecondsAsync(PollInterval, ct);
                while (particles != null && particles.IsAlive(true))
                    await Awaitable.WaitForSecondsAsync(PollInterval, ct);
                VfxPool.Release(prefab!, gameObject); // prefab set in Init() before pooling; never null here
            }
            catch (OperationCanceledException) { }
        }
    }
}
