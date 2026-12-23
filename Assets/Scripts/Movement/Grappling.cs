using UnityEngine;

public class Grappling : MonoBehaviour
{
    public float range = 30f;

    private const float MARKER_SIZE = 0.5f;
    private const float ROPE_WIDTH = 0.1f;

    private GameObject End;
    private PlayerMov player;
    private LineRenderer lineRenderer;
    private Vector3 anchor;
    private bool attached;
    private bool keyHeld;

    void Awake()
    {
        player = GetComponentInParent<PlayerMov>();

        End = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        End.SetActive(false);
        Destroy(End.GetComponent<Collider>());
        End.transform.localScale = Vector3.one * MARKER_SIZE;

        lineRenderer = gameObject.GetComponent<LineRenderer>();
        if (lineRenderer == null) lineRenderer = gameObject.AddComponent<LineRenderer>();
        lineRenderer.startColor = Color.red;
        lineRenderer.endColor = Color.red;
        lineRenderer.startWidth = ROPE_WIDTH;
        lineRenderer.endWidth = ROPE_WIDTH;
        lineRenderer.enabled = false;

        Material material = Resources.Load<Material>("GrapplePoint");
        if (material != null)
        {
            End.GetComponent<Renderer>().sharedMaterial = material;
            lineRenderer.sharedMaterial = material;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (PauseMenu.IsOpen) return;

        bool aiming = Aim(out RaycastHit hit);
        End.SetActive(aiming);
        if (aiming) End.transform.position = hit.point;

        if (Settings.Down(GameAction.Grapple)) keyHeld = TryAttach();
        // not a key-up check: the key can be released while the menu is open
        if (keyHeld && !Settings.Held(GameAction.Grapple))
        {
            keyHeld = false;
            Release();
        }
    }

    void LateUpdate()
    {
        if (attached) DrawRope();
    }

    void OnDisable()
    {
        Release();
    }

    void OnDestroy()
    {
        if (End != null) Destroy(End);
    }

    public bool TryAttach()
    {
        if (!Aim(out RaycastHit hit)) return false;

        anchor = hit.point;
        attached = true;
        player.StartGrapple(anchor);
        lineRenderer.enabled = true;
        DrawRope();
        return true;
    }

    public void Release()
    {
        if (!attached) return;

        attached = false;
        if (lineRenderer != null) lineRenderer.enabled = false;
        if (player != null) player.StopGrapple();
    }

    private void DrawRope()
    {
        lineRenderer.SetPosition(0, player.transform.position);
        lineRenderer.SetPosition(1, anchor);
    }

    // nearest solid hit that is not part of the player
    private bool Aim(out RaycastHit nearest)
    {
        nearest = default;
        float best = float.PositiveInfinity;
        foreach (RaycastHit hit in Physics.RaycastAll(transform.position, transform.forward, range,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.distance >= best || hit.collider.transform.IsChildOf(player.transform)) continue;
            best = hit.distance;
            nearest = hit;
        }
        return best < float.PositiveInfinity;
    }
}
