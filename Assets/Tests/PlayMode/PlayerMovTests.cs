using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class PlayerMovTests
{
    private const float DT = 0.02f;

    private readonly List<GameObject> spawned = new List<GameObject>();
    private PlayerMov player;

    [SetUp]
    public void SetUp()
    {
        player = SpawnPlayer(new Vector3(0f, 1.2f, 0f));
    }

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject go in spawned) Object.DestroyImmediate(go);
        spawned.Clear();
    }

    private PlayerMov SpawnPlayer(Vector3 position)
    {
        GameObject go = new GameObject("PlayerMovTest");
        spawned.Add(go);
        go.transform.position = position;
        go.AddComponent<CharacterController>();
        PlayerMov mov = go.AddComponent<PlayerMov>();
        mov.enabled = false;
        return mov;
    }

    private GameObject Box(Vector3 position, Vector3 size, string tag = "Untagged")
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        spawned.Add(box);
        box.transform.position = position;
        box.transform.localScale = size;
        box.tag = tag;
        Physics.SyncTransforms();
        return box;
    }

    // top surface at y = 0
    private void Floor()
    {
        Box(new Vector3(0f, -0.5f, 0f), new Vector3(400f, 1f, 400f), "floor");
    }

    private void Ticks(int count, MoveInput input = default)
    {
        for (int i = 0; i < count; i++) player.Tick(input, DT);
    }

    private void Land(MoveInput input = default)
    {
        for (int i = 0; i < 200 && !player.IsGrounded; i++) player.Tick(input, DT);
        Assert.IsTrue(player.IsGrounded, "Player did not land");
    }

    private float FlatSpeed()
    {
        return new Vector2(player.velocity.x, player.velocity.z).magnitude;
    }

    private static MoveInput Forward(bool run = false, bool crouch = false)
    {
        return new MoveInput { move = Vector2.up, runHeld = run, crouchHeld = crouch };
    }

    [Test]
    public void Landing_KeepsHorizontalSpeed()
    {
        Floor();
        player.velocity = new Vector3(0f, -5f, 40f);

        Land();
        Assert.AreEqual(40f, FlatSpeed(), 0.1f);

        Ticks(1);
        Assert.AreEqual(40f, FlatSpeed(), 0.1f, "The landing frame must not decelerate");

        Ticks(1);
        Assert.Less(FlatSpeed(), 39f, "Later frames without input must stop the player");
    }

    [Test]
    public void WallContact_KeepsSpeedAlongWall()
    {
        player.transform.position = new Vector3(0f, 50f, 0f);
        Box(new Vector3(1.5f, 50f, 0f), new Vector3(1f, 40f, 200f), "wall_x");
        player.velocity = new Vector3(10f, 0f, 30f);

        Ticks(10);

        Assert.AreEqual(30f, player.velocity.z, 0.5f);
        Assert.Less(player.velocity.x, 1f);
    }

    [Test]
    public void Slide_EntrySpeedNotReducedOnFirstFrame()
    {
        Floor();
        Land();
        Ticks(30, Forward(run: true));
        Assert.AreEqual(player.runSpeed, FlatSpeed(), 0.5f);

        Ticks(1, Forward(run: true, crouch: true));
        Assert.IsTrue(player.IsSliding);
        Assert.AreEqual(player.slideBoost, FlatSpeed(), 0.1f);

        Ticks(10, Forward(run: true, crouch: true));
        Assert.IsTrue(player.IsSliding);
        Assert.AreEqual(player.slideBoost - player.slideDecel * DT * 10, FlatSpeed(), 0.5f);
    }

    [Test]
    public void ReleaseShiftWhileCrouched_ReturnsToWalk()
    {
        Floor();
        Land();
        Vector3 standScale = player.transform.localScale;
        Ticks(30, Forward(run: true));
        Ticks(5, Forward(run: true, crouch: true));
        Ticks(5, Forward(crouch: true));

        Ticks(150, Forward());

        Assert.AreEqual(player.walkSpeed, FlatSpeed(), 0.1f);
        Assert.AreEqual(standScale, player.transform.localScale);
        Assert.IsTrue(player.IsGrounded);
    }

    [Test]
    public void DoubleJump_NoInput_KeepsSpeed()
    {
        player.transform.position = new Vector3(0f, 50f, 0f);
        player.velocity = new Vector3(0f, -3f, 30f);

        Ticks(1, new MoveInput { jumpPressed = true, jumpHeld = true });

        Assert.AreEqual(30f, player.velocity.z, 0.01f);
        Assert.Greater(player.velocity.y, 9f);
    }

    [Test]
    public void WalkOffLedge_AllowsOneAirJump()
    {
        Box(new Vector3(0f, -0.5f, 0f), new Vector3(4f, 1f, 4f), "floor");
        player.transform.position = new Vector3(0f, 1.2f, 0f);
        Land();
        for (int i = 0; i < 100 && player.IsGrounded; i++) Ticks(1, Forward());
        Assert.IsFalse(player.IsGrounded);
        Ticks(12, Forward());
        Assert.Less(player.velocity.y, 0f);

        MoveInput jump = new MoveInput { jumpPressed = true, jumpHeld = true };
        Ticks(1, jump);
        Assert.Greater(player.velocity.y, 9f);

        Ticks(10, new MoveInput { jumpHeld = true });
        float before = player.velocity.y;
        Ticks(1, jump);
        Assert.Less(player.velocity.y, before, "A second air jump must not fire");
    }

    [Test]
    public void Ceiling_ZeroesUpwardVelocity()
    {
        player.transform.position = new Vector3(0f, 50f, 0f);
        Box(new Vector3(0f, 52f, 0f), new Vector3(10f, 1f, 10f));
        player.velocity = Vector3.up * 20f;

        for (int i = 0; i < 10 && player.velocity.y > 0f; i++) Ticks(1);

        Assert.AreEqual(0f, player.velocity.y, 0.001f);
        Assert.IsFalse(player.IsGrounded);
    }

    [TestCase(1f)]
    [TestCase(-1f)]
    public void WallJump_AppliesOnce(float side)
    {
        player.transform.position = new Vector3(0f, 50f, 0f);
        Box(new Vector3(1.2f * side, 50f, 0f), new Vector3(1f, 40f, 200f), "wall_x");
        player.velocity = new Vector3(0f, 0f, 20f);
        Ticks(3, Forward());
        Assert.IsTrue(player.IsWallRunning);

        Ticks(1, new MoveInput { jumpPressed = true, jumpHeld = true });
        Assert.AreEqual(-side * player.wallJumpAway, player.velocity.x, 0.1f);
        float rise = player.velocity.y;
        Assert.Greater(rise, 9f);

        Ticks(5, new MoveInput { jumpHeld = true });
        Assert.AreEqual(-side * player.wallJumpAway, player.velocity.x, 0.1f);
        Assert.AreEqual(rise - player.gravity * DT * 5, player.velocity.y, 0.1f);
        Assert.IsFalse(player.IsWallRunning);
    }

    [Test]
    public void InvertedGravity_GroundedOnCeiling_JumpsDown()
    {
        player.transform.position = new Vector3(0f, 50f, 0f);
        Box(new Vector3(0f, 52f, 0f), new Vector3(100f, 1f, 100f), "inverse_floor");
        player.transform.rotation = Quaternion.Euler(0f, 0f, 180f);
        player.gravity = -20f;

        Land();
        Ticks(5);
        Assert.IsTrue(player.IsGrounded);

        Ticks(1, new MoveInput { jumpPressed = true, jumpHeld = true });
        Assert.Less(player.velocity.y, -9f);
        Assert.IsFalse(player.IsGrounded);
        Assert.AreEqual(180f, player.transform.eulerAngles.z, 0.1f);
    }

    [Test]
    public void JumpHeight_SameAt20And240Fps()
    {
        Floor();
        float low = JumpHeight(20);
        float high = JumpHeight(240);

        Assert.AreEqual(2.5f, high, 0.125f);
        Assert.AreEqual(high, low, high * 0.05f);
    }

    private float JumpHeight(int fps)
    {
        float dt = 1f / fps;
        player = SpawnPlayer(new Vector3(fps * 0.1f, 1.2f, 0f));
        Land();
        for (int i = 0; i < 5; i++) player.Tick(default, dt);
        float start = player.transform.position.y;
        float top = start;

        player.Tick(new MoveInput { jumpPressed = true, jumpHeld = true }, dt);
        for (int i = 0; i < fps; i++)
        {
            top = Mathf.Max(top, player.transform.position.y);
            player.Tick(new MoveInput { jumpHeld = true }, dt);
        }
        return top - start;
    }

    [Test]
    public void Respawn_ClearsAllState()
    {
        Floor();
        Vector3 standScale = player.transform.localScale;
        Land();
        Ticks(30, Forward(run: true));
        Ticks(2, Forward(run: true, crouch: true));
        Assert.IsTrue(player.IsSliding);
        player.StartGrapple(player.transform.position + Vector3.up * 20f);
        player.gravity = -20f;
        player.transform.rotation = Quaternion.Euler(0f, 90f, 180f);
        player.SpawnPoint = new Vector3(5f, 60f, 5f);

        player.Respawn();

        Assert.AreEqual(player.SpawnPoint, player.transform.position);
        Assert.AreEqual(Vector3.zero, player.velocity);
        Assert.AreEqual(20f, player.gravity);
        Assert.AreEqual(standScale, player.transform.localScale);
        Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 90f, 0f), player.transform.rotation), 0.1f);
        Assert.IsFalse(player.IsGrounded || player.IsSliding || player.IsWallRunning);
        Assert.IsTrue(player.GetComponent<CharacterController>().enabled);

        Ticks(5);
        Assert.AreEqual(0f, FlatSpeed(), 0.001f);
        Assert.AreEqual(-20f * DT * 5, player.velocity.y, 0.01f, "Only gravity may act: the rope must be gone");
    }
}
