using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Flashlight : MonoBehaviour
{
    private Light flashlight;
    [SerializeField] private KeyCode lightkey = KeyCode.F;

    void Awake()
    {
        flashlight = GetComponent<Light>();
        flashlight.enabled = false;
    }

    void Update()
    {
        if (Cursor.lockState == CursorLockMode.Locked && Input.GetKeyDown(lightkey))
            flashlight.enabled = !flashlight.enabled;
    }
}
