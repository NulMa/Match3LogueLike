using System.Collections;
using Match3.Combat;
using Match3.Core;
using TMPro;
using UnityEngine;

namespace Match3.UI
{
    // Phase 0: 단순 생성·코루틴. Phase 1에서 ObjectPool로 교체 예정.
    public class DamageNumberUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text _damageTextPrefab;
        [SerializeField] private RectTransform _enemyAnchor;
        [SerializeField] private RectTransform _playerAnchor;
        [SerializeField] private float _floatDistance = 60f;
        [SerializeField] private float _duration = 0.8f;

        private int  _lastPlayerShield;
        private bool _hasPlayerShieldSnapshot;

        private static readonly Color EnemyDamageColor  = new Color(1f, 0.88f, 0.42f);
        private static readonly Color PlayerDamageColor = new Color(1f, 0.34f, 0.28f);
        private static readonly Color HealColor         = new Color(0.38f, 1f, 0.48f);
        private static readonly Color ShieldColor       = new Color(0.42f, 0.82f, 1f);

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
            var txt = Instantiate(_damageTextPrefab, anchor);
            txt.text = text;
            txt.color = color;
            txt.rectTransform.localScale = Vector3.one * scale;

            var startPos = txt.rectTransform.anchoredPosition;
            var endPos   = startPos + Vector2.up * _floatDistance;
            float t = 0f;

            while (t < 1f)
            {
                t += Time.deltaTime / _duration;
                txt.rectTransform.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
                txt.color = new Color(color.r, color.g, color.b, 1f - t);
                yield return null;
            }

            Destroy(txt.gameObject);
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
            _matchClip     = MakeTone("SFX_Match",     720f,  940f, 0.065f, Wave.Sine);
            _cascadeClip   = MakeTone("SFX_Cascade",   820f, 1220f, 0.075f, Wave.Triangle);
            _specialClip   = MakeTone("SFX_Special",   220f,  880f, 0.16f,  Wave.Saw);
            _skillClip     = MakeTone("SFX_Skill",     420f,  620f, 0.12f,  Wave.Square);
            _enemyHitClip  = MakeTone("SFX_EnemyHit",  160f,  110f, 0.09f,  Wave.Noise);
            _playerHitClip = MakeTone("SFX_PlayerHit", 120f,   70f, 0.12f,  Wave.Noise);
            _healClip      = MakeTone("SFX_Heal",      520f,  900f, 0.14f,  Wave.Sine);
            _rewardClip    = MakeTone("SFX_Reward",    660f, 1320f, 0.12f,  Wave.Triangle);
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
}
