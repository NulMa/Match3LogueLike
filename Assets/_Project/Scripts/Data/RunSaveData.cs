using System;
using System.Collections.Generic;

namespace Match3.Data
{
    [Serializable]
    public class RunSaveData
    {
        public int Seed;
        public int CurrentAct;
        public int CurrentHp;
        public int MaxHp;
        public int Gold;

        // 현재 노드 위치 (-1이면 미선택)
        public int CurrentNodeRow = -1;
        public int CurrentNodeCol = -1;

        // 방문 완료된 노드
        public List<NodeCoord> VisitedNodes = new List<NodeCoord>();

        // 보유 스킬 (SO name)
        public List<string> SkillNames = new List<string>();
        public List<string> UnlockedSkillNames = new List<string>();

        // 스킬별 모디파이어 (SO name)
        public List<SkillModEntry> SkillModifiers = new List<SkillModEntry>();

        // 보유 유물 (SO name)
        public List<string> RelicNames = new List<string>();

        [Serializable]
        public class NodeCoord
        {
            public int Act;
            public int Row;
            public int Col;
        }

        [Serializable]
        public class SkillModEntry
        {
            public string       SkillName;
            public List<string> ModNames = new List<string>();
        }
    }
}
