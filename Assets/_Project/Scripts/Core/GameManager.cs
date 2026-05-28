using UnityEngine;

namespace Match3.Core
{
    public class GameManager : MonoBehaviour
    {
        private const int DefaultTargetFrameRate = 60;
        private const int MinimumTargetFrameRate = 30;

        [SerializeField] private int _targetFrameRate = DefaultTargetFrameRate;

        public static GameManager Instance { get; private set; }

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            ApplyRuntimeFrameRate();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void ApplyRuntimeFrameRate()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Mathf.Max(MinimumTargetFrameRate, _targetFrameRate);
        }
    }
}
