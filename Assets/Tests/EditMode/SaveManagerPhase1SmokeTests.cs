using Match3.Combat;
using Match3.Core;
using Match3.Data;
using Match3.Roguelike;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

namespace Match3.Tests
{
    public class SaveManagerPhase1SmokeTests
    {
        private const string SaveKey = "RunSave_v1";

        private SkillData _runtimeSkill;
        private SkillModifierData _runtimeModifier;
        private RelicData _runtimeRelic;

        [SetUp]
        public void SetUp()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            PlayerPrefs.Save();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            PlayerPrefs.Save();

            Destroy(_runtimeSkill);
            Destroy(_runtimeModifier);
            Destroy(_runtimeRelic);
        }

        [Test]
        public void SaveSerializesRuntimePhase1RunState()
        {
            _runtimeSkill = CreateSkill("Smoke_Runtime_Strike");
            _runtimeModifier = CreateModifier("Smoke_Runtime_Mod");
            _runtimeRelic = CreateRelic("Smoke_Runtime_Relic");

            RunManager.StartRun(maxHp: 91, seed: 13579, startingSkills: new[] { _runtimeSkill });
            var selectedNode = FirstAvailableNode();
            RunManager.SelectNode(selectedNode);
            RunManager.CompleteCurrentNode();
            RunManager.SetHp(37);
            RunManager.AddGold(123);
            RunState.AddModifier(_runtimeSkill, _runtimeModifier);
            RelicManager.AddRelic(_runtimeRelic);

            SaveManager.Save();

            Assert.IsTrue(PlayerPrefs.HasKey(SaveKey));
            var data = JsonUtility.FromJson<RunSaveData>(PlayerPrefs.GetString(SaveKey));

            Assert.AreEqual(13579, data.Seed);
            Assert.AreEqual(0, data.CurrentAct);
            Assert.AreEqual(37, data.CurrentHp);
            Assert.AreEqual(91, data.MaxHp);
            Assert.AreEqual(123, data.Gold);
            Assert.AreEqual(selectedNode.Row, data.CurrentNodeRow);
            Assert.AreEqual(selectedNode.Col, data.CurrentNodeCol);
            Assert.IsTrue(ContainsVisitedNode(data, 0, selectedNode.Row, selectedNode.Col));
            Assert.IsTrue(Contains(data.SkillNames, _runtimeSkill.name));
            Assert.IsTrue(ContainsSkillModifier(data, _runtimeSkill.name, _runtimeModifier.name));
            Assert.IsTrue(Contains(data.RelicNames, _runtimeRelic.name));
        }

        [Test]
        public void LoadRestoresResourceBackedPhase1RunState()
        {
            var catalog = Resources.Load<SaveCatalog>("SaveCatalog");
            Assert.NotNull(catalog, "SaveCatalog must be present in Resources for SaveManager.Load.");

            var skill = catalog.FindSkill("Skill_Attack_Strike");
            var modifier = Resources.Load<SkillModifierData>("Modifiers/Mod_DamageFlat_5");
            var relic = Resources.Load<RelicData>("Relics/Relic_Common_SwiftGlove");
            Assert.NotNull(skill);
            Assert.NotNull(modifier);
            Assert.NotNull(relic);

            RunManager.StartRun(maxHp: 96, seed: 24680, startingSkills: new[] { skill });
            var selectedNode = FirstAvailableNode();
            RunManager.SelectNode(selectedNode);
            RunManager.CompleteCurrentNode();
            RunManager.SetHp(42);
            RunManager.AddGold(135);
            RunState.AddModifier(skill, modifier);
            RelicManager.AddRelic(relic);
            SaveManager.Save();

            int savedRow = selectedNode.Row;
            int savedCol = selectedNode.Col;

            RunState.Clear();
            RelicManager.Clear();
            RunManager.StartRun(maxHp: 10, seed: 1);

            Assert.IsTrue(SaveManager.Load());

            Assert.AreEqual(24680, RunManager.Seed);
            Assert.AreEqual(0, RunManager.CurrentAct);
            Assert.AreEqual(42, RunManager.CurrentHp);
            Assert.AreEqual(96, RunManager.MaxHp);
            Assert.AreEqual(135, RunManager.Gold);
            Assert.NotNull(RunManager.CurrentNode);
            Assert.AreEqual(savedRow, RunManager.CurrentNode.Row);
            Assert.AreEqual(savedCol, RunManager.CurrentNode.Col);
            Assert.IsTrue(RunManager.CurrentNode.IsVisited);
            Assert.IsTrue(RunManager.Acts[0].Nodes[savedRow][savedCol].IsVisited);
            Assert.That(RunManager.PlayerSkills, Has.Some.SameAs(skill));
            Assert.That(RunState.GetModifiers(skill), Has.Some.SameAs(modifier));
            Assert.That(RelicManager.OwnedRelics, Has.Some.SameAs(relic));
        }

