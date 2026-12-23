using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TPGate : MonoBehaviour
{
    public Vector3 Teleport = new Vector3(0,0,0);
    public float exitYaw = 0f;

    [Space]
    [Space]
    [Space]
    public bool canTP = true;
    public float cooldown = 2f;

    private void OnTriggerEnter(Collider other)
    {
        TryTeleport(other);
    }

    // a player who entered during the cooldown leaves when it ends
    private void OnTriggerStay(Collider other)
    {
        TryTeleport(other);
    }

    private void TryTeleport(Collider other)
    {
        if (canTP && other.CompareTag("Player"))
        {
            GameObject player = other.gameObject;
            Grappling grapple = player.GetComponentInChildren<Grappling>();
            if (grapple != null) grapple.Release();

            // speed keeps its direction relative to the player, and a gravity door's roll is kept
            Vector3 angles = player.transform.eulerAngles;
            PlayerMov mov = player.GetComponent<PlayerMov>();
            if (mov != null) mov.velocity = Quaternion.Euler(0f, exitYaw - angles.y, 0f) * mov.velocity;

            CharacterController controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.rotation = Quaternion.Euler(0f, exitYaw, angles.z);
            player.transform.position = Teleport;
            controller.enabled = true;
            StartCoroutine(wait());
        }
        
    }

    IEnumerator wait()
    {
        canTP = false;
        yield return new WaitForSeconds(cooldown);
        canTP = true;
    }
}
