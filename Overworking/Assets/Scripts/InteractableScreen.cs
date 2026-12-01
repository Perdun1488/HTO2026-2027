using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class InteractableScreen : Interactable
{
    public Animator CameraAnimator;
    public FirstPersonController playerController;
    public GraphicRaycaster canvasRaycaster;

    public GameObject crosshair;

    public override void OnFocus() {
        print("LOOKING AT " + gameObject.name);
    }

    public override void OnInteract() {

        CameraAnimator.SetBool("Zoomed", true);


        canvasRaycaster.enabled = true;
        crosshair.SetActive(false);
        print("INTERACTED WITH " + gameObject.name);
    }

    public override void OnEscaping() {

        var zoom = CameraAnimator.GetComponent<CameraZooming>();
        if (!zoom.BeginZoomOut(FinishExit)) return;

        canvasRaycaster.enabled = false;
        CameraAnimator.SetBool("Zoomed", false);
    }

    private void FinishExit()
    {
        crosshair.SetActive(true);
        playerController.EndComputerInteraction(this);
    }

    public override void OnLoseFocus() {
        print("STOPPED LOOKING AT " + gameObject.name);
    }
}
