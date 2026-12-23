using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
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
        PlayerMov mov = player.GetComponent<PlayerMov>();
        CharacterController controller = player.GetComponent<CharacterController>();
        bool ccWasEnabled = controller.enabled;
        controller.enabled = false;
        switch (inversion)
        {
            case Iinversion.Up:
                Debug.Log("Going up");
                player.transform.localPosition += new Vector3(0, 1, 0);
                player.transform.rotation = Quaternion.Euler(0, player.transform.eulerAngles.y, 180);
                mov.gravity = -20;
                break;
            case Iinversion.Down:
                Debug.Log("Going down");
                player.transform.localPosition += new Vector3(0, -10, 0);
                player.transform.rotation = Quaternion.Euler(0, player.transform.eulerAngles.y, 0);
                mov.gravity = 20;
                break;
            case Iinversion.Left:
                Debug.Log("Going left");
                player.transform.localPosition += new Vector3(-1, 0, 0);
                player.transform.rotation = Quaternion.Euler(0, player.transform.eulerAngles.y, -90);
                // shortcut: gravity disabled for sidewall walking; needs X-axis gravity support to feel correct
                mov.gravity = 0;
                break;
            case Iinversion.Right:
                Debug.Log("Going right");
                player.transform.localPosition += new Vector3(1, 0, 0);
                player.transform.rotation = Quaternion.Euler(0, player.transform.eulerAngles.y, 90);
                // shortcut: gravity disabled for sidewall walking; needs X-axis gravity support to feel correct
                mov.gravity = 0;
                break;
        }
        // Restore previous state — if grapple had CC disabled, don't re-enable it here
        controller.enabled = ccWasEnabled;


    }

}
