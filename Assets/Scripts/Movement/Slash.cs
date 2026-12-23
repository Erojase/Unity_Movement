using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Slash : MonoBehaviour
{
    public Transform katana;
    public float swingDuration = 0.6f;
    public float hitRadius = 1.5f;
    public float hitImpulse = 15f;

    private Animator animator;
    private Vector3 originPos;
    private Quaternion originRot;
    private bool swinging;
    private bool cursorWasLocked;
    private readonly HashSet<Rigidbody> hitBodies = new HashSet<Rigidbody>();

    void Start()
    {
        if (katana == null)
        {
            GameObject found = GameObject.Find("katana");
            if (found != null) katana = found.transform;
        }
        if (katana != null) animator = katana.GetComponent<Animator>();
        // Otherwise the looping clip plays before the first swing.
        if (animator != null && !swinging) animator.enabled = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (!PauseMenu.IsOpen && Settings.Down(GameAction.Attack))
        {
            Click();
        }
    }

    void LateUpdate()
    {
        // for the next frame: PlayerMov can lock the cursor before or after this Update
        cursorWasLocked = Cursor.lockState == CursorLockMode.Locked;
    }

    // A click with a free cursor only locks it.
    public void Click()
    {
        if (cursorWasLocked) Swing();
    }

    void OnDisable()
    {
        // Disabling stops the coroutine, so finish the swing here.
        if (swinging) EndSwing();
    }

    public void Swing()
    {
        if (swinging || katana == null) return;
        swinging = true;
        hitBodies.Clear();

        // Local pose, so the katana follows the player while swinging.
        originPos = katana.localPosition;
        originRot = katana.localRotation;

        if (animator != null)
        {
            animator.enabled = true;
            animator.Play(0, 0, 0f);
        }
        StartCoroutine(SwingRoutine());
    }

    private IEnumerator SwingRoutine()
    {
        for (float elapsed = 0f; elapsed < swingDuration; elapsed += Time.deltaTime)
        {
            DetectHits();
            yield return null;
        }
        EndSwing();
    }

    private void DetectHits()
    {
        Camera cam = Camera.main;
        Vector3 direction = cam != null ? cam.transform.forward : transform.forward;

        foreach (var col in Physics.OverlapSphere(katana.position, hitRadius))
        {
            if (col.transform.IsChildOf(transform) || col.transform.IsChildOf(katana)) continue;
            Rigidbody rb = col.attachedRigidbody;
            if (rb != null && hitBodies.Add(rb))
            {
                rb.AddForce(direction * hitImpulse, ForceMode.Impulse);
            }
        }
    }

    private void EndSwing()
    {
        swinging = false;
        if (animator != null) animator.enabled = false;
        if (katana == null) return;
        katana.localPosition = originPos;
        katana.localRotation = originRot;
    }
}
