using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace DartGame
{
    public enum Sfx
    {
        Thud,
        Clink,
        Clack,
        Clatter,
        Whoosh,
        Pull,
        Click,
        Applause,
        FlightHit,
        Fanfare
    }

    /// <summary>Plays the procedurally synthesised sounds through a small pool of 3D audio sources.</summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        readonly Dictionary<Sfx, List<AudioClip>> m_Clips = new Dictionary<Sfx, List<AudioClip>>();
        readonly List<AudioSource> m_Pool = new List<AudioSource>();
        AudioSource m_Ui;
        AudioSource m_Ambience;
        int m_Next;
        readonly Rng m_Rng = new Rng(42);

        Task<Dictionary<Sfx, List<float[]>>> m_Synthesis;

        void Awake()
        {
            Instance = this;
            for (int i = 0; i < 10; i++)
            {
                var go = new GameObject("Sfx " + i);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.minDistance = 0.6f;
                src.maxDistance = 25f;
                src.dopplerLevel = 0f;
                m_Pool.Add(src);
            }
            m_Ui = gameObject.AddComponent<AudioSource>();
            m_Ui.playOnAwake = false;
            m_Ui.spatialBlend = 0f;

            m_Ambience = gameObject.AddComponent<AudioSource>();
            m_Ambience.playOnAwake = false;
            m_Ambience.spatialBlend = 0f;
            m_Ambience.loop = true;
            m_Ambience.volume = 0.18f;

            // Synthesis is pure maths - do it off the main thread.
            m_Synthesis = Task.Run(Synthesise);
        }

        static Dictionary<Sfx, List<float[]>> Synthesise()
        {
            var d = new Dictionary<Sfx, List<float[]>>();
            void Add(Sfx s, float[] data)
            {
                if (!d.TryGetValue(s, out var list)) d[s] = list = new List<float[]>();
                list.Add(data);
            }
            for (int i = 0; i < 5; i++) Add(Sfx.Thud, ProceduralAudio.BoardThud(100 + i));
            for (int i = 0; i < 3; i++) Add(Sfx.Clink, ProceduralAudio.WireClink(200 + i));
            for (int i = 0; i < 3; i++) Add(Sfx.Clack, ProceduralAudio.DartClack(300 + i));
            for (int i = 0; i < 3; i++) Add(Sfx.Clatter, ProceduralAudio.FloorClatter(400 + i));
            for (int i = 0; i < 2; i++) Add(Sfx.Whoosh, ProceduralAudio.Whoosh(500 + i));
            for (int i = 0; i < 3; i++) Add(Sfx.Pull, ProceduralAudio.PullOut(600 + i));
            Add(Sfx.Click, ProceduralAudio.UiClick(700));
            Add(Sfx.Applause, ProceduralAudio.Applause(800));
            Add(Sfx.FlightHit, ProceduralAudio.PullOut(900));
            Add(Sfx.Fanfare, ProceduralAudio.Fanfare(950));
            Add((Sfx)(-1), ProceduralAudio.RoomTone(1000));
            return d;
        }

        void Update()
        {
            if (m_Synthesis == null || !m_Synthesis.IsCompleted) return;
            if (m_Synthesis.IsFaulted)
            {
                Debug.LogError("DartGame: sound synthesis failed: " + m_Synthesis.Exception);
                m_Synthesis = null;
                return;
            }
            var result = m_Synthesis.Result;
            m_Synthesis = null;
            foreach (var kv in result)
            {
                var clips = new List<AudioClip>();
                int n = 0;
                foreach (var samples in kv.Value)
                {
                    var clip = AudioClip.Create(kv.Key + "_" + n++, samples.Length, 1, ProceduralAudio.SampleRate, false);
                    clip.SetData(samples, 0);
                    clips.Add(clip);
                }
                if ((int)kv.Key == -1)
                {
                    m_Ambience.clip = clips[0];
                    if (m_AmbienceWanted) m_Ambience.Play();
                }
                else
                {
                    m_Clips[kv.Key] = clips;
                }
            }
        }

        bool m_AmbienceWanted = true;

        public void SetVolume(float volume) => AudioListener.volume = Mathf.Clamp01(volume);

        public void SetAmbience(bool on)
        {
            m_AmbienceWanted = on;
            if (m_Ambience.clip == null) return;
            if (on && !m_Ambience.isPlaying) m_Ambience.Play();
            else if (!on && m_Ambience.isPlaying) m_Ambience.Stop();
        }

        AudioClip Pick(Sfx s)
        {
            if (!m_Clips.TryGetValue(s, out var list) || list.Count == 0) return null;
            return list[m_Rng.Range(0, list.Count)];
        }

        /// <summary>Plays a positional sound if the audio manager exists.</summary>
        public static void Play(Sfx s, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            if (Instance != null) Instance.PlayAt(s, position, volume, pitch);
        }

        public static void Ui(Sfx s, float volume = 1f)
        {
            if (Instance != null) Instance.PlayUi(s, volume);
        }

        public void PlayAt(Sfx s, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            var clip = Pick(s);
            if (clip == null) return;
            var src = m_Pool[m_Next];
            m_Next = (m_Next + 1) % m_Pool.Count;
            src.transform.position = position;
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume);
            src.pitch = pitch * m_Rng.Range(0.96f, 1.04f);
            src.Play();
        }

        public void PlayUi(Sfx s, float volume = 1f)
        {
            var clip = Pick(s);
            if (clip != null) m_Ui.PlayOneShot(clip, volume);
        }
    }
}
