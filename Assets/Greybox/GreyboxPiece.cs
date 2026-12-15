using UnityEngine;

// THROWAWAY (test/greybox-rescue, never merged). Drag a piece with the mouse; it snaps to a square.
// It enforces no rule at all: the players do, and the scribe writes down each one they had to.
public class GreyboxPiece : MonoBehaviour
{
    void OnMouseDrag()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (!new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float d)) return;
        Vector3 p = ray.GetPoint(d);
        transform.position = new Vector3(Mathf.Clamp(Mathf.Floor(p.x), 0, 9) + 0.5f, transform.position.y, Mathf.Clamp(Mathf.Floor(p.z), 0, 9) + 0.5f);
    }
}
