using System.Collections.Generic;
using UnityEngine;

public enum CardCharacter { Fighter, Monk, Wizard, Cleric, Villain, Template, Minion }

// The seven type words the type line allows (GDD v6.0 §6.3, zone 4).
public enum CardType { ATTACK, HEAL, BUFF, MOVE, CONTROL, SUPPORT, SUMMON }

// One action card face, field for field with the six zones of the 63 x 88 mm template.
// The CardView prefab reads every word and icon it shows from one of these; nothing is typed into the prefab.
[CreateAssetMenu(menuName = "Convergence/Card", fileName = "Card")]
public class CardData : ScriptableObject
{
    [Header("Zone 1 - Name")]
    public string cardName;

    [Header("Zone 2 - Cost")]
    [Tooltip("Action points: one hollow circle each, two per row, up to 4. 0 = no circles = free.")]
    [Range(0, 4)] public int cost;

    [Header("Zone 3 - Art")]
    public CardCharacter character;
    [Tooltip("Leave empty until art exists: the card shows the grey panel with '<Character> art', like the paper card.")]
    public Sprite art;

    [Header("Zone 4 - Type line")]
    public CardType type;
    [Tooltip("Up to 5 icons, in the order printed after the type word.")]
    public List<IconId> icons = new List<IconId>();

    [Header("Zone 5 - Effect")]
    [TextArea(3, 6)] public string effect;

    [Header("Zone 6 - Footer")]
    [Tooltip("Position in the character's deck (the 1 in 'FIGHTER · 1/6').")]
    public int cardNumber = 1;
    [Tooltip("Cards in the character's deck (the 6 in 'FIGHTER · 1/6').")]
    public int deckSize = 1;

    [Header("Workshop")]
    [Tooltip("The number written on the face at the Card Anatomy Workshop (Figure 14: 1-8). 0 = a deck card the workshop did not rebuild. Sets gallery order.")]
    public int faceNumber;

    // Build 8: this card's own balance numbers. The card prefab in GamePlay AND the rules engine (CardCatalog)
    // both read them from here, so one edit retunes the card everywhere. Shared numbers (d20, half hits,
    // adjacency) are on the BalanceConfig asset instead. 0 = the card does not use that number.
    [Header("Numbers (Build 8): read by the card prefab and the rules engine")]
    [Tooltip("Range in squares. 0 = adjacent only (BalanceConfig adjacentReach), or anywhere for Swap.")]
    public int range;
    [Tooltip("The card's dice: damage, heal, drain, points restored (Restore, Greater Restore) or minions summoned.")]
    public Convergence.Rules.DiceSpec dice;
    [Tooltip("Squares a full hit pushes the target.")]
    public int pushSquares;
    [Tooltip("Check target. Stunning Strike, Judgement: d20 + Constitution below this fails. Palm Strike: d20 + Athletics at or below this is pushed.")]
    public int checkDC;
    [Tooltip("Turns a buff or Frozen lasts, counted on the target's turns.")]
    public int durationTurns;
    public int damageBonus;
    public int defenseBonus;
    public int movementBonus;
    public int extraActions;
    [Tooltip("Action points the player regains (Short Rest).")]
    public int pointsRestored;
    [Tooltip("Lightning Strike: arc damage as a percentage of the main hit, rounded up.")]
    public int arcPercent;
    [Tooltip("Lightning Strike: how many rings of neighbours the arc jumps to.")]
    public int arcJumps;

    public bool IsWorkshopFace => faceNumber > 0;

