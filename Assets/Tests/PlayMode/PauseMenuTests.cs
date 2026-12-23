using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PauseMenuTests
{
    [UnityTest]
    public IEnumerator OpenAndClose_FreezesAndRestoresTime()
    {
        PauseMenu menu = Object.FindFirstObjectByType<PauseMenu>();
        Assert.IsNotNull(menu, "the menu must create itself");

        menu.Open();
        yield return null; // lets OnGUI and Update run while open
        Assert.IsTrue(PauseMenu.IsOpen);
        Assert.AreEqual(0f, Time.timeScale);

        menu.Close();
        Assert.IsFalse(PauseMenu.IsOpen);
        Assert.AreEqual(1f, Time.timeScale);
    }
}
