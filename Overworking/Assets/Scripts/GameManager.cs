using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public FirstPersonController player;
    void Start()
    {
        Invoke(nameof(EnablePlayerScript), 10f);
    }

    public void EnablePlayerScript() {
        player.enabled = true;
    }

}
