using System.Collections.Generic;
using UnityEngine;

// The player aid (GDD v6.0 §6.4, Figures 16 and 17), line for line, in the aid's order.
// The help panel draws itself from this asset, so the text lives in one place and is edited in the Inspector.
[CreateAssetMenu(menuName = "Convergence/Player Aid", fileName = "PlayerAid")]
public class PlayerAid : ScriptableObject
{
    [System.Serializable]
    public struct CostRow
    {
        public IconId icon;
        public string action;
        public string cost;
    }

    [System.Serializable]
    public struct RuleRow
    {
        [Tooltip("Left column word (ATTACK, AREA...). Empty for a second line of the row above.")]
        public string label;
        public string text;
    }

    [Header("Side 1")]
    public string winLine;
    public string turnHeading;
    [Tooltip("The numbered turn steps, in strict order.")]
    public List<string> turnSteps = new List<string>();
    public string endOfRound;
    public string costsHeading;
    public List<CostRow> costs = new List<CostRow>();
    public string costNote;
    public List<string> setupLines = new List<string>();
    public string firstPlayer;
    public string legendHeading;
    [Tooltip("The icon legend along the bottom edge: all 18 icons, labelled with the icon sheet's names.")]
    public List<IconId> legend = new List<IconId>();

    [Header("Side 2")]
    public string side2Heading;
    public List<RuleRow> rules = new List<RuleRow>();
    public string side2Footer;

    public const string ResourcePath = "Build6/PlayerAid";

    public static PlayerAid Load() => Resources.Load<PlayerAid>(ResourcePath);
}
