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
        if (canTP && other.CompareTag("Player"))
        {
            GameObject player = other.gameObject;
            CharacterController controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.rotation = Quaternion.Euler(0f, exitYaw, 0f);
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
