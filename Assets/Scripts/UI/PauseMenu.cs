using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Esc menu. It creates itself, so no scene or prefab has to contain it.
public class PauseMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private enum Page { Main, Levels, Controls, Camera, Video, Audio }

    private const float UI_HEIGHT = 720f;
    private const float PANEL_WIDTH = 640f;
    private const float PANEL_HEIGHT = 600f;
    private const float LABEL_WIDTH = 220f;
    private static readonly int[] FPS_CAPS = { -1, 30, 60, 120, 144, 240 };

    private Page page;
    private float previousTimeScale = 1f;
    private int rebindSlot = -1;
    // set after a key capture, so the click that was captured does not also press a button
    private bool swallowClick;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Spawn()
    {
        GameObject go = new GameObject("PauseMenu");
        DontDestroyOnLoad(go);
        go.AddComponent<PauseMenu>();
        Settings.Current.Apply();
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        page = Page.Main;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        rebindSlot = -1;
        Settings.Current.Save();
        Time.timeScale = previousTimeScale;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDestroy()
    {
        if (IsOpen) Close();
    }

    void Update()
    {
        if (swallowClick && !Input.GetMouseButton(0) && !Input.GetMouseButtonUp(0)) swallowClick = false;

        if (rebindSlot >= 0)
        {
            Capture();
            return;
        }

        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (!IsOpen) Open();
        else if (page == Page.Main) Close();
        else ShowPage(Page.Main);
    }

    private void Capture()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            rebindSlot = -1;
            return;
        }
        foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
        {
            // joystick-specific codes repeat the generic JoystickButton ones
            if (key == KeyCode.None || key >= KeyCode.Joystick1Button0 || !Input.GetKeyDown(key)) continue;
            Settings.Current.Bind((GameAction)(rebindSlot / Settings.SLOTS), rebindSlot % Settings.SLOTS, key);
            Settings.Current.Save();
            rebindSlot = -1;
            swallowClick = true;
            return;
        }
    }

    private void ShowPage(Page next)
    {
        page = next;
        Settings.Current.Save();
    }

    void OnGUI()
    {
        if (!IsOpen) return;

        float scale = Screen.height / UI_HEIGHT;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;

        GUI.Box(new Rect(0f, 0f, width, UI_HEIGHT), GUIContent.none);
        Rect panel = new Rect((width - PANEL_WIDTH) / 2f, (UI_HEIGHT - PANEL_HEIGHT) / 2f, PANEL_WIDTH, PANEL_HEIGHT);
        GUI.Box(panel, page == Page.Main ? "Paused" : page.ToString());

        GUI.enabled = rebindSlot < 0 && !swallowClick;
        GUILayout.BeginArea(new Rect(panel.x + 20f, panel.y + 40f, panel.width - 40f, panel.height - 60f));
        switch (page)
        {
            case Page.Main: DrawMain(); break;
            case Page.Levels: DrawLevels(); break;
            case Page.Controls: DrawControls(); break;
            case Page.Camera: DrawCamera(); break;
            case Page.Video: DrawVideo(); break;
            case Page.Audio: DrawAudio(); break;
        }
        if (page != Page.Main)
        {
            GUILayout.FlexibleSpace();
            if (Button("Back")) ShowPage(Page.Main);
        }
        GUILayout.EndArea();
        GUI.enabled = true;
    }

    private void DrawMain()
    {
        if (Button("Resume")) Close();
        if (Button("Restart level")) Load(SceneManager.GetActiveScene().name);
        if (Button("Level select")) ShowPage(Page.Levels);
        if (Button("Controls")) ShowPage(Page.Controls);
        if (Button("Mouse and camera")) ShowPage(Page.Camera);
        if (Button("Video")) ShowPage(Page.Video);
        if (Button("Audio")) ShowPage(Page.Audio);
        if (Button("Quit game"))
        {
            Settings.Current.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    private void DrawLevels()
    {
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string level = Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i));
            if (Button(level)) Load(level);
        }
    }

    private void DrawControls()
    {
        Settings settings = Settings.Current;
        GUILayout.Label("Click a slot, then press a key or mouse button. Esc cancels. X clears.");
        foreach (GameAction action in Enum.GetValues(typeof(GameAction)))
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(action.ToString(), GUILayout.Width(LABEL_WIDTH));
            for (int slot = 0; slot < Settings.SLOTS; slot++)
            {
                int index = (int)action * Settings.SLOTS + slot;
                KeyCode key = settings.Key(action, slot);
                string text = rebindSlot == index ? "press a key..." : key == KeyCode.None ? "-" : key.ToString();
                if (GUILayout.Button(text, GUILayout.Width(150f), GUILayout.Height(28f))) rebindSlot = index;
                if (GUILayout.Button("X", GUILayout.Width(28f), GUILayout.Height(28f)))
                    settings.Bind(action, slot, KeyCode.None);
            }
            GUILayout.EndHorizontal();
        }
        GUILayout.Space(10f);
        if (Button("Reset all settings to defaults"))
        {
            Settings.ResetToDefaults();
            Settings.Current.Apply();
        }
    }

    private void DrawCamera()
    {
        Settings settings = Settings.Current;
        settings.sensitivity = Slider("Mouse sensitivity", settings.sensitivity, 0.1f, 3f, "0.00");
        settings.invertY = GUILayout.Toggle(settings.invertY, "Invert mouse Y");
        settings.fov = Mathf.Round(Slider("Field of view (vertical)", settings.fov, 50f, 110f, "0"));
        settings.cameraTilt = GUILayout.Toggle(settings.cameraTilt, "Camera tilt on wall run");
    }

    private void DrawVideo()
    {
        Settings settings = Settings.Current;

        // Unity saves the resolution and window mode itself
        bool fullscreen = GUILayout.Toggle(Screen.fullScreen, "Fullscreen");
        if (fullscreen != Screen.fullScreen) Screen.fullScreen = fullscreen;

        var sizes = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Distinct().ToList();
        int size = sizes.IndexOf(new Vector2Int(Screen.width, Screen.height));
        int step = Stepper("Resolution", $"{Screen.width} x {Screen.height}");
        if (step != 0 && sizes.Count > 0)
        {
            Vector2Int next = sizes[Mathf.Clamp(size + step, 0, sizes.Count - 1)];
            Screen.SetResolution(next.x, next.y, Screen.fullScreenMode);
        }

        step = Stepper("Quality", QualitySettings.names[QualitySettings.GetQualityLevel()]);
        if (step != 0)
        {
            settings.quality = Mathf.Clamp(QualitySettings.GetQualityLevel() + step, 0, QualitySettings.names.Length - 1);
            settings.Apply();
        }

        bool vsync = GUILayout.Toggle(QualitySettings.vSyncCount > 0, "VSync");
        if (vsync != QualitySettings.vSyncCount > 0)
        {
            settings.vsync = vsync ? 1 : 0;
            settings.Apply();
        }

        step = Stepper("FPS limit (VSync off)", settings.maxFps < 0 ? "Unlimited" : settings.maxFps.ToString());
        if (step != 0)
        {
            int cap = Mathf.Max(0, Array.IndexOf(FPS_CAPS, settings.maxFps));
            settings.maxFps = FPS_CAPS[Mathf.Clamp(cap + step, 0, FPS_CAPS.Length - 1)];
            settings.Apply();
        }
    }

    private void DrawAudio()
    {
        Settings settings = Settings.Current;
        settings.volume = Slider("Master volume", settings.volume, 0f, 1f, "0%");
        AudioListener.volume = settings.volume;
    }

    private void Load(string level)
    {
        Close();
        Time.timeScale = 1f;
        SceneManager.LoadScene(level);
    }

    private static bool Button(string text) => GUILayout.Button(text, GUILayout.Height(34f));

    private static float Slider(string label, float value, float min, float max, string format)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, GUILayout.Width(LABEL_WIDTH));
        value = GUILayout.HorizontalSlider(value, min, max, GUILayout.ExpandWidth(true));
        GUILayout.Label(value.ToString(format), GUILayout.Width(60f));
        GUILayout.EndHorizontal();
        return value;
    }

    // Returns -1 or 1 on the frame an arrow is clicked.
    private static int Stepper(string label, string value)
    {
        int step = 0;
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, GUILayout.Width(LABEL_WIDTH));
        if (GUILayout.Button("<", GUILayout.Width(40f))) step = -1;
        GUILayout.Label(value, GUILayout.Width(200f));
        if (GUILayout.Button(">", GUILayout.Width(40f))) step = 1;
        GUILayout.EndHorizontal();
        return step;
    }
}
