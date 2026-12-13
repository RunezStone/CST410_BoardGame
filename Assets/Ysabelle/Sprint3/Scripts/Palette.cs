using TMPro;
using UnityEngine;

public enum PaletteRole { Paper, Ink, Dominant, Secondary, Accent }

// Sprint 3: the one place the build's colours and font come from (Resources/Palette.asset).
// Five colours, five jobs, sampled off the photographs on the team's Mood Board. There is no field for a sixth.
[CreateAssetMenu(menuName = "Convergence/Palette", fileName = "Palette")]
public class Palette : ScriptableObject
{
    [System.Serializable]
    public struct Swatch
    {
        public Color color;
        [Tooltip("What this colour does.")] public string job;
        [Tooltip("The component and photograph it was sampled from.")] public string sampledFrom;
        [Tooltip("Crop of that photograph, shown beside the swatch in the Palette scene.")] public Texture2D photo;
        public string Hex => "#" + ColorUtility.ToHtmlStringRGB(color);
    }

    [Header("Five colours, five roles")]
    public Swatch paper;
    public Swatch ink;
    public Swatch dominant;
    public Swatch secondary;
    public Swatch accent;

    [Header("One font family: two weights, three sizes (px at 1920 x 1080)")]
    [Tooltip("Inter Regular. Its weight table points Bold at Inter SemiBold, so bold text uses the real second weight.")]
    public TMP_FontAsset regular;
    public TMP_FontAsset semiBold;
    public float titleSize = 44;
    public float bodySize = 26;
    public float smallSize = 20;

    [Header("Display face: the logo only, as a picture (white on clear, tinted from the palette)")]
    [Tooltip("Evershore by Creacy Studio. A picture, because its licence does not let a game embed the font itself.")]
    public Sprite logo;

    static Palette current;
    public static Palette Current
    {
        get
        {
            if (current == null) current = Resources.Load<Palette>("Palette");
            if (current == null) Debug.LogError("Palette: no Palette.asset in a Resources folder.");
            return current;
        }
    }

    public Swatch this[PaletteRole r] => r switch
    {
        PaletteRole.Paper => paper, PaletteRole.Ink => ink, PaletteRole.Dominant => dominant,
        PaletteRole.Secondary => secondary, _ => accent
    };

    public static Color Paper => Current.paper.color;
    public static Color Ink => Current.ink.color;
    public static Color Dominant => Current.dominant.color;
    public static Color Secondary => Current.secondary.color;
    public static Color Accent => Current.accent.color;

    // The colour text must be to read on a fill: paper on the two dark colours, ink on the three light ones.
    public static PaletteRole TextRoleOn(PaletteRole fill) =>
        fill == PaletteRole.Ink || fill == PaletteRole.Dominant ? PaletteRole.Paper : PaletteRole.Ink;
    public static Color TextOn(PaletteRole fill) => Current[TextRoleOn(fill)].color;

    // Heroes are the dominant colour, the Villain's side is the secondary one.
    public static PaletteRole Side(bool villain) => villain ? PaletteRole.Secondary : PaletteRole.Dominant;

    // Flat, unlit materials for the board: lighting would shade each colour into many.
    static readonly Material[] flat = new Material[5];
    public static Material Flat(PaletteRole r)
    {
        int i = (int)r;
        if (flat[i] == null)
        {
            flat[i] = new Material(Resources.Load<Material>("PaletteFlat")) { name = "Palette " + r };
        }
        flat[i].color = Current[r].color;
        return flat[i];
    }
}
