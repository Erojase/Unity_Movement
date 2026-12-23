using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class GrappleTests
{
    private const float STEP = 0.02f;

    private readonly List<GameObject> spawned = new List<GameObject>();
    private GameObject player;
    private PlayerMov mov;
    private Grappling grapple;

    [SetUp]
    public void SetUp()
    {
        player = Spawn(new GameObject("GrapplePlayer"));
        player.transform.position = new Vector3(0, 100, 0);
        player.AddComponent<CharacterController>();

        var cam = new GameObject("Cam");
        cam.transform.SetParent(player.transform, false);
        cam.AddComponent<Camera>();

        mov = player.AddComponent<PlayerMov>();
        mov.enabled = false;
        grapple = cam.AddComponent<Grappling>();
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var go in spawned) Object.DestroyImmediate(go);
        spawned.Clear();
    }

    [Test]
    public void Attach_MovesPlayerTowardAnchor()
    {
        var wall = Wall(10f);
        float before = Vector3.Distance(player.transform.position, wall.transform.position);

        Assert.IsTrue(grapple.TryAttach());
        Tick(20);

        Assert.Less(Vector3.Distance(player.transform.position, wall.transform.position), before - 0.1f);
    }

    [Test]
    public void Release_KeepsVelocity()
    {
        Wall(20f);
        Assert.IsTrue(grapple.TryAttach());
        Tick(20);
        Vector3 before = mov.velocity;
        Assert.Greater(before.z, 0f);

        grapple.Release();
        Assert.AreEqual(before, mov.velocity);

        Tick(1);
        Assert.Greater(mov.velocity.z, before.z * 0.5f);
    }

    [Test]
    public void Attach_IgnoresTriggers()
    {
        Wall(10f).GetComponent<Collider>().isTrigger = true;
        // the player's own child collider, straight ahead, must be ignored too
        var own = Wall(3f);
        own.transform.SetParent(player.transform, true);
        Physics.SyncTransforms();

        Assert.IsFalse(grapple.TryAttach());
    }

    [Test]
    public void Attach_DoesNotAddComponentsToTarget()
    {
        var wall = Wall(10f);
        int count = wall.GetComponents<Component>().Length;

        Assert.IsTrue(grapple.TryAttach());

        Assert.AreEqual(count, wall.GetComponents<Component>().Length);
        Assert.IsNull(player.GetComponent<Rigidbody>());
        Assert.IsTrue(player.GetComponent<CharacterController>().enabled);
    }

    private GameObject Spawn(GameObject go)
    {
        spawned.Add(go);
        return go;
    }

    private GameObject Wall(float distance)
    {
        var wall = Spawn(GameObject.CreatePrimitive(PrimitiveType.Cube));
        wall.transform.position = player.transform.position + Vector3.forward * distance;
        wall.transform.localScale = new Vector3(4, 4, 1);
        Physics.SyncTransforms();
        return wall;
    }

    private void Tick(int steps)
    {
        for (int i = 0; i < steps; i++) mov.Tick(new MoveInput(), STEP);
    }
}
