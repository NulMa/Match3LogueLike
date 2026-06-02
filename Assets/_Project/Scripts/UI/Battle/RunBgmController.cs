using System.Collections;
using Match3.Core;
using Match3.Data;
using Match3.Roguelike;
using UnityEngine;

namespace Match3.UI
{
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

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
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
}
