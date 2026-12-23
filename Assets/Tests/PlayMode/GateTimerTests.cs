using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class GateTimerTests
{
    private const string BEST = "bestTime";
    private readonly List<GameObject> spawned = new List<GameObject>();
    private bool hadBest;
    private float oldBest;

    [SetUp]
    public void SetUp()
    {
        hadBest = PlayerPrefs.HasKey(BEST);
        oldBest = PlayerPrefs.GetFloat(BEST);
        PlayerPrefs.DeleteKey(BEST);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in spawned) Object.DestroyImmediate(go);
        spawned.Clear();
        if (hadBest) PlayerPrefs.SetFloat(BEST, oldBest);
        else PlayerPrefs.DeleteKey(BEST);
        PlayerPrefs.Save();
    }

    private GameObject Spawn(params System.Type[] components)
    {
        GameObject go = new GameObject("test", components);
        spawned.Add(go);
        return go;
    }

    private Timer SpawnTimer()
    {
        Timer timer = Spawn().AddComponent<Timer>();
        timer.label = Spawn(typeof(Text)).GetComponent<Text>();
        return timer;
    }

    private void Finish(Timer timer)
    {
        GameObject finish = Spawn(typeof(BoxCollider));
        finish.tag = "finish";
        timer.SendMessage("OnTriggerEnter", finish.GetComponent<Collider>());
    }

    [Test]
    public void Format_61point5_Is_01_01_50()
    {
        Assert.AreEqual("01:01:50", Timer.Format(61.5f));
    }

    [UnityTest]
    public IEnumerator Finish_StopsAndSavesBestTime()
    {
        Timer timer = SpawnTimer();
        yield return null;
        yield return null;

        Finish(timer);
        float stopped = timer.Elapsed;
        yield return null;

        Assert.IsFalse(timer.Running);
        Assert.AreEqual(stopped, timer.Elapsed);
        Assert.AreEqual(stopped, PlayerPrefs.GetFloat(BEST, -1f));
        Assert.AreEqual(Timer.Format(stopped), timer.label.text);
    }

    [UnityTest]
    public IEnumerator SlowerFinish_KeepsOldBestTime()
    {
        PlayerPrefs.SetFloat(BEST, 0.01f); // TearDown restores the real value
        Timer timer = SpawnTimer();
        yield return new WaitForSeconds(0.1f);

        Finish(timer);

        Assert.Greater(timer.Elapsed, 0.01f);
        Assert.AreEqual(0.01f, PlayerPrefs.GetFloat(BEST));
    }

    [UnityTest]
    public IEnumerator ResetRun_RestartsFinishedTimer()
    {
        Timer timer = SpawnTimer();
        yield return null;
        Finish(timer);

        timer.ResetRun();
        Assert.IsTrue(timer.Running);
        Assert.AreEqual(0f, timer.Elapsed);
        yield return null;

        Assert.Greater(timer.Elapsed, 0f);
    }

    [UnityTest]
    public IEnumerator MissingLabel_LogsOneError()
    {
        LogAssert.Expect(LogType.Error, "Timer: label is not assigned.");
        Spawn().AddComponent<Timer>();
        yield return null;
        yield return null;
        LogAssert.NoUnexpectedReceived();
    }

    [UnityTest]
    public IEnumerator Gate_MovesPlayerTaggedObjectAndSetsYaw()
    {
        TPGate gate = Spawn(typeof(BoxCollider)).AddComponent<TPGate>();
        gate.Teleport = new Vector3(10f, 5f, -3f);
        gate.exitYaw = 90f;

        GameObject player = Spawn(typeof(CharacterController));
        player.tag = "Player";
        player.transform.position = new Vector3(100f, 0f, 0f);

        gate.SendMessage("OnTriggerEnter", player.GetComponent<Collider>());

        Assert.Less(Vector3.Distance(gate.Teleport, player.transform.position), 0.001f);
        Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 90f, 0f), player.transform.rotation), 0.1f);
        Assert.IsTrue(player.GetComponent<CharacterController>().enabled);
        Assert.IsFalse(gate.canTP);
        yield return null;
    }

    [UnityTest]
    public IEnumerator Gate_TeleportsPlayerWhoStaysThroughCooldown()
    {
        GameObject box = Spawn(typeof(BoxCollider));
        box.transform.position = new Vector3(100f, 0f, 0f);
        box.GetComponent<BoxCollider>().isTrigger = true;
        TPGate gate = box.AddComponent<TPGate>();
        gate.Teleport = new Vector3(10f, 5f, -3f);
        gate.canTP = false;

        GameObject player = Spawn(typeof(CharacterController));
        player.tag = "Player";
        player.transform.position = box.transform.position;
        yield return new WaitForSeconds(0.1f);
        Assert.Less(Vector3.Distance(box.transform.position, player.transform.position), 0.1f);

        gate.canTP = true; // the cooldown ends
        yield return new WaitForSeconds(0.1f);
        Assert.Less(Vector3.Distance(gate.Teleport, player.transform.position), 0.1f);
    }

    [TestCase(0f)]
    [TestCase(180f)]
    public void Gate_TurnsVelocityKeepsRollAndReleasesGrapple(float roll)
    {
        TPGate gate = Spawn(typeof(BoxCollider)).AddComponent<TPGate>();
        gate.Teleport = new Vector3(10f, 500f, -3f);
        gate.exitYaw = 120f;

        GameObject player = Spawn(typeof(CharacterController));
        player.tag = "Player";
        player.transform.position = new Vector3(100f, 500f, 0f);
        player.transform.rotation = Quaternion.Euler(0f, 30f, roll);
        GameObject cam = new GameObject("Cam", typeof(Camera));
        cam.transform.SetParent(player.transform, false);
        PlayerMov mov = player.AddComponent<PlayerMov>();
        mov.enabled = false;
        Grappling grapple = cam.AddComponent<Grappling>();

        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        spawned.Add(wall);
        wall.transform.position = player.transform.position + player.transform.forward * 10f;
        wall.transform.localScale = Vector3.one * 4f;
        Physics.SyncTransforms();
        Assert.IsTrue(grapple.TryAttach());
        mov.velocity = player.transform.forward * 20f + Vector3.up * 3f;

        gate.SendMessage("OnTriggerEnter", player.GetComponent<Collider>());

        Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 120f, roll), player.transform.rotation), 0.1f);
        Assert.Less(Vector3.Distance(player.transform.forward * 20f + Vector3.up * 3f, mov.velocity), 0.01f);
        Assert.IsFalse(cam.GetComponent<LineRenderer>().enabled, "The rope must be released");
    }
}