        [Test]
        public void LoadRestoresUnlockedRewardSkillsAndTheirModifiers()
        {
            var catalog = Resources.Load<SaveCatalog>("SaveCatalog");
            Assert.NotNull(catalog, "SaveCatalog must be present in Resources for SaveManager.Load.");

            var startingSkill = catalog.FindSkill("Skill_Attack_Strike");
            var unlockedSkill = catalog.FindSkill("Skill_Defense_Guard");
            var modifier = Resources.Load<SkillModifierData>("Modifiers/Mod_ShieldFlat_4");
            Assert.NotNull(startingSkill);
            Assert.NotNull(unlockedSkill);
            Assert.NotNull(modifier);

            RunManager.StartRun(maxHp: 88, seed: 112233, startingSkills: new[] { startingSkill });
            RunState.UnlockSkill(unlockedSkill);
            RunState.AddModifier(unlockedSkill, modifier);
            SaveManager.Save();

            var data = JsonUtility.FromJson<RunSaveData>(PlayerPrefs.GetString(SaveKey));
            Assert.IsTrue(Contains(data.SkillNames, startingSkill.name));
            Assert.IsFalse(Contains(data.SkillNames, unlockedSkill.name));
            Assert.IsTrue(Contains(data.UnlockedSkillNames, unlockedSkill.name));
            Assert.IsTrue(ContainsSkillModifier(data, unlockedSkill.name, modifier.name));

            RunState.Clear();
            RunManager.StartRun(maxHp: 10, seed: 1);

            Assert.IsTrue(SaveManager.Load());

            Assert.That(RunManager.PlayerSkills, Has.Some.SameAs(startingSkill));
            Assert.That(RunManager.PlayerSkills, Has.None.SameAs(unlockedSkill));
            Assert.IsTrue(RunState.IsUnlocked(unlockedSkill));
            Assert.That(RunState.GetModifiers(unlockedSkill), Has.Some.SameAs(modifier));
        }

        [Test]
        public void LoadRestoresCompletedCurrentNodeAndAvailableNextNodes()
        {
            RunManager.StartRun(maxHp: 80, seed: 97531);
            var selectedNode = FirstAvailableNode();
            RunManager.SelectNode(selectedNode);
            RunManager.CompleteCurrentNode();

            int savedRow = selectedNode.Row;
            int savedCol = selectedNode.Col;
            var expectedAvailableNodes = CaptureAvailableNodeCoords();
            Assert.Greater(expectedAvailableNodes.Count, 0, "Completed node should expose at least one next node.");

            SaveManager.Save();

            RunManager.StartRun(maxHp: 10, seed: 1);

            Assert.IsTrue(SaveManager.Load());

            Assert.NotNull(RunManager.CurrentNode);
            Assert.AreEqual(savedRow, RunManager.CurrentNode.Row);
            Assert.AreEqual(savedCol, RunManager.CurrentNode.Col);
            Assert.IsTrue(RunManager.CurrentNode.IsVisited);
            AssertAvailableNodeCoords(expectedAvailableNodes);
        }

        [Test]
        public void ActBossCompletionPersistsAdvancedActAndVisitedBoss()
        {
            RunManager.StartRun(maxHp: 80, seed: 45678);
            var boss = RunManager.Acts[0].Nodes[ActMap.BOSS_ROW][0];
            RunManager.RestoreCurrentNode(boss);

            RunManager.CompleteCurrentNode(15);

            Assert.IsTrue(PlayerPrefs.HasKey(SaveKey));
            var data = JsonUtility.FromJson<RunSaveData>(PlayerPrefs.GetString(SaveKey));

            Assert.AreEqual(1, data.CurrentAct);
            Assert.AreEqual(-1, data.CurrentNodeRow);
            Assert.AreEqual(-1, data.CurrentNodeCol);
            Assert.IsTrue(ContainsVisitedNode(data, 0, ActMap.BOSS_ROW, 0));
            Assert.AreEqual(15, data.Gold);

            Assert.IsTrue(SaveManager.Load());

            Assert.AreEqual(1, RunManager.CurrentAct);
            Assert.IsNull(RunManager.CurrentNode);
            Assert.IsTrue(RunManager.Acts[0].Nodes[ActMap.BOSS_ROW][0].IsVisited);
            Assert.Greater(RunManager.AvailableNodes.Count, 0);
        }

        [Test]
        public void FinalBossCompletionPersistsTerminalVisitedBossState()
        {
            RunManager.StartRun(maxHp: 80, seed: 56789);
            RunManager.RestoreAct(2);
            var boss = RunManager.Acts[2].Nodes[ActMap.BOSS_ROW][0];
            RunManager.RestoreCurrentNode(boss);

            int completedCount = 0;
            System.Action<RunCompletedEvent> onCompleted = _ => completedCount++;
            EventBus.Subscribe(onCompleted);

            RunManager.CompleteCurrentNode(25);

            EventBus.Unsubscribe(onCompleted);

            Assert.AreEqual(1, completedCount);
            Assert.IsTrue(PlayerPrefs.HasKey(SaveKey));
            var data = JsonUtility.FromJson<RunSaveData>(PlayerPrefs.GetString(SaveKey));

            Assert.AreEqual(2, data.CurrentAct);
            Assert.AreEqual(ActMap.BOSS_ROW, data.CurrentNodeRow);
            Assert.AreEqual(0, data.CurrentNodeCol);
            Assert.IsTrue(ContainsVisitedNode(data, 2, ActMap.BOSS_ROW, 0));
            Assert.AreEqual(25, data.Gold);

            Assert.IsTrue(SaveManager.Load());

            Assert.AreEqual(2, RunManager.CurrentAct);
            Assert.NotNull(RunManager.CurrentNode);
            Assert.AreEqual(ActMap.BOSS_ROW, RunManager.CurrentNode.Row);
            Assert.IsTrue(RunManager.CurrentNode.IsVisited);
            Assert.AreEqual(0, RunManager.AvailableNodes.Count);
        }