    // Build 8: the effect text names its numbers as {tokens}, so the printed face always shows the numbers the
    // game plays with. Retune a card's dice in the Inspector and its face changes with it.
    //   {range} {dice} {push} {dc} {turns} {damage} {defense} {move} {actions} {points} {arc}   this card's numbers
    //   {minionCap} {stolenTurns}                                                             BalanceConfig numbers
    public string EffectText
    {
        get
        {
            if (string.IsNullOrEmpty(effect) || effect.IndexOf('{') < 0) return effect;
            BalanceConfig b = BalanceConfig.Current;
            string cap = b.minionLimitFlat > 0
                ? $"{b.minionsPerStandingHero} per Hero not downed + {b.minionLimitFlat}"
                : b.minionsPerStandingHero == 1 ? "Heroes not downed" : $"{b.minionsPerStandingHero} per Hero not downed";
            return effect
                .Replace("{range}", range.ToString()).Replace("{dice}", dice.ToString())
                .Replace("{push}", pushSquares.ToString()).Replace("{dc}", checkDC.ToString())
                .Replace("{turns}", durationTurns.ToString()).Replace("{damage}", damageBonus.ToString())
                .Replace("{defense}", defenseBonus.ToString()).Replace("{move}", movementBonus.ToString())
                .Replace("{actions}", extraActions.ToString()).Replace("{points}", pointsRestored.ToString())
                .Replace("{arc}", arcPercent * 2 == 100 ? "half" : $"{arcPercent}%")
                .Replace("{minionCap}", cap).Replace("{stolenTurns}", b.stolenCardTurns.ToString());
        }
    }

    // ---------------- lookup by name (Build 8, for the rules engine) ----------------

    static Dictionary<string, CardData> byName;

    // The Card asset with this printed name ("Summon (Must Have)", "Roundhouse Kick" ...), or null.
    public static CardData Find(string name)
    {
        if (byName == null)
        {
            byName = new Dictionary<string, CardData>();
            foreach (CardData c in Resources.LoadAll<CardData>(CardGallery.CardsResourcePath))
                byName[Key(c.cardName)] = c;
        }
        byName.TryGetValue(Key(name), out CardData found);
        return found;
    }

    static string Key(string s) => string.IsNullOrEmpty(s) ? "" :
        s.ToLowerInvariant().Replace("(must have)", "").Replace(" ", "");

    public const int MaxIcons = 5;
    public const int MaxCost = 4;

    public string ArtLabel => character == CardCharacter.Template ? "ART" : $"{character} art";

    public string FooterText => character == CardCharacter.Template
        ? "CHARACTER"
        : $"{character.ToString().ToUpperInvariant()}  ·  {cardNumber}/{deckSize}";

    // The border colour of each character, taken from the printed character cards (GDD §6.2 accessibility table).
    public static Color BorderColor(CardCharacter c) => c switch
    {
        CardCharacter.Fighter => new Color32(0xF4, 0x7C, 0x20, 0xFF),  // orange
        CardCharacter.Monk => new Color32(0x7F, 0xE3, 0xE3, 0xFF),     // cyan
        CardCharacter.Wizard => new Color32(0x00, 0x47, 0xAB, 0xFF),   // blue
        CardCharacter.Cleric => new Color32(0xD8, 0x9B, 0xE6, 0xFF),   // lilac
        CardCharacter.Villain => new Color32(0xA5, 0x00, 0x30, 0xFF),  // crimson
        CardCharacter.Minion => new Color32(0x5E, 0x10, 0x26, 0xFF),   // dark crimson: the Villain's side, not the Villain
        _ => new Color32(0x9C, 0xA3, 0xAE, 0xFF),                      // template grey
    };

    public List<string> Validate()
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(cardName)) problems.Add("no name");
        if (string.IsNullOrWhiteSpace(effect)) problems.Add("no effect text");
        if (cost < 0 || cost > MaxCost) problems.Add($"cost {cost} outside 0-{MaxCost}");
        if (icons.Count > MaxIcons) problems.Add($"{icons.Count} icons (type line holds {MaxIcons})");
        if (character != CardCharacter.Template && (cardNumber < 1 || cardNumber > deckSize))
            problems.Add($"card number {cardNumber}/{deckSize}");
        return problems;
    }
}
