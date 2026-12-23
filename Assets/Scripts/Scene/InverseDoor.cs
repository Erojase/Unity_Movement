using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class InverseDoor : MonoBehaviour
{

    public enum Iinversion
    {
        Up,
        Down,
        Left,
        Right
    }
    public Iinversion inversion = Iinversion.Up;

    public Vector3 upOffset = new Vector3(0f, 1f, 0f);
    public Vector3 downOffset = new Vector3(0f, -10f, 0f);

    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<PlayerMov>() != null)
        {
            inverse(other.gameObject);

        }

    }

    private void inverse(GameObject player)
    {
        switch (inversion)
        {
            case Iinversion.Up:
                Debug.Log("Going up");
                Flip(player, upOffset, 180f, -1f);
                break;
            case Iinversion.Down:
                Debug.Log("Going down");
                Flip(player, downOffset, 0f, 1f);
                break;
            default:
                // shortcut: no sidewall walking; add Left/Right once PlayerMov supports X-axis gravity
                Debug.LogWarning("InverseDoor: " + inversion + " is not supported.");
                break;
        }
    }

    private void Flip(GameObject player, Vector3 offset, float roll, float gravitySign)
    {
        Grappling grapple = player.GetComponentInChildren<Grappling>();
        if (grapple != null) grapple.Release();

        CharacterController controller = player.GetComponent<CharacterController>();
        bool ccWasEnabled = controller.enabled;
        controller.enabled = false;
        player.transform.localPosition += offset;
        player.transform.rotation = Quaternion.Euler(0, player.transform.eulerAngles.y, roll);
        PlayerMov mov = player.GetComponent<PlayerMov>();
        mov.gravity = gravitySign * Mathf.Abs(mov.gravity);
        // Restore previous state — if grapple had CC disabled, don't re-enable it here
        controller.enabled = ccWasEnabled;
    }

}
