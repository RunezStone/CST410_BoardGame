// The 18 icons of the icon sheet (GDD v6.0 §6.2), in the sheet's order.
// Each value is the sheet's name with the spaces removed, and the sprite for it is Icon_<value>.png.
public enum IconId
{
    HitPoints = 1,      // Health; 0 = downed
    Defense = 2,        // Beat this to hit
    Movement = 3,       // Squares moved orthogonally
    Actions = 4,        // Actions every turn
    ActionPoint = 5,    // One action point (the hollow circle, already on the cards)
    AttackRoll = 6,     // Roll d20 + Attack
    Check = 7,          // Target rolls a check
    Damage = 8,         // Deal damage dice
    Heal = 9,           // Restore hit points
    Adjacent = 10,      // Any of 8 squares
    Range = 11,         // Orthogonal steps away
    Line = 12,          // Straight line, 4 ways
    Push = 13,          // Push target away
    Teleport = 14,      // Teleport; keep move
    Duration = 15,      // Lasts N turns
    AlliesOnly = 16,    // Targets allies only
    HitsEveryone = 17,  // Hits allies too
    RestorePoints = 18, // Regain action points
}

public static class IconNames
{
    // The name printed beside the icon on the sheet and on the player aid legend.
    public static string Label(IconId id) => id switch
    {
        IconId.HitPoints => "Hit points",
        IconId.ActionPoint => "Action point",
        IconId.AttackRoll => "Attack roll",
        IconId.AlliesOnly => "Allies only",
        IconId.HitsEveryone => "Hits everyone",
        IconId.RestorePoints => "Restore points",
        _ => id.ToString(),
    };

    public static string SpriteName(IconId id) => "Icon_" + id;
}
