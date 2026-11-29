using UnityEngine;
using UnityEngine.UI;

public class MailTabs : MonoBehaviour
{
    [Header("Tab references")]
    public Button tabInput;   // Inbox button
    public Button tabOutput;  // Outgoing button

    [Header("Tab sprites")]
    public Sprite inputActive;
    public Sprite inputInactive;
    public Sprite outputActive;
    public Sprite outputInactive;

    [Header("Tab panels")]
    public GameObject contentInput;  // Inbox panel
    public GameObject contentOutput; // Outgoing panel

    void Start()
    {
        // Select the inbox on startup.
        OpenOutput();
    }

    // Bind to the inbox button's OnClick event.
    public void OpenInput()
    {
        // 1. Show the panel.
        contentInput.SetActive(true);
        contentOutput.SetActive(false);

        // 2. Update the button sprites.
        tabInput.image.sprite = inputActive;
        tabOutput.image.sprite = outputInactive;
    }

    // Bind to the outgoing button's OnClick event.
    public void OpenOutput()
    {
        // 1. Show the panel.
        contentInput.SetActive(false);
        contentOutput.SetActive(true);

        // 2. Update the button sprites.
        tabInput.image.sprite = inputInactive;
        tabOutput.image.sprite = outputActive;
    }
}