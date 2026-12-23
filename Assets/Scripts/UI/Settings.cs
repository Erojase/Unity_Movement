using System;
using UnityEngine;

public enum GameAction { Forward, Back, Left, Right, Jump, Run, Crouch, Attack, Grapple }

// Player options, saved as one JSON string in PlayerPrefs.
[Serializable]
public class Settings
{
    public const string PREFS_KEY = "settings";
    public const int SLOTS = 2;

    // multiplies PlayerMov.sensitivity
    public float sensitivity = 1f;
    public bool invertY = false;
    // vertical, in degrees
    public float fov = 60f;
    public bool cameraTilt = true;
    public float volume = 1f;
    // -1 keeps what the quality level or platform sets
    public int quality = -1;
    public int vsync = -1;
    public int maxFps = -1;
    // SLOTS entries per action
    public KeyCode[] keys = DefaultKeys();

    private static Settings current;
    public static Settings Current => current ?? (current = Load());

    private static KeyCode[] DefaultKeys() => new[]
    {
        KeyCode.W, KeyCode.UpArrow,
        KeyCode.S, KeyCode.DownArrow,
        KeyCode.A, KeyCode.LeftArrow,
        KeyCode.D, KeyCode.RightArrow,
        KeyCode.Space, KeyCode.None,
        KeyCode.LeftShift, KeyCode.None,
        KeyCode.LeftControl, KeyCode.None,
        KeyCode.Mouse0, KeyCode.None,
        KeyCode.Mouse1, KeyCode.None
    };

    public static Settings Load()
    {
        Settings loaded = new Settings();
        try
        {
            JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(PREFS_KEY, "{}"), loaded);
        }
        catch (ArgumentException)
        {
            Debug.LogWarning("Settings: saved options are unreadable, using defaults.");
            loaded = new Settings();
        }
        if (loaded.keys == null || loaded.keys.Length != DefaultKeys().Length) loaded.keys = DefaultKeys();
        return current = loaded;
    }

    public void Save()
    {
        PlayerPrefs.SetString(PREFS_KEY, JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }

    public static void ResetToDefaults()
    {
        current = new Settings();
        current.Save();
    }

    public KeyCode Key(GameAction action, int slot) => keys[(int)action * SLOTS + slot];

    // A key drives one action: a slot that already had it gets the replaced key.
    public void Bind(GameAction action, int slot, KeyCode key)
    {
        int target = (int)action * SLOTS + slot;
        if (key != KeyCode.None)
        {
            int other = Array.IndexOf(keys, key);
            if (other >= 0) keys[other] = keys[target];
        }
        keys[target] = key;
    }

    public static bool Held(GameAction action) =>
        Input.GetKey(Current.Key(action, 0)) || Input.GetKey(Current.Key(action, 1));

    public static bool Down(GameAction action) =>
        Input.GetKeyDown(Current.Key(action, 0)) || Input.GetKeyDown(Current.Key(action, 1));

    public static float Axis(GameAction negative, GameAction positive) =>
        (Held(positive) ? 1f : 0f) - (Held(negative) ? 1f : 0f);

    // Applies the options that are not read every frame.
    public void Apply()
    {
        AudioListener.volume = volume;
        // the quality level overwrites vsync, so it goes first
        if (quality >= 0) QualitySettings.SetQualityLevel(quality, true);
        if (vsync >= 0) QualitySettings.vSyncCount = vsync;
        Application.targetFrameRate = maxFps;
    }
}
