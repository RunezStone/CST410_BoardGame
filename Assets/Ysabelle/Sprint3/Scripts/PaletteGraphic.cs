using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Put on an Image or a TextMeshPro text placed in a scene by hand: its colour (and font) come from Palette.asset,
// in Edit mode too, so retuning the asset retunes the scene.
[ExecuteAlways]
public class PaletteGraphic : MonoBehaviour
{
    public PaletteRole role = PaletteRole.Ink;

    void OnEnable() => Apply();
#if UNITY_EDITOR
    void Update() { if (!Application.isPlaying) Apply(); }
#endif

    public void Apply()
    {
        if (Palette.Current == null) return;
        Color c = Palette.Current[role].color;
        var g = GetComponent<Graphic>();
        if (g != null && g.color != c) g.color = c;
        if (g is TMP_Text t)
        {
            var font = Palette.Current.regular;
            if (t.font != font) t.font = font;
        }
        var cam = GetComponent<Camera>();
        if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = c; }
    }
}
