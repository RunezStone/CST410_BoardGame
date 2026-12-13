using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// The Start Screen, in the palette: the logo (the one place the display face is used), then the two things it can do.
// The old Options button did nothing, so it is gone until there are options.
public class StartScreen : MonoBehaviour
{
    void Awake()
    {
        UIKit.OverlayCanvas(gameObject, 10);
        UIKit.Image(UIKit.Fill(transform, "Background"), Palette.Paper);

        // The board behind the logo: ruled squares, a river with its bridge, pieces, and both sides in their start zones.
        const int cols = 24, rows = 5;
        const float cell = 80;
        UIKit.Image(UIKit.Rect(transform, "Lines", 0, 640, 1920, rows * cell + 3), Palette.Ink);
        string[] map = { ".........R......~.......", ".F...........T..~.....V.", "..M.............B...m...", ".W...H..........~.....m.", ".C.........R....~..H...." };
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
            {
                char c = map[y][x];
                bool piece = c == 'R' || c == 'H' || c == 'T';
                Square(x, y, 3, c == '~' || c == 'B' ? PaletteRole.Dominant : piece ? PaletteRole.Ink : PaletteRole.Paper);
                if (c == 'B') UIKit.Image(UIKit.Rect(transform, "Bridge", x * cell + 3, 640 + y * cell + 18, cell - 3, cell - 33), Palette.Secondary);
                else if (piece) Square(x, y, 18, c == 'R' ? PaletteRole.Paper : c == 'H' ? PaletteRole.Secondary : PaletteRole.Dominant);
                else if (char.IsLetter(c))
                {
                    PaletteRole side = Palette.Side(c == 'V' || c == 'm');
                    Square(x, y, 14, side);
                    HudKit.Text(transform, "Figure", c.ToString(), x * cell + 2, 640 + y * cell + 2, cell, cell, HudKit.Body, Palette.TextRoleOn(side), true, TextAlignmentOptions.Center);
                }
            }

        HudKit.Logo(transform, 460, 100, 1000, 190, PaletteRole.Dominant);   // the display face: the logo only
        HudKit.Text(transform, "Line", "Four heroes, one villain, one board.", 460, 320, 1000, 50, HudKit.Body, align: TextAlignmentOptions.Center);
        HudKit.Button(transform, "Start", null, 760, 410, 400, 78, PaletteRole.Dominant, () => SceneManager.LoadScene(ScenarioSession.SelectSceneName));
        HudKit.Button(transform, "Quit", null, 760, 506, 400, 78, PaletteRole.Paper, Application.Quit);

        void Square(int x, int y, float inset, PaletteRole role) =>
            UIKit.Image(UIKit.Rect(transform, role.ToString(), x * cell + inset, 640 + y * cell + inset, cell - 2 * inset + 3, cell - 2 * inset + 3), Palette.Current[role].color);
    }
}
