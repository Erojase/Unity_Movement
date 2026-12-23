using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class Slash : MonoBehaviour
{
    private GameObject Katana;
    private Animator animator;
    private Animation slash;

    public Vector3 originPos;
    private Quaternion originRot;

    void Start()
    {
        Katana = GameObject.Find("katana");
        animator = Katana.GetComponent<Animator>();
        slash = Katana.GetComponent<Animation>();

        originPos = Katana.transform.position;
        originRot = Katana.transform.rotation;
    }

    // Update is called once per frame
    void Update()
    {
        Animate();
    }

    private void Animate()
    {
        if (Input.GetMouseButtonDown(0))
        {
            originPos = Katana.transform.position;
            originRot = Katana.transform.rotation;
            animator.enabled = true;
            StartCoroutine(wait());

        }
    }

    IEnumerator wait()
    {
        // detect hits at swing start
        Collider[] hits = Physics.OverlapSphere(Katana.transform.position, 1.5f);
        foreach (var col in hits)
        {
            if (col.gameObject == Katana || col.gameObject == this.gameObject) continue;
            Rigidbody rb = col.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.AddForce(Camera.main.transform.forward * 500f, ForceMode.Impulse);
            }
        }
        yield return new WaitForSeconds(0.6F);
        animator.enabled = false;
        Debug.Log("Going to " + originPos);
        Katana.transform.position = originPos;
        Katana.transform.rotation = originRot;
    }
}
