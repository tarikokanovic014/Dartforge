using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DartGame
{
    /// <summary>
    /// Entry point of the dart game. Put it on an empty GameObject in an otherwise empty scene: it builds the
    /// room, the board, lights, camera, audio, UI and game systems procedurally at start-up.
    /// </summary>
    [DisallowMultipleComponent]
    public class DartGameBootstrap : MonoBehaviour
    {
        [Tooltip("Seed of the procedural board (fibres, wear, old holes).")]
        public int boardSeed = 1234;

        GameSettings m_Settings;
        DartLibrary m_Library;
        AudioManager m_Audio;
        PostFx m_Post;
        CameraRig m_Rig;
        GameUI m_Ui;
        RoomBuilder m_Room;
        Dartboard m_Board;
        ThrowController m_Throw;
        MatchController m_Match;
        WorkshopController m_Workshop;
        BoardLighting m_AppliedLighting;
        Venue m_AppliedVenue;
        BoardColors m_AppliedColors;
        bool m_FaceBusy;
        bool m_Ready;

        T Child<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        void Awake()
        {
            Application.targetFrameRate = 120;
            Time.timeScale = 1f;
            m_Settings = GameSettings.Load();
            m_Library = new DartLibrary();

            m_Audio = Child<AudioManager>("Audio");
            m_Post = Child<PostFx>("Post Processing");
            m_Post.Build();
            m_Rig = Child<CameraRig>("Camera Rig");
            m_Rig.Init(m_Post);
            m_Ui = Child<GameUI>("UI");
            m_Ui.Init(m_Settings, m_Library, m_Rig.Camera);
            m_Ui.ShowLoading("Starte ...", 0f);
        }

        void Start()
        {
            StartCoroutine(Boot());
        }

        IEnumerator Boot()
        {
            yield return null;
            m_Ui.ShowLoading("Baue den Dart-Raum ...", 0.08f);
            yield return null;

            DartTextures.EnsureCreated();
            m_Room = Child<RoomBuilder>("Room");
            m_AppliedLighting = m_Settings.lighting;
            m_AppliedVenue = m_Settings.venue;
            yield return m_Room.Build(m_Settings.venue, m_Settings.lighting);
            m_Ui.ShowLoading("Presse das Sisal-Board ...", 0.25f);
            yield return null;

            m_AppliedColors = m_Settings.boardColors;
            var task = StartFaceGeneration(m_Settings.boardColors);
            float t = 0f;
            while (!task.IsCompleted)
            {
                t += Time.unscaledDeltaTime;
                m_Ui.ShowLoading("Presse das Sisal-Board ...", 0.25f + 0.55f * (1f - Mathf.Exp(-t / (m_Settings.ultraTextures ? 3f : 1f))));
                yield return null;
            }
            if (task.IsFaulted)
            {
                Debug.LogError("DartGame: board generation failed: " + task.Exception);
                m_Ui.ShowLoading("Fehler beim Erzeugen des Boards - siehe Konsole.", 1f);
                yield break;
            }

            m_Ui.ShowLoading("Spanne die Drahtspinne ...", 0.85f);
            yield return null;
            var boardGo = new GameObject("Dartboard");
            boardGo.transform.SetParent(transform, false);
            boardGo.transform.position = new Vector3(0f, BoardGeometry.CenterHeight, 0f);
            m_Board = boardGo.AddComponent<Dartboard>();
            try
            {
                m_Board.Build(task.Result, m_Settings.Appearance);

                m_Throw = Child<ThrowController>("Throw Controller");
                m_Throw.Init(m_Settings, m_Rig, m_Board, m_Ui.IsPointerOverUI);
                m_Match = Child<MatchController>("Match");
                m_Match.Init(m_Settings, m_Library, m_Board, m_Throw, m_Rig, m_Ui, m_Room);
                m_Workshop = Child<WorkshopController>("Workshop");
                m_Workshop.Init(m_Library, m_Rig, m_Ui, m_Room);

                WireEvents();
                ApplySettings();
            }
            catch (System.Exception e)
            {
                // Never hang silently on the loading screen: say what happened.
                Debug.LogError("DARTFORGE: Start fehlgeschlagen: " + e);
                m_Ui.ShowLoading("Fehler beim Start – bitte Screenshot der Konsole schicken.", 1f);
                yield break;
            }

            m_Ui.ShowLoading("Poliere die Barrels ...", 0.95f);
            yield return null;
            yield return null;
            m_Room.RefreshReflections();
            yield return null;

            m_Ui.HideLoading();
            m_Ui.ShowMainMenu();
            m_Rig.SetMode(CameraMode.Menu);
            m_Ready = true;
        }

        void WireEvents()
        {
            m_Ui.StartMatchRequested += s =>
            {
                m_Ui.HideScreens();
                m_Match.StartMatch(s);
            };
            m_Ui.TrainingRequested += () =>
            {
                m_Ui.HideScreens();
                m_Match.StartTraining(m_Library.Active);
            };
            m_Ui.WorkshopRequested += () =>
            {
                m_Ui.HideScreens();
                m_Workshop.Open();
            };
            m_Ui.ResumeRequested += () => m_Match.SetPaused(false);
            m_Ui.PauseRequested += () => m_Match.SetPaused(true);
            m_Ui.MainMenuRequested += BackToMenu;
            m_Ui.RematchRequested += () =>
            {
                m_Ui.HideScreens();
                m_Match.Rematch();
            };
            m_Ui.SettingsChanged += ApplySettings;
            m_Ui.ShowcaseRequested += on =>
            {
                if (m_Match.InMatch) return;
                m_Rig.SetMode(on ? CameraMode.Showcase : CameraMode.Menu, 1.4f);
            };

            m_Workshop.BackRequested += () =>
            {
                m_Workshop.Close();
                m_Ui.ShowMainMenu();
                m_Rig.SetMode(CameraMode.Menu, 1.5f);
                m_Room.RefreshReflections();
            };
            m_Workshop.TestThrowRequested += design =>
            {
                m_Workshop.Close();
                m_Match.StartTraining(design);
            };
        }

        void BackToMenu()
        {
            m_Match.Abort();
            if (m_Workshop.IsOpen) m_Workshop.Close();
            Cursor.visible = true;
            m_Ui.ShowMainMenu();
        }

        Task<SisalTextureGenerator.Result> StartFaceGeneration(BoardColors colors)
        {
            int size = m_Settings.ultraTextures ? 4096 : 2048;
            float wear = m_Settings.boardWear;
            int seed = boardSeed;
            return Task.Run(() => SisalTextureGenerator.Generate(size, wear, seed, colors));
        }

        /// <summary>New board colours: the face is printed again in the background and swapped when ready.</summary>
        IEnumerator RepaintBoard()
        {
            m_FaceBusy = true;
            while (m_Board != null && m_Settings.boardColors != m_AppliedColors)
            {
                var colors = m_Settings.boardColors;
                var task = StartFaceGeneration(colors);
                while (!task.IsCompleted) yield return null;
                if (task.IsFaulted)
                {
                    Debug.LogWarning("DARTFORGE: Board-Farben konnten nicht erzeugt werden: " + task.Exception);
                    break;
                }
                m_Board.SetFace(task.Result);
                m_AppliedColors = colors;
            }
            m_FaceBusy = false;
        }

        IEnumerator ChangeVenue()
        {
            while (m_Room.IsSwitching) yield return null;
            while (m_AppliedVenue != m_Settings.venue)
            {
                var venue = m_Settings.venue;
                yield return m_Room.SwitchVenue(venue);
                m_AppliedVenue = venue;
            }
        }

        void ApplySettings()
        {
            if (m_Room != null && m_Settings.lighting != m_AppliedLighting)
            {
                m_AppliedLighting = m_Settings.lighting;
                m_Room.SetLighting(m_Settings.lighting);
            }
            if (m_Room != null && m_Settings.venue != m_AppliedVenue && !m_Room.IsSwitching) StartCoroutine(ChangeVenue());
            if (m_Board != null)
            {
                var look = m_Settings.Appearance;
                var current = m_Board.Appearance;
                if (look.Spider != current.Spider || look.Numbers != current.Numbers || look.Surround != current.Surround || look.Logo != current.Logo)
                    m_Board.ApplyAppearance(look);
                if (m_Settings.boardColors != m_AppliedColors && !m_FaceBusy) StartCoroutine(RepaintBoard());
            }
            m_Post.SetDepthOfField(m_Settings.depthOfField);
            m_Audio.SetVolume(m_Settings.masterVolume);
            m_Audio.SetAmbience(m_Settings.ambience);
            m_Rig.ThrowFov = m_Settings.fieldOfView;
            m_Ui.RefreshControlsHelp();
        }

        void Update()
        {
            if (!m_Ready) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f12Key.wasPressedThisFrame) TakeScreenshot();
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (m_Match.InMatch && m_Match.Game != null && !m_Match.Game.IsFinished)
                    m_Match.SetPaused(!m_Match.IsPaused);
                else if (m_Workshop.IsOpen)
                {
                    m_Workshop.Close();
                    m_Ui.ShowMainMenu();
                    m_Rig.SetMode(CameraMode.Menu, 1.5f);
                }
            }
        }

        /// <summary>F12: saves a screenshot to Pictures/DARTFORGE (handy for showing the game, e.g. on GitHub).</summary>
        void TakeScreenshot()
        {
            try
            {
                string pictures = System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyPictures);
                if (string.IsNullOrEmpty(pictures)) pictures = Application.persistentDataPath;
                string folder = System.IO.Path.Combine(pictures, "DARTFORGE");
                System.IO.Directory.CreateDirectory(folder);
                string file = System.IO.Path.Combine(folder, "DARTFORGE_" + System.DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".png");
                ScreenCapture.CaptureScreenshot(file);
                AudioManager.Ui(Sfx.Click, 0.8f);
                m_Ui.Message("Screenshot", UIKit.Cream, 1.4f, "GESPEICHERT IN BILDER / DARTFORGE");
                Debug.Log("DARTFORGE: Screenshot gespeichert: " + file);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("DARTFORGE: Screenshot fehlgeschlagen: " + e.Message);
            }
        }

        void OnApplicationQuit()
        {
            m_Settings?.Save();
        }
    }
}
