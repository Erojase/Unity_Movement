using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Grappling : MonoBehaviour
{

    private RaycastHit hit;
    private GameObject End;

    private GameObject player;
    private CharacterController controller;
    private Rigidbody playerRb;

    private GameObject currHit;
    private LineRenderer lineRenderer;
    private SpringJoint joint;

    // Start is called before the first frame update
    void Start()
    {
        player = GameObject.Find("Player");
        End = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        controller = player.GetComponent<CharacterController>();
        playerRb = player.GetComponent<Rigidbody>();

        Destroy(End.GetComponent<Collider>());

        End.transform.localScale = new Vector3(0.5F, 0.5F, 0.5F);

        Material maerial = Resources.Load("GrapplePoint") as Material;
        Debug.Log(maerial.ToString());
        End.GetComponent<Renderer>().material = maerial;
    }

    // Update is called once per frame
    void Update()
    {
        if (Physics.Raycast(transform.position, transform.forward, out hit, 30))
        {
            End.transform.position = hit.point;
            End.SetActive(true);
        }
        else
        {
            End.SetActive(false);
        }

        if (Input.GetMouseButtonDown(1))
        {
            StartGrapple();
        }
        if (Input.GetMouseButtonUp(1))
        {
            StopGrapple();
        }

        if (lineRenderer != null && currHit != null)
        {
            lineRenderer.SetPosition(0, player.transform.position);
            lineRenderer.SetPosition(1, currHit.transform.position);
        }

        // WASD steering while swinging
        if (joint != null)
        {
            Vector3 input = new Vector3(Input.GetAxis("Horizontal"), 0, Input.GetAxis("Vertical"));
            playerRb.AddForce(player.transform.TransformDirection(input) * 500f, ForceMode.Force);
        }
    }

    private void StartGrapple()
    {
        if (hit.transform == null) return;

        currHit = hit.transform.gameObject;
        controller.enabled = false;

        lineRenderer = gameObject.GetComponent<LineRenderer>();
        if (lineRenderer == null) lineRenderer = gameObject.AddComponent<LineRenderer>();
        lineRenderer.startColor = Color.red;
        lineRenderer.endColor = Color.red;
        lineRenderer.startWidth = 0.1f;
        lineRenderer.endWidth = 0.1f;
        lineRenderer.SetPosition(0, player.transform.position);
        lineRenderer.SetPosition(1, hit.point);

        Rigidbody rb = currHit.GetComponent<Rigidbody>();
        if (rb == null) rb = currHit.AddComponent<Rigidbody>();
        rb.isKinematic = true;

        joint = currHit.AddComponent<SpringJoint>();
        joint.autoConfigureConnectedAnchor = false;
        joint.connectedBody = playerRb;

        float distanceFromPoint = Vector3.Distance(player.transform.position, hit.point);

        joint.maxDistance = distanceFromPoint * 0.8f;
        joint.minDistance = distanceFromPoint * 0.25f;

        joint.spring = 10f;
        joint.damper = 0.2f;
        joint.massScale = 1f;
    }

    private void StopGrapple()
    {
        if (lineRenderer != null)
        {
            Destroy(lineRenderer);
            lineRenderer = null;
        }
        if (joint != null)
        {
            Destroy(joint);
            joint = null;
        }
        controller.enabled = true;
    }
}
