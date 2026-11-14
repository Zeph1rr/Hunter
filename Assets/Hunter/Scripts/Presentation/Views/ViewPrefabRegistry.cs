using UnityEngine;

namespace Hunter.Presentation.Views
{
    /// <summary>
    /// Сопоставляет ViewId и prefab представления. Индекс в массиве равен ViewId.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter/View Prefab Registry", fileName = "ViewPrefabRegistry")]
    public sealed class ViewPrefabRegistry : ScriptableObject
    {
        [SerializeField] private GameObject[] _prefabs;

        /// <summary>Пытается получить prefab для указанного ViewId.</summary>
        public bool TryGetPrefab(int viewId, out GameObject prefab)
        {
            if (_prefabs != null && viewId >= 0 && viewId < _prefabs.Length && _prefabs[viewId] != null)
            {
                prefab = _prefabs[viewId];
                return true;
            }

            prefab = null;
            return false;
        }
    }
}
