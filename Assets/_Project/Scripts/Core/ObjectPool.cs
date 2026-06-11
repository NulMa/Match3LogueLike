using System;
using UnityEngine;
using UnityEngine.Pool;

namespace Match3.Core
{
    public class ObjectPool<T> where T : Component
    {
        private readonly UnityEngine.Pool.ObjectPool<T> _pool;

        public ObjectPool(
            Func<T> createFunc,
            Action<T> onGet = null,
            Action<T> onRelease = null,
            Action<T> onDestroy = null,
            int defaultCapacity = 10,
            int maxSize = 200)
        {
            _pool = new UnityEngine.Pool.ObjectPool<T>(
                createFunc,
                obj =>
                {
                    if (obj == null) return;
                    obj.gameObject.SetActive(true);
                    onGet?.Invoke(obj);
                },
                obj =>
                {
                    if (obj == null) return;
                    obj.gameObject.SetActive(false);
                    onRelease?.Invoke(obj);
                },
                obj =>
                {
                    if (obj == null) return;
                    UnityEngine.Object.Destroy(obj.gameObject);
                    onDestroy?.Invoke(obj);
                },
                collectionCheck: true,
                defaultCapacity: defaultCapacity,
                maxSize: maxSize
            );
        }

        public T Get() => _pool.Get();
        public void Release(T item) => _pool.Release(item);
        public int CountActive => _pool.CountActive;
        public int CountInactive => _pool.CountInactive;
    }
}
