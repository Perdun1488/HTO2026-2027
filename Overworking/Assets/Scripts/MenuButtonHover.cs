using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class MenuButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private bool over;
    private Button button;
    private void Awake() => button = GetComponent<Button>();
    public void OnPointerEnter(PointerEventData e) => over = true;
    public void OnPointerExit(PointerEventData e) => over = false;
    private void OnDisable()
    {
        over = false;
        transform.localScale = Vector3.one;
    }
    private void Update()
    {
        float target = over && button.interactable ? 1.045f : 1f;
        transform.localScale = Vector3.one * Mathf.MoveTowards(transform.localScale.x, target, Time.unscaledDeltaTime * 0.32f);
    }
}
