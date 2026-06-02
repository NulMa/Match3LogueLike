using Match3.Combat;
using Match3.Data;
using UnityEngine;

namespace Match3.Roguelike
{
    public static class SaveManager
    {
        const string SAVE_KEY = "RunSave_v1";

        static SaveCatalog _catalog;
        static SaveCatalog Catalog
        {
            get
            {
                if (_catalog == null)
                    _catalog = Resources.Load<SaveCatalog>("SaveCatalog");
                return _catalog;
            }
        }

        public static bool HasSave() => PlayerPrefs.HasKey(SAVE_KEY);

        // ── 저장 ────────────────────────────────────────────────────────
        // 노드 선택 직후 호출 (RunManager.SelectNode 내부)

        public static void Save()
        {
            var data = new RunSaveData
            {
                Seed       = RunManager.Seed,
                CurrentAct = RunManager.CurrentAct,
                CurrentHp  = RunManager.CurrentHp,
                MaxHp      = RunManager.MaxHp,
                Gold       = RunManager.Gold,
            };

            if (RunManager.CurrentNode != null)
            {
                data.CurrentNodeRow = RunManager.CurrentNode.Row;
                data.CurrentNodeCol = RunManager.CurrentNode.Col;
            }

            // 방문 완료 노드
            for (int a = 0; a < RunManager.Acts.Length; a++)
            {
                var act = RunManager.Acts[a];
                for (int r = 0; r < act.Nodes.Length; r++)
                    for (int c = 0; c < act.Nodes[r].Length; c++)
                        if (act.Nodes[r][c].IsVisited)
                            data.VisitedNodes.Add(new RunSaveData.NodeCoord { Act = a, Row = r, Col = c });
            }

            // 스킬
            foreach (var skill in RunManager.PlayerSkills)
                if (skill != null) data.SkillNames.Add(skill.name);
            foreach (var skill in RunState.UnlockedSkills)
                if (skill != null && !ContainsName(data.SkillNames, skill.name))
                    data.UnlockedSkillNames.Add(skill.name);

            // 모디파이어
            foreach (var skill in EnumerateSavedSkills())
            {
                if (skill == null) continue;
                var mods = RunState.GetModifiers(skill);
                if (mods.Count == 0) continue;
                var entry = new RunSaveData.SkillModEntry { SkillName = skill.name };
                foreach (var mod in mods)
                    if (mod != null) entry.ModNames.Add(mod.name);
                data.SkillModifiers.Add(entry);
            }

            // 유물
            foreach (var relic in RelicManager.OwnedRelics)
                if (relic != null) data.RelicNames.Add(relic.name);

            PlayerPrefs.SetString(SAVE_KEY, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        // ── 로드 ────────────────────────────────────────────────────────
        // GameFlowController.Awake에서 HasSave() 확인 후 호출.
        // 성공 시 true 반환, StartRun 호출 불필요.

        public static bool Load(ActEnemyPool[] enemyPools = null)
        {
            if (!HasSave()) return false;

            RunSaveData data;
            try { data = JsonUtility.FromJson<RunSaveData>(PlayerPrefs.GetString(SAVE_KEY)); }
            catch { DeleteSave(); return false; }

            // 맵 재생성 (시드 동일 → 결정론적)
            RunManager.StartRun(data.MaxHp, data.Seed, enemyPools);

            // HP·Gold·Act 덮어쓰기
            RunManager.SetHp(data.CurrentHp);
            RunManager.AddGold(data.Gold);           // StartRun이 Gold=0으로 초기화하므로 바로 추가
            RunManager.RestoreAct(data.CurrentAct);  // Act 복원

            // 방문 노드 복원
            foreach (var coord in data.VisitedNodes)
            {
                if (coord.Act >= RunManager.Acts.Length) continue;
                var actMap = RunManager.Acts[coord.Act];
                if (coord.Row >= actMap.Nodes.Length) continue;
                if (coord.Col >= actMap.Nodes[coord.Row].Length) continue;
                actMap.Nodes[coord.Row][coord.Col].IsVisited = true;
            }

            // 현재 노드 복원 (다음 선택 가능 노드 갱신 포함)
            if (data.CurrentNodeRow >= 0)
            {
                var actMap = RunManager.Acts[RunManager.CurrentAct];
                if (data.CurrentNodeRow < actMap.Nodes.Length &&
                    data.CurrentNodeCol >= 0 &&
                    data.CurrentNodeCol < actMap.Nodes[data.CurrentNodeRow].Length)
                {
                    RunManager.RestoreCurrentNode(actMap.Nodes[data.CurrentNodeRow][data.CurrentNodeCol]);
                }
            }

            // 스킬 복원
            var catalog = Catalog;
            foreach (var skillName in data.SkillNames)
            {
                var skill = catalog != null ? catalog.FindSkill(skillName) : null;
                if (skill != null) RunManager.AddSkill(skill);
            }
            if (data.UnlockedSkillNames != null)
            {
                foreach (var skillName in data.UnlockedSkillNames)
                {
                    var skill = catalog != null ? catalog.FindSkill(skillName) : null;
                    if (skill != null) RunState.UnlockSkill(skill);
                }
            }

            // 모디파이어 복원
            foreach (var entry in data.SkillModifiers)
            {
                var skill = catalog != null ? catalog.FindSkill(entry.SkillName) : null;
                if (skill == null) continue;
                foreach (var modName in entry.ModNames)
                {
                    var mod = Resources.Load<SkillModifierData>("Modifiers/" + modName);
                    if (mod != null) RunState.AddModifier(skill, mod);
                }
            }

            // 유물 복원
            foreach (var relicName in data.RelicNames)
            {
                var relic = Resources.Load<RelicData>("Relics/" + relicName);
                if (relic != null) RelicManager.AddRelic(relic);
            }

            return true;
        }

        public static void DeleteSave() => PlayerPrefs.DeleteKey(SAVE_KEY);

        private static System.Collections.Generic.List<SkillData> EnumerateSavedSkills()
        {
            var skills = new System.Collections.Generic.List<SkillData>();
            foreach (var skill in RunManager.PlayerSkills)
                if (skill != null && !skills.Contains(skill))
                    skills.Add(skill);

            foreach (var skill in RunState.UnlockedSkills)
                if (skill != null && !skills.Contains(skill))
                    skills.Add(skill);

            return skills;
        }

        private static bool ContainsName(System.Collections.Generic.IReadOnlyList<string> names, string target)
        {
            if (names == null) return false;
            for (int i = 0; i < names.Count; i++)
                if (names[i] == target)
                    return true;
            return false;
        }
    }
}
