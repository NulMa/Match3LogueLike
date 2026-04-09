using UnityEngine;

namespace Match3.Data
{
    [CreateAssetMenu(fileName = "RelicLibrary", menuName = "Match3/RelicLibrary")]
    public class RelicLibrary : ScriptableObject
    {
        public RelicData[] Relics;
    }
}