        [Test]
        public void LoadClampsOutOfRangeCurrentActBeforeRestoringCurrentNode()
        {
            var data = new RunSaveData
            {
                Seed = 86420,
                CurrentAct = 99,
                CurrentHp = 44,
                MaxHp = 90,
                Gold = 12,
                CurrentNodeRow = 0,
                CurrentNodeCol = 0,
            };
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();

            Assert.DoesNotThrow(() => Assert.IsTrue(SaveManager.Load()));
            Assert.AreEqual(2, RunManager.CurrentAct);
            Assert.NotNull(RunManager.CurrentNode);
            Assert.AreEqual(0, RunManager.CurrentNode.Row);
            Assert.AreEqual(0, RunManager.CurrentNode.Col);
            Assert.AreEqual(44, RunManager.CurrentHp);
            Assert.AreEqual(90, RunManager.MaxHp);
            Assert.AreEqual(12, RunManager.Gold);
        }

        [Test]
        public void LoadIgnoresInvalidCurrentNodeColumn()
        {
            var data = new RunSaveData
            {
                Seed = 75319,
                CurrentAct = 1,
                CurrentHp = 33,
                MaxHp = 80,
                Gold = 7,
                CurrentNodeRow = 0,
                CurrentNodeCol = -1,
            };
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();

            Assert.DoesNotThrow(() => Assert.IsTrue(SaveManager.Load()));
            Assert.AreEqual(1, RunManager.CurrentAct);
            Assert.IsNull(RunManager.CurrentNode);
            Assert.AreEqual(33, RunManager.CurrentHp);
            Assert.AreEqual(7, RunManager.Gold);
        }

        private static MapNode FirstAvailableNode()
        {
            foreach (var node in RunManager.AvailableNodes)
                return node;
            Assert.Fail("Run has no available node.");
            return null;
        }

        private static bool ContainsVisitedNode(RunSaveData data, int act, int row, int col)
        {
            foreach (var node in data.VisitedNodes)
                if (node.Act == act && node.Row == row && node.Col == col)
                    return true;
            return false;
        }

        private static bool ContainsSkillModifier(RunSaveData data, string skillName, string modName)
        {
            foreach (var entry in data.SkillModifiers)
            {
                if (entry.SkillName != skillName) continue;
                if (Contains(entry.ModNames, modName)) return true;
            }
            return false;
        }

        private static List<RunSaveData.NodeCoord> CaptureAvailableNodeCoords()
        {
            var coords = new List<RunSaveData.NodeCoord>();
            foreach (var node in RunManager.AvailableNodes)
                coords.Add(new RunSaveData.NodeCoord { Act = RunManager.CurrentAct, Row = node.Row, Col = node.Col });
            return coords;
        }

        private static void AssertAvailableNodeCoords(IReadOnlyList<RunSaveData.NodeCoord> expected)
        {
            Assert.AreEqual(expected.Count, RunManager.AvailableNodes.Count);
            foreach (var coord in expected)
                Assert.IsTrue(ContainsAvailableNode(coord.Row, coord.Col));
        }

        private static bool ContainsAvailableNode(int row, int col)
        {
            foreach (var node in RunManager.AvailableNodes)
                if (node.Row == row && node.Col == col)
                    return true;
            return false;
        }

        private static bool Contains(System.Collections.Generic.IReadOnlyList<string> values, string value)
        {
            foreach (var item in values)
                if (item == value)
                    return true;
            return false;
        }

        private static SkillData CreateSkill(string name)
        {
            var skill = ScriptableObject.CreateInstance<SkillData>();
            skill.name = name;
            skill.SkillName = name;
            skill.Category = SkillCategory.Attack;
            return skill;
        }

        private static SkillModifierData CreateModifier(string name)
        {
            var modifier = ScriptableObject.CreateInstance<Mod_DamageFlat>();
            modifier.name = name;
            modifier.Rarity = ModifierRarity.Common;
            modifier.ApplicableTo = SkillCategoryFlags.Attack;
            return modifier;
        }

        private static RelicData CreateRelic(string name)
        {
            var relic = ScriptableObject.CreateInstance<RelicData>();
            relic.name = name;
            relic.RelicName = name;
            relic.Rarity = RelicRarity.Common;
            relic.EffectType = RelicEffectType.SwapsPerTurn;
            relic.Value = 1f;
            return relic;
        }

        private static void Destroy(Object obj)
        {
            if (obj != null)
                Object.DestroyImmediate(obj);
        }
    }
}
