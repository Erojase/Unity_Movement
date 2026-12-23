using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class SlashTests
{
    private GameObject player;
    private GameObject target;
    private Transform katana;
    private Slash slash;

    [SetUp]
    public void SetUp()
    {
        player = new GameObject("player");
        katana = new GameObject("katana").transform;
        katana.SetParent(player.transform, false);
        katana.localPosition = new Vector3(0f, 0f, 0.5f);

        slash = player.AddComponent<Slash>();
        slash.katana = katana;
        slash.swingDuration = 0.1f;
    }

    [TearDown]
    public void TearDown()
    {
        if (player != null) Object.DestroyImmediate(player);
        if (target != null) Object.DestroyImmediate(target);
    }

    [UnityTest]
    public IEnumerator Swing_RestoresLocalPose_WhenParentMoves()
    {
        yield return null;
        Vector3 pos = katana.localPosition;
        Quaternion rot = katana.localRotation;

        slash.Swing();
        player.transform.position = new Vector3(10f, 0f, 0f);
        katana.localPosition = Vector3.one;
        katana.localRotation = Quaternion.Euler(0f, 90f, 0f);
        yield return new WaitForSeconds(0.3f);

        Assert.That(Vector3.Distance(katana.localPosition, pos), Is.LessThan(0.001f));
        Assert.That(Quaternion.Angle(katana.localRotation, rot), Is.LessThan(0.1f));
    }

    [UnityTest]
    public IEnumerator Swing_WhileSwinging_IsIgnored()
    {
        yield return null;
        Vector3 pos = katana.localPosition;

        slash.Swing();
        katana.localPosition = Vector3.one;
        slash.Swing(); // if accepted, Vector3.one would be saved as the rest pose
        yield return new WaitForSeconds(0.3f);

        Assert.That(Vector3.Distance(katana.localPosition, pos), Is.LessThan(0.001f));
    }

    [UnityTest]
    public IEnumerator Swing_HitsEachBodyOnce()
    {
        target = new GameObject("target");
        target.transform.position = new Vector3(0f, 0f, 1f);
        Rigidbody body = target.AddComponent<Rigidbody>();
        body.useGravity = false;
        target.AddComponent<SphereCollider>();
        target.AddComponent<BoxCollider>();
        slash.hitImpulse = 5f;
        yield return new WaitForFixedUpdate();

        slash.Swing();
        yield return new WaitForSeconds(0.3f);
        yield return new WaitForFixedUpdate();

        // mass 1: one impulse of 5 gives 5 m/s; repeated hits would add up.
        Assert.That(body.linearVelocity.magnitude, Is.EqualTo(5f).Within(0.01f));
    }

    [UnityTest]
    public IEnumerator Swing_SkipsPlayerChildren_NotSiblings()
    {
        GameObject container = new GameObject("container");
        player.transform.SetParent(container.transform);
        Rigidbody own = SpawnBody(player.transform);
        Rigidbody sibling = SpawnBody(container.transform);
        target = container; // destroyed in TearDown
        slash.hitImpulse = 5f;
        yield return new WaitForFixedUpdate();

        slash.Swing();
        yield return new WaitForSeconds(0.3f);
        yield return new WaitForFixedUpdate();

        Assert.That(own.linearVelocity.magnitude, Is.LessThan(0.01f));
        Assert.That(sibling.linearVelocity.magnitude, Is.GreaterThan(1f));
    }

    [UnityTest]
    public IEnumerator Click_SwingsOnlyIfCursorWasAlreadyLocked([Values(false, true)] bool locked)
    {
        yield return null;
        Vector3 pos = katana.localPosition;
        CursorLockMode before = Cursor.lockState;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        yield return null;
        yield return null;
        Cursor.lockState = CursorLockMode.Locked; // PlayerMov locks it on the same click
        slash.Click();
        Cursor.lockState = before;

        katana.localPosition = Vector3.one; // only a swing puts the rest pose back
        yield return new WaitForSeconds(0.3f);

        Assert.That(Vector3.Distance(katana.localPosition, pos) < 0.001f, Is.EqualTo(locked));
    }

    [UnityTest]
    public IEnumerator DefaultImpulse_KnocksMassOneBackAt15()
    {
        Rigidbody body = SpawnBody(null);
        target = body.gameObject;
        yield return new WaitForFixedUpdate();

        slash.Swing();
        yield return new WaitForSeconds(0.3f);

        Assert.That(body.linearVelocity.magnitude, Is.EqualTo(15f).Within(0.1f));
    }

    private static Rigidbody SpawnBody(Transform parent)
    {
        GameObject go = new GameObject("body");
        go.transform.SetParent(parent);
        go.transform.position = new Vector3(0f, 0f, 1f);
        go.AddComponent<SphereCollider>().isTrigger = true; // triggers: no push-apart between the bodies
        Rigidbody body = go.AddComponent<Rigidbody>();
        body.useGravity = false;
        return body;
    }
}
