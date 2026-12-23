using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Synchronous tests on purpose: no frame passes, so PlayerMov.Update never reads input.
public class InverseDoorTests
{
    private readonly List<GameObject> spawned = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in spawned) Object.DestroyImmediate(go);
        spawned.Clear();
    }

    private GameObject Spawn(params System.Type[] components)
    {
        GameObject go = new GameObject("test", components);
        spawned.Add(go);
        return go;
    }

    private PlayerMov SpawnPlayer()
    {
        Spawn(typeof(Camera)).tag = "MainCamera";
        GameObject player = Spawn(typeof(CharacterController));
        player.transform.position = new Vector3(3f, 20f, 4f);
        player.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        return player.AddComponent<PlayerMov>();
    }

    private void PassThrough(InverseDoor.Iinversion inversion, PlayerMov player)
    {
        InverseDoor door = Spawn(typeof(BoxCollider)).AddComponent<InverseDoor>();
        door.inversion = inversion;
        door.SendMessage("OnTriggerExit", player.GetComponent<Collider>());
    }

    private static void AssertPose(Vector3 position, Quaternion rotation, PlayerMov player)
    {
        Assert.Less(Vector3.Distance(position, player.transform.position), 0.001f);
        Assert.Less(Quaternion.Angle(rotation, player.transform.rotation), 0.1f);
        Assert.IsTrue(player.GetComponent<CharacterController>().enabled);
    }

    [Test]
    public void UpDoor_NegatesGravityAndRolls180()
    {
        PlayerMov player = SpawnPlayer();
        player.velocity = new Vector3(7f, 0f, -5f);
        player.gravity = 30f; // a door flips the current strength

        PassThrough(InverseDoor.Iinversion.Up, player);

        Assert.AreEqual(-30f, player.gravity);
        Assert.AreEqual(7f, player.velocity.x);
        Assert.AreEqual(-5f, player.velocity.z);
        AssertPose(new Vector3(3f, 21f, 4f), Quaternion.Euler(0f, 90f, 180f), player);
    }

    [Test]
    public void Door_ReleasesGrapple()
    {
        PlayerMov player = SpawnPlayer();
        GameObject cam = new GameObject("Cam");
        cam.transform.SetParent(player.transform, false);
        Grappling grapple = cam.AddComponent<Grappling>();
        GameObject wall = Spawn(typeof(BoxCollider));
        wall.transform.position = player.transform.position + player.transform.forward * 10f;
        wall.transform.localScale = Vector3.one * 4f;
        Physics.SyncTransforms();
        Assert.IsTrue(grapple.TryAttach());

        PassThrough(InverseDoor.Iinversion.Up, player);

        Assert.IsFalse(cam.GetComponent<LineRenderer>().enabled, "The rope must be released");
    }

    [Test]
    public void DownDoor_RestoresGravity()
    {
        PlayerMov player = SpawnPlayer();
        float baseGravity = player.gravity;
        PassThrough(InverseDoor.Iinversion.Up, player);

        PassThrough(InverseDoor.Iinversion.Down, player);

        Assert.AreEqual(baseGravity, player.gravity);
        AssertPose(new Vector3(3f, 11f, 4f), Quaternion.Euler(0f, 90f, 0f), player);
    }
}
