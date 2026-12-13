using TMPro;
using UnityEngine;

// The Palette scene: the five swatches in role order, each with its role and hex beside a crop of the photograph it
// was sampled from, and the one font family in its two weights and three sizes. Everything is read from Palette.asset.
public class PaletteSheet : MonoBehaviour
{
    void Awake()
    {
        Palette p = Palette.Current;
        UIKit.OverlayCanvas(gameObject, 0);
        UIKit.Image(UIKit.Fill(transform, "Background"), Palette.Paper);

        HudKit.Logo(transform, 60, 30, 340, 72, PaletteRole.Ink);
        HudKit.Text(transform, "Title", "Five colours, sampled from our own pieces", 760, 34, 1100, 60, HudKit.Title, bold: true,
                    align: TextAlignmentOptions.MidlineRight);

        const float w = 344, gap = 20;
        for (int i = 0; i < 5; i++)
        {
            var role = (PaletteRole)i;
            Palette.Swatch s = p[role];
            float x = 60 + i * (w + gap);
            RectTransform swatch = HudKit.Box(transform, role + " Swatch", x, 120, w, 220, role);
            PaletteRole words = Palette.TextRoleOn(role);
            HudKit.Text(swatch, "Role", role.ToString().ToUpperInvariant(), 18, 12, 310, 60, HudKit.Title, words, true);
            HudKit.Text(swatch, "Hex", s.Hex, 18, 72, 310, 60, HudKit.Title, words);
            RectTransform photo = HudKit.Box(transform, role + " Photo", x, 352, w, 202, PaletteRole.Paper);
            UIKit.Fill(photo, "Crop").gameObject.AddComponent<UnityEngine.UI.RawImage>().texture = s.photo;
            HudKit.Text(transform, role + " Source", "<b>Sampled from</b> " + s.sampledFrom, x, 564, w, 76, HudKit.Small, align: TextAlignmentOptions.TopLeft, wrap: true);
            HudKit.Text(transform, role + " Job", "<b>Used for</b> " + s.job, x, 646, w, 110, HudKit.Small, align: TextAlignmentOptions.TopLeft, wrap: true);
        }

        UIKit.Image(UIKit.Rect(transform, "Rule", 60, 766, 1800, 3), Palette.Ink);
        string family = p.regular.faceInfo.familyName;
        HudKit.Text(transform, "Font", $"One family: {family}", 60, 782, 900, 60, HudKit.Title, bold: true);
        Sample("Title", p.titleSize, 850);
        Sample("Body", p.bodySize, 920);
        Sample("Small", p.smallSize, 974);
        HudKit.Text(transform, "Logo Note", "The logo is the only thing set in the display face.", 60, 1024, 900, 32, HudKit.Small);

        void Sample(string name, float size, float y)
        {
            HudKit.Text(transform, name + " Regular", $"{name} {size:0}  Regular", 60, y, 560, 60, size);
            HudKit.Text(transform, name + " SemiBold", $"{name} {size:0}  SemiBold", 640, y, 560, 60, size, bold: true);
        }

        HudKit.Text(transform, "Rules Sample", "Rules text at the smallest size:\nAttack one adjacent character. d20 + 5 against Defense; 2d6 damage. " +
                    "On a full hit, push the target 1 square. 0O 1lI 5S 8B", 1290, 800, 570, 130, HudKit.Small, align: TextAlignmentOptions.TopLeft, wrap: true);
        HudKit.Button(transform, "Accent is for attention only", null, 1290, 950, 570, 68, PaletteRole.Accent, () => { });
    }
}
