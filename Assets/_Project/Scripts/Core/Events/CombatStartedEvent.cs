using Match3.Data;
using UnityEngine;

namespace Match3.Core
{
    public struct CombatStartedEvent
    {
        public int                  PlayerMaxHp;
        public int                  PlayerCurrentHp;
        public int                  PlayerShield;
        public int                  EnemyMaxHp;
        public int                  EnemyCurrentHp;
        public string               EnemyName;
        public Sprite               EnemySprite;
        public Sprite[]             EnemyIdleFrames;
        public float                EnemyIdleFrameSeconds;
        public EnemySpecialBehavior EnemyTraits;    // 특성 플래그 (HUD 아이콘용)
    }
}
