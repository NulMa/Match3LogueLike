using UnityEngine;
using Match3.Core;
using Match3.Roguelike;

namespace Match3.UI
{
    // MapScreen 씬에 배치. 씬 로드 시 맵을 초기화하고 표시.
    public class MapScreenController : MonoBehaviour
    {
        [SerializeField] private MapScreenUI _mapScreenUI;

        private void Start()
        {
            if (RunManager.Acts == null)
            {
                // 직접 진입 시 (에디터 테스트) 런 초기화
                RunManager.StartRun();
            }

            _mapScreenUI.Show();
        }
    }
}
