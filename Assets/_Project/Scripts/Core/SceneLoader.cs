using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Match3.Core
{
    public static class SceneLoader
    {
        public const string MAP_SCREEN    = "MapScreen";
        public const string BATTLE_SCREEN = "BattleScreen";

        private static bool _isLoading;

        public static void Load(string sceneName)
        {
            if (_isLoading) return;
            GameManager.Instance.StartCoroutine(LoadRoutine(sceneName));
        }

        private static IEnumerator LoadRoutine(string sceneName)
        {
            _isLoading = true;
            var op = SceneManager.LoadSceneAsync(sceneName);
            while (!op.isDone) yield return null;
            _isLoading = false;
        }
    }
}
