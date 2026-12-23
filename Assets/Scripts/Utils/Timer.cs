using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Timer : MonoBehaviour
{
    public Text label;

    public float Elapsed { get; private set; }
    public bool Running { get; private set; } = true;

    // Start is called before the first frame update
    void Start()
    {
        if (label == null)
        {
            GameObject found = GameObject.Find("Tiempo");
            if (found != null) label = found.GetComponent<Text>();
        }
        if (label == null) Debug.LogError("Timer: label is not assigned.");
    }

    // Update is called once per frame
    void Update()
    {
        if (Running)
        {
            Elapsed += Time.deltaTime;
            UpdateLabel();
        }
    }

    public void ResetRun()
    {
        Elapsed = 0f;
        Running = true;
        UpdateLabel();
    }

    public static string Format(float seconds)
    {
        int cs = Mathf.FloorToInt(seconds * 100f);
        return $"{cs / 6000:D2}:{cs / 100 % 60:D2}:{cs % 100:D2}";
    }

    private void UpdateLabel()
    {
        if (label != null) label.text = Format(Elapsed);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Running && other.CompareTag("finish"))
        {
            Running = false;
            UpdateLabel();
            float best = PlayerPrefs.GetFloat("bestTime", float.MaxValue);
            if (Elapsed < best)
            {
                PlayerPrefs.SetFloat("bestTime", Elapsed);
                PlayerPrefs.Save();
            }
        }
    }
}
