using UnityEngine;
using UnityEngine.EventSystems;

// Every button answers the press itself at once (the 0.1 s "instant" anchor), by size and not by tint:
// a tint would be a sixth colour.
public class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    const float Seconds = 0.1f, Pressed = 0.94f;
    float target = 1f;

    public void OnPointerDown(PointerEventData e) => target = Pressed;
    public void OnPointerUp(PointerEventData e) => target = 1f;
    public void OnPointerExit(PointerEventData e) => target = 1f;
    void OnDisable() { target = 1f; transform.localScale = Vector3.one; }

    void Update()
    {
        float s = Mathf.MoveTowards(transform.localScale.x, target, (1f - Pressed) / Seconds * Time.unscaledDeltaTime);
        transform.localScale = new Vector3(s, s, 1f);
    }
}
