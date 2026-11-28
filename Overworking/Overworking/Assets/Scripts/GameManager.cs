using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public FirstPersonController player;
    void Start()
    {
        Invoke(nameof(EnablePlayerScript), 1.5f);
    }

    public void EnablePlayerScript() {
        player.enabled = true;
    }

}
