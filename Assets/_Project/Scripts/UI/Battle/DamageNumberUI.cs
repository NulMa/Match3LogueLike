using System.Collections;
using System.Collections.Generic;
using Match3.Combat;
using Match3.Core;
using Match3.Data;
using Match3.Roguelike;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.UI
{
    // Floating combat feedback text uses ObjectPool to avoid runtime churn.
    public class DamageNumberUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text _damageTextPrefab;
        [SerializeField] private RectTransform _enemyAnchor;
        [SerializeField] private RectTransform _playerAnchor;
        [SerializeField] private float _floatDistance = 60f;
        [SerializeField] private float _duration = 0.8f;

        private int  _lastPlayerShield;
        private bool _hasPlayerShieldSnapshot;
        private readonly List<TMP_Text> _activeTexts = new List<TMP_Text>(16);
        private ObjectPool<TMP_Text> _damageTextPool;
        private RectTransform _poolRoot;
        private Vector2 _prefabAnchoredPosition;

        private static readonly Color EnemyDamageColor  = new Color(1f, 0.88f, 0.42f);
        private static readonly Color PlayerDamageColor = new Color(1f, 0.34f, 0.28f);
        private static readonly Color HealColor         = new Color(0.38f, 1f, 0.48f);
        private static readonly Color ShieldColor       = new Color(0.42f, 0.82f, 1f);

        private void Awake()
        {
            EnsurePool();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<DamageEvent>(OnDamage);
            EventBus.Subscribe<PlayerHealedEvent>(OnPlayerHealed);
            EventBus.Subscribe<PlayerHpChangedEvent>(OnPlayerHpChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<DamageEvent>(OnDamage);
            EventBus.Unsubscribe<PlayerHealedEvent>(OnPlayerHealed);
            EventBus.Unsubscribe<PlayerHpChangedEvent>(OnPlayerHpChanged);
            StopAllCoroutines();
            ReleaseActiveTexts();
        }

        private void OnDamage(DamageEvent evt)
        {
            var anchor = evt.IsToPlayer ? _playerAnchor : _enemyAnchor;
            if (anchor == null) return;
            var color = evt.IsToPlayer ? PlayerDamageColor : EnemyDamageColor;
            StartCoroutine(SpawnRoutine(evt.Amount.ToString(), anchor, color, 1f));
        }

        private void OnPlayerHealed(PlayerHealedEvent evt)
        {
            if (_playerAnchor == null || evt.Amount <= 0) return;
            StartCoroutine(SpawnRoutine($"+{evt.Amount}", _playerAnchor, HealColor, 0.9f));
        }

        private void OnPlayerHpChanged(PlayerHpChangedEvent evt)
        {
            if (!_hasPlayerShieldSnapshot)
            {
                _lastPlayerShield = evt.Shield;
                _hasPlayerShieldSnapshot = true;
                return;
            }

            int delta = evt.Shield - _lastPlayerShield;
            _lastPlayerShield = evt.Shield;

            if (_playerAnchor == null || delta <= 0) return;
            StartCoroutine(SpawnRoutine($"+{delta}", _playerAnchor, ShieldColor, 0.82f));
        }

        private IEnumerator SpawnRoutine(string text, RectTransform anchor, Color color, float scale)
        {
            EnsurePool();
            if (_damageTextPool == null) yield break;

            var txt = _damageTextPool.Get();
            _activeTexts.Add(txt);
            txt.text = text;
            txt.color = color;
            var rect = txt.rectTransform;
            rect.SetParent(anchor, false);
            rect.anchoredPosition = _prefabAnchoredPosition;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one * scale;

            var startPos = rect.anchoredPosition;
            var endPos   = startPos + Vector2.up * _floatDistance;
            float t = 0f;
            float duration = Mathf.Max(0.01f, _duration);

            while (t < 1f)
            {
                if (txt == null) yield break;
                t += Time.deltaTime / duration;
                rect.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
                txt.color = new Color(color.r, color.g, color.b, 1f - t);
                yield return null;
            }

            ReleaseText(txt);
        }

        private void EnsurePool()
        {
            if (_damageTextPool != null || _damageTextPrefab == null) return;

            var rootGo = new GameObject("DamageTextPool");
            rootGo.transform.SetParent(transform, false);
            _poolRoot = rootGo.AddComponent<RectTransform>();
            _prefabAnchoredPosition = _damageTextPrefab.rectTransform.anchoredPosition;

            _damageTextPool = new ObjectPool<TMP_Text>(
                () => Instantiate(_damageTextPrefab, _poolRoot),
                onRelease: ResetPooledText,
                defaultCapacity: 12,
                maxSize: 64);
        }

        private void ReleaseText(TMP_Text txt)
        {
            if (txt == null || _damageTextPool == null) return;
            if (!_activeTexts.Remove(txt)) return;
            _damageTextPool.Release(txt);
        }

        private void ReleaseActiveTexts()
        {
            if (_damageTextPool == null)
            {
                _activeTexts.Clear();
                return;
            }

            for (int i = _activeTexts.Count - 1; i >= 0; i--)
            {
                var txt = _activeTexts[i];
                _activeTexts.RemoveAt(i);
                if (txt != null)
                    _damageTextPool.Release(txt);
            }
        }

        private void ResetPooledText(TMP_Text txt)
        {
            if (txt == null) return;

            txt.text = string.Empty;
            txt.color = Color.white;
            var rect = txt.rectTransform;
            if (_poolRoot != null)
                rect.SetParent(_poolRoot, false);
            rect.anchoredPosition = _prefabAnchoredPosition;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }
    }

    [DefaultExecutionOrder(-90)]
    public sealed class CombatSfxFeedback : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float _masterVolume = 0.45f;
        [SerializeField, Range(0f, 1f)] private float _matchVolume = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _combatVolume = 0.5f;
        [SerializeField, Range(0f, 1f)] private float _uiVolume = 0.4f;

        private static CombatSfxFeedback _instance;

        private AudioSource _source;
        private AudioClip _matchClip;
        private AudioClip _cascadeClip;
        private AudioClip _specialClip;
        private AudioClip _skillClip;
        private AudioClip _enemyHitClip;
        private AudioClip _playerHitClip;
        private AudioClip _healClip;
        private AudioClip _rewardClip;

        private float _lastMatchTime = -1f;
        private int _lastMatchChain = -1;
        private float _lastHapticTime = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("CombatSfxFeedback");
            DontDestroyOnLoad(go);
            go.AddComponent<CombatSfxFeedback>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            BuildClips();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<GemMatchedEvent>(OnGemMatched);
            EventBus.Subscribe<SpecialGemActivatedEvent>(OnSpecialGemActivated);
            EventBus.Subscribe<SkillUsedEvent>(OnSkillUsed);
            EventBus.Subscribe<DamageEvent>(OnDamage);
            EventBus.Subscribe<PlayerHealedEvent>(OnPlayerHealed);
            EventBus.Subscribe<ModifierSelectedEvent>(OnRewardSelected);
            EventBus.Subscribe<RelicAcquiredEvent>(OnRewardSelected);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GemMatchedEvent>(OnGemMatched);
            EventBus.Unsubscribe<SpecialGemActivatedEvent>(OnSpecialGemActivated);
            EventBus.Unsubscribe<SkillUsedEvent>(OnSkillUsed);
            EventBus.Unsubscribe<DamageEvent>(OnDamage);
            EventBus.Unsubscribe<PlayerHealedEvent>(OnPlayerHealed);
            EventBus.Unsubscribe<ModifierSelectedEvent>(OnRewardSelected);
            EventBus.Unsubscribe<RelicAcquiredEvent>(OnRewardSelected);
        }

        private void OnGemMatched(GemMatchedEvent evt)
        {
            if (Time.unscaledTime - _lastMatchTime < 0.045f && evt.ChainIndex == _lastMatchChain)
                return;

            _lastMatchTime = Time.unscaledTime;
            _lastMatchChain = evt.ChainIndex;

            bool cascade = evt.ChainIndex > 0;
            float pitch = 1f + Mathf.Clamp(evt.ChainIndex, 0, 5) * 0.07f + Mathf.Clamp(evt.Count - 3, 0, 4) * 0.025f;
            Play(cascade ? _cascadeClip : _matchClip, _matchVolume, pitch);
            if (cascade || evt.Count >= 4) PulseHaptic(0.18f);
        }

        private void OnSpecialGemActivated(SpecialGemActivatedEvent _)
        {
            Play(_specialClip, _combatVolume, 1f);
            PulseHaptic(0.12f);
        }

        private void OnSkillUsed(SkillUsedEvent _)
        {
            Play(_skillClip, _combatVolume, 1f);
            PulseHaptic(0.18f);
        }

        private void OnDamage(DamageEvent evt)
        {
            if (evt.Amount <= 0) return;
            float pitch = evt.IsCrit ? 0.82f : 1f;
            Play(evt.IsToPlayer ? _playerHitClip : _enemyHitClip, _combatVolume, pitch);
            if (evt.IsToPlayer || evt.IsCrit) PulseHaptic(0.22f);
        }

        private void OnPlayerHealed(PlayerHealedEvent evt)
        {
            if (evt.Amount <= 0) return;
            Play(_healClip, _combatVolume, 1f);
        }

        private void OnRewardSelected(ModifierSelectedEvent _)
        {
            Play(_rewardClip, _uiVolume, 1f);
            PulseHaptic(0.2f);
        }

        private void OnRewardSelected(RelicAcquiredEvent _)
        {
            Play(_rewardClip, _uiVolume, 1.08f);
            PulseHaptic(0.2f);
        }

        private void Play(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || _source == null || _masterVolume <= 0f) return;
            _source.pitch = pitch;
            _source.PlayOneShot(clip, Mathf.Clamp01(volume * _masterVolume));
        }

        private void PulseHaptic(float cooldown)
        {
            if (!GameplaySettings.HapticsEnabled || Time.unscaledTime - _lastHapticTime < cooldown)
                return;

            _lastHapticTime = Time.unscaledTime;
#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        private void BuildClips()
        {
            _matchClip     = LoadSfxOrTone("SFX_Match",     720f,  940f, 0.065f, Wave.Sine);
            _cascadeClip   = LoadSfxOrTone("SFX_Cascade",   820f, 1220f, 0.075f, Wave.Triangle);
            _specialClip   = LoadSfxOrTone("SFX_Special",   220f,  880f, 0.16f,  Wave.Saw);
            _skillClip     = LoadSfxOrTone("SFX_Skill",     420f,  620f, 0.12f,  Wave.Square);
            _enemyHitClip  = LoadSfxOrTone("SFX_EnemyHit",  160f,  110f, 0.09f,  Wave.Noise);
            _playerHitClip = LoadSfxOrTone("SFX_PlayerHit", 120f,   70f, 0.12f,  Wave.Noise);
            _healClip      = LoadSfxOrTone("SFX_Heal",      520f,  900f, 0.14f,  Wave.Sine);
            _rewardClip    = LoadSfxOrTone("SFX_Reward",    660f, 1320f, 0.12f,  Wave.Triangle);
        }

        private static AudioClip LoadSfxOrTone(string name, float startFreq, float endFreq, float duration, Wave wave)
        {
            var clip = Resources.Load<AudioClip>("Audio/Sfx/" + name);
            // Generated tones are placeholders only; imported Resources clips override them.
            return clip != null ? clip : MakeTone(name, startFreq, endFreq, duration, wave);
        }

        private static AudioClip MakeTone(string name, float startFreq, float endFreq, float duration, Wave wave)
        {
            const int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            var data = new float[sampleCount];
            uint noise = 0x1234ABCDu;

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleRate;
                float normalized = i / (float)(sampleCount - 1);
                float freq = Mathf.Lerp(startFreq, endFreq, normalized);
                float phase = t * freq;
                float envelope = Mathf.Sin(Mathf.PI * normalized) * (1f - normalized * 0.25f);
                data[i] = SampleWave(wave, phase, ref noise) * envelope * 0.7f;
            }

            var clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float SampleWave(Wave wave, float phase, ref uint noise)
        {
            float cycle = phase - Mathf.Floor(phase);
            return wave switch
            {
                Wave.Sine     => Mathf.Sin(Mathf.PI * 2f * phase),
                Wave.Triangle => 1f - Mathf.Abs(cycle * 4f - 2f),
                Wave.Square   => cycle < 0.5f ? 1f : -1f,
                Wave.Saw      => cycle * 2f - 1f,
                Wave.Noise    => NextNoise(ref noise),
                _             => 0f,
            };
        }

        private static float NextNoise(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state / (float)uint.MaxValue) * 2f - 1f;
        }

        private enum Wave
        {
            Sine,
            Triangle,
            Square,
            Saw,
            Noise
        }
    }

    [DefaultExecutionOrder(-95)]
    public sealed class RunBgmController : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float _musicVolume = 0.28f;
        [SerializeField] private float _crossFadeSeconds = 0.8f;

        private static RunBgmController _instance;

        private AudioSource _sourceA;
        private AudioSource _sourceB;
        private bool _usingA = true;
        private Coroutine _fadeRoutine;
        private BgmMode _currentMode = BgmMode.None;
        private int _currentAct = -1;

        private readonly AudioClip[] _mapClips = new AudioClip[3];
        private readonly AudioClip[] _battleClips = new AudioClip[3];
        private AudioClip _eliteClip;
        private AudioClip _bossClip;
        private AudioClip _quietClip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("RunBgmController");
            DontDestroyOnLoad(go);
            go.AddComponent<RunBgmController>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            _sourceA = CreateSource("BgmA");
            _sourceB = CreateSource("BgmB");
            BuildClips();
            PlayMap();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RunStartedEvent>(OnRunStarted);
            EventBus.Subscribe<NodeSelectedEvent>(OnNodeSelected);
            EventBus.Subscribe<NodeCompletedEvent>(OnNodeCompleted);
            EventBus.Subscribe<RelicAcquiredEvent>(OnRelicAcquired);
            EventBus.Subscribe<ActClearedEvent>(OnActCleared);
            EventBus.Subscribe<RunEndEvent>(OnRunEnd);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RunStartedEvent>(OnRunStarted);
            EventBus.Unsubscribe<NodeSelectedEvent>(OnNodeSelected);
            EventBus.Unsubscribe<NodeCompletedEvent>(OnNodeCompleted);
            EventBus.Unsubscribe<RelicAcquiredEvent>(OnRelicAcquired);
            EventBus.Unsubscribe<ActClearedEvent>(OnActCleared);
            EventBus.Unsubscribe<RunEndEvent>(OnRunEnd);
        }

        private void OnRunStarted(RunStartedEvent _) => PlayMap();
        private void OnNodeCompleted(NodeCompletedEvent _) => PlayMap();
        private void OnRelicAcquired(RelicAcquiredEvent _) => PlayMap();
        private void OnActCleared(ActClearedEvent _) => PlayMap();

        private void OnRunEnd(RunEndEvent evt)
        {
            if (!evt.IsVictory) FadeTo(_quietClip, BgmMode.Quiet, CurrentActIndex());
        }

        private void OnNodeSelected(NodeSelectedEvent evt)
        {
            switch (evt.Node.Type)
            {
                case NodeType.Combat:
                    FadeTo(_battleClips[CurrentActIndex()], BgmMode.Combat, CurrentActIndex());
                    break;
                case NodeType.Elite:
                    FadeTo(_eliteClip, BgmMode.Elite, CurrentActIndex());
                    break;
                case NodeType.Boss:
                    FadeTo(_bossClip, BgmMode.Boss, CurrentActIndex());
                    break;
                case NodeType.Shop:
                case NodeType.Event:
                case NodeType.Rest:
                    FadeTo(_quietClip, BgmMode.Quiet, CurrentActIndex());
                    break;
                default:
                    PlayMap();
                    break;
            }
        }

        private void PlayMap()
        {
            int act = CurrentActIndex();
            FadeTo(_mapClips[act], BgmMode.Map, act);
        }

        private void FadeTo(AudioClip clip, BgmMode mode, int act)
        {
            if (clip == null || (_currentMode == mode && _currentAct == act)) return;
            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(FadeRoutine(clip, mode, act));
        }

        private IEnumerator FadeRoutine(AudioClip nextClip, BgmMode mode, int act)
        {
            var from = _usingA ? _sourceA : _sourceB;
            var to = _usingA ? _sourceB : _sourceA;
            _usingA = !_usingA;

            to.clip = nextClip;
            to.volume = 0f;
            to.Play();

            float fromStart = from.volume;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / Mathf.Max(0.05f, _crossFadeSeconds);
                float eased = 1f - (1f - t) * (1f - t);
                from.volume = Mathf.Lerp(fromStart, 0f, eased);
                to.volume = Mathf.Lerp(0f, _musicVolume, eased);
                yield return null;
            }

            from.Stop();
            from.volume = 0f;
            to.volume = _musicVolume;
            _currentMode = mode;
            _currentAct = act;
            _fadeRoutine = null;
        }

        private AudioSource CreateSource(string childName)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.priority = 0;
            return source;
        }

        private void BuildClips()
        {
            _mapClips[0] = LoadBgmOrLoop("BGM_Map_Act1", 45, 82f, 0.55f, false);
            _mapClips[1] = LoadBgmOrLoop("BGM_Map_Act2", 48, 86f, 0.62f, false);
            _mapClips[2] = LoadBgmOrLoop("BGM_Map_Act3", 43, 90f, 0.7f, false);
            _battleClips[0] = LoadBgmOrLoop("BGM_Battle_Act1", 45, 104f, 0.72f, true);
            _battleClips[1] = LoadBgmOrLoop("BGM_Battle_Act2", 48, 110f, 0.82f, true);
            _battleClips[2] = LoadBgmOrLoop("BGM_Battle_Act3", 43, 116f, 0.92f, true);
            _eliteClip = LoadBgmOrLoop("BGM_Elite", 50, 122f, 0.95f, true);
            _bossClip = LoadBgmOrLoop("BGM_Boss", 38, 128f, 1f, true);
            _quietClip = LoadBgmOrLoop("BGM_Quiet", 45, 72f, 0.35f, false);
        }

        private static AudioClip LoadBgmOrLoop(string name, int rootMidi, float tempo, float intensity, bool drums)
        {
            var clip = Resources.Load<AudioClip>("Audio/Bgm/" + name);
            // Generated loops are placeholders only; imported Resources clips override them.
            return clip != null ? clip : MakeLoop(name, rootMidi, tempo, intensity, drums);
        }

        private static AudioClip MakeLoop(string name, int rootMidi, float tempo, float intensity, bool drums)
        {
            const int sampleRate = 22050;
            const float duration = 8f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            var data = new float[samples];
            int[] chordOffsets = { 0, 7, 3, 10 };
            uint noise = 0xC0FFEEu;

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sampleRate;
                float beat = t * tempo / 60f;
                int chord = Mathf.FloorToInt(beat / 2f) % chordOffsets.Length;
                int step = Mathf.FloorToInt(beat * 2f) % 4;
                float root = MidiToFreq(rootMidi + chordOffsets[chord]);
                float bass = Mathf.Sin(Mathf.PI * 2f * root * 0.5f * t) * 0.28f;
                float pad = Mathf.Sin(Mathf.PI * 2f * root * t) * 0.16f;
                float arp = Triangle((root * (step == 1 ? 1.5f : step == 2 ? 2f : 1f)) * t) * 0.14f;
                float drum = drums ? Drum(beat, ref noise) * 0.28f : 0f;
                float loopFade = Mathf.Min(1f, Mathf.Min(i / (sampleRate * 0.2f), (samples - i) / (sampleRate * 0.2f)));
                data[i] = Mathf.Clamp((bass + pad + arp + drum) * intensity * loopFade, -0.85f, 0.85f);
            }

            var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float MidiToFreq(int midi)
            => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        private static float Triangle(float phase)
        {
            float cycle = phase - Mathf.Floor(phase);
            return 1f - Mathf.Abs(cycle * 4f - 2f);
        }

        private static float Drum(float beat, ref uint noise)
        {
            float eighth = beat * 2f;
            float pos = eighth - Mathf.Floor(eighth);
            float hit = Mathf.Exp(-pos * 16f);
            bool kick = Mathf.FloorToInt(eighth) % 4 == 0;
            float tone = kick ? Mathf.Sin(Mathf.PI * 2f * (80f + 40f * hit) * beat) : NextNoise(ref noise);
            return tone * hit;
        }

        private static float NextNoise(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state / (float)uint.MaxValue) * 2f - 1f;
        }

        private static int CurrentActIndex()
        {
            int act = RunManager.CurrentAct;
            return Mathf.Clamp(act, 0, 2);
        }

        private enum BgmMode
        {
            None,
            Map,
            Combat,
            Elite,
            Boss,
            Quiet
        }
    }

    [DefaultExecutionOrder(-85)]
    public sealed class FirstCombatGuideUI : MonoBehaviour
    {
        private const string CompletedKey = "tutorial.first_combat.completed";

        private static FirstCombatGuideUI _instance;

        private Canvas _canvas;
        private CanvasGroup _canvasGroup;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _bodyText;
        private TextMeshProUGUI _stepText;
        private TutorialStep _step = TutorialStep.Hidden;
        private Coroutine _hideRoutine;
        private bool _active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("FirstCombatGuideUI");
            DontDestroyOnLoad(go);
            go.AddComponent<FirstCombatGuideUI>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            BuildCanvas();
            Hide();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Subscribe<GemMatchedEvent>(OnGemMatched);
            EventBus.Subscribe<SkillUsedEvent>(OnSkillUsed);
            EventBus.Subscribe<TurnEndedEvent>(OnTurnEnded);
            EventBus.Subscribe<RunEndEvent>(OnRunEnd);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Unsubscribe<GemMatchedEvent>(OnGemMatched);
            EventBus.Unsubscribe<SkillUsedEvent>(OnSkillUsed);
            EventBus.Unsubscribe<TurnEndedEvent>(OnTurnEnded);
            EventBus.Unsubscribe<RunEndEvent>(OnRunEnd);
        }

        private void OnCombatStarted(CombatStartedEvent _)
        {
            if (PlayerPrefs.GetInt(CompletedKey, 0) == 1 || RunManager.CurrentAct != 0)
                return;

            _active = true;
            ShowStep(TutorialStep.Match);
        }

        private void OnGemMatched(GemMatchedEvent _)
        {
            if (_active && _step == TutorialStep.Match)
                ShowStep(TutorialStep.Skill);
        }

        private void OnSkillUsed(SkillUsedEvent _)
        {
            if (_active && _step <= TutorialStep.Skill)
                ShowStep(TutorialStep.Intent);
        }

        private void OnTurnEnded(TurnEndedEvent _)
        {
            if (_active && _step <= TutorialStep.Intent)
                ShowStep(TutorialStep.Reward);
        }

        private void OnRunEnd(RunEndEvent evt)
        {
            if (!_active) return;
            if (evt.IsVictory)
            {
                PlayerPrefs.SetInt(CompletedKey, 1);
                PlayerPrefs.Save();
                ShowStep(TutorialStep.Reward);
                if (_hideRoutine != null) StopCoroutine(_hideRoutine);
                _hideRoutine = StartCoroutine(HideAfterDelay(4f));
                return;
            }

            Hide();
        }

        private void ShowStep(TutorialStep step)
        {
            _step = step;
            _canvas.gameObject.SetActive(true);
            _canvasGroup.alpha = 1f;
            _titleText.text = LocalizationManager.Get("tutorial.first.title");
            _bodyText.text = LocalizationManager.Get(BodyKey(step));
            _stepText.text = LocalizationManager.Get("tutorial.first.step", (int)step);
        }

        private void Hide()
        {
            _step = TutorialStep.Hidden;
            _active = false;
            if (_hideRoutine != null)
            {
                StopCoroutine(_hideRoutine);
                _hideRoutine = null;
            }
            if (_canvas != null) _canvas.gameObject.SetActive(false);
        }

        private IEnumerator HideAfterDelay(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            _hideRoutine = null;
            Hide();
        }

        private void BuildCanvas()
        {
            var canvasGO = new GameObject("FirstCombatGuideCanvas");
            canvasGO.transform.SetParent(transform, false);
            _canvas = canvasGO.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 28;
            canvasGO.AddComponent<GraphicRaycaster>();

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            _canvasGroup = canvasGO.AddComponent<CanvasGroup>();
            _canvasGroup.blocksRaycasts = true;
            var safeRoot = SafeAreaFitter.CreateRoot("SafeArea", canvasGO.transform);

            var panel = new GameObject("Panel");
            panel.transform.SetParent(safeRoot, false);
            var panelRt = panel.AddComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.06f, 0.62f);
            panelRt.anchorMax = new Vector2(0.94f, 0.91f);
            panelRt.offsetMin = panelRt.offsetMax = Vector2.zero;
            var image = panel.AddComponent<Image>();
            image.color = new Color(0.06f, 0.08f, 0.12f, 0.92f);
            image.raycastTarget = false;
            var outline = panel.AddComponent<Outline>();
            outline.effectColor = new Color(0.45f, 0.72f, 1f, 0.75f);
            outline.effectDistance = new Vector2(2f, -2f);

            _titleText = MakeText(panel.transform, "Title", 32, FontStyles.Bold,
                                  new Vector2(0.05f, 0.69f), new Vector2(0.72f, 0.91f),
                                  TextAlignmentOptions.Left);
            _bodyText = MakeText(panel.transform, "Body", 28, FontStyles.Normal,
                                 new Vector2(0.05f, 0.22f), new Vector2(0.90f, 0.66f),
                                 TextAlignmentOptions.Left);
            _stepText = MakeText(panel.transform, "Step", 24, FontStyles.Bold,
                                 new Vector2(0.05f, 0.05f), new Vector2(0.42f, 0.18f),
                                 TextAlignmentOptions.Right);
            MakeCloseButton(panel.transform);
        }

        private void MakeCloseButton(Transform parent)
        {
            var go = new GameObject("CloseButton");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.84f, 0.68f);
            rt.anchorMax = new Vector2(0.96f, 0.92f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;

            var image = go.AddComponent<Image>();
            image.color = new Color(0.24f, 0.34f, 0.48f, 0.98f);
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.85f, 0.93f, 1f, 0.9f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var button = go.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.78f, 0.88f, 1f, 1f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
            button.onClick.AddListener(Hide);

            var text = MakeText(go.transform, "Label", 20, FontStyles.Bold,
                                Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
            text.text = LocalizationManager.Get("tutorial.first.close");
            text.enableAutoSizing = true;
            text.fontSizeMin = 14f;
            text.fontSizeMax = 20f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.outlineWidth = 0.12f;
            text.outlineColor = Color.black;
        }

        private static TextMeshProUGUI MakeText(Transform parent, string name, int fontSize, FontStyles style,
                                                Vector2 anchorMin, Vector2 anchorMax, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var text = go.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Max(14f, fontSize * 0.68f);
            text.fontSizeMax = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.margin = new Vector4(6f, 4f, 6f, 4f);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.outlineWidth = 0.12f;
            text.outlineColor = Color.black;
            return text;
        }

        private static string BodyKey(TutorialStep step) => step switch
        {
            TutorialStep.Match  => "tutorial.first.match",
            TutorialStep.Skill  => "tutorial.first.skill",
            TutorialStep.Intent => "tutorial.first.intent",
            TutorialStep.Reward => "tutorial.first.reward",
            _                   => "tutorial.first.match",
        };

        private enum TutorialStep
        {
            Hidden = 0,
            Match = 1,
            Skill = 2,
            Intent = 3,
            Reward = 4
        }
    }
}
