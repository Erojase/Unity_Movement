using NUnit.Framework;
using UnityEngine;

public class SettingsTests
{
    private string saved;

    [SetUp]
    public void SetUp()
    {
        saved = PlayerPrefs.GetString(Settings.PREFS_KEY, null);
        PlayerPrefs.DeleteKey(Settings.PREFS_KEY);
        Settings.Load();
    }

    [TearDown]
    public void TearDown()
    {
        if (string.IsNullOrEmpty(saved)) PlayerPrefs.DeleteKey(Settings.PREFS_KEY);
        else PlayerPrefs.SetString(Settings.PREFS_KEY, saved);
        PlayerPrefs.Save();
        Settings.Load();
    }

    [Test]
    public void Bind_UsedKey_SwapsWithOldOwner()
    {
        Settings.Current.Bind(GameAction.Jump, 0, KeyCode.W);

        Assert.AreEqual(KeyCode.W, Settings.Current.Key(GameAction.Jump, 0));
        Assert.AreEqual(KeyCode.Space, Settings.Current.Key(GameAction.Forward, 0));
    }

    [Test]
    public void Bind_None_ClearsOnlyThatSlot()
    {
        Settings.Current.Bind(GameAction.Forward, 0, KeyCode.None);

        Assert.AreEqual(KeyCode.None, Settings.Current.Key(GameAction.Forward, 0));
        Assert.AreEqual(KeyCode.None, Settings.Current.Key(GameAction.Jump, 1));
        Assert.AreEqual(KeyCode.UpArrow, Settings.Current.Key(GameAction.Forward, 1));
    }

    [Test]
    public void SaveAndLoad_KeepsValues()
    {
        Settings.Current.fov = 95f;
        Settings.Current.Bind(GameAction.Run, 0, KeyCode.E);
        Settings.Current.Save();

        Settings loaded = Settings.Load();

        Assert.AreEqual(95f, loaded.fov);
        Assert.AreEqual(KeyCode.E, loaded.Key(GameAction.Run, 0));
    }

    [Test]
    public void Load_UnreadableData_UsesDefaults()
    {
        PlayerPrefs.SetString(Settings.PREFS_KEY, "not json");
        UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, "Settings: saved options are unreadable, using defaults.");

        Assert.AreEqual(KeyCode.Space, Settings.Load().Key(GameAction.Jump, 0));
    }
}
