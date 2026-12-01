using UnityEngine;

// Misty Step (1 pt): teleport to an empty square within range 5. You keep your normal move.
public class MistyStepCard : ActionCard
{
    [Tooltip("Orthogonal range (Cards.xlsx: 5).")]
    [SerializeField] private int range = 5;
    [SerializeField] private bool includeDiagonals = false;

    void Reset() { points = 1; }   // default cost when the script is first added

    // R-15: a Frozen character cannot teleport.
    protected override Convergence.Rules.Refusal CardCondition(PlayerManager p) =>
        Convergence.Rules.Rulings.NotFrozen(p.name, p.IsFrozen, "teleport");

    public override void InitiateAction(PlayerManager player)
    {
        var spaces = GetSpacesInRange(player.currSpace, range, includeDiagonals, emptyOnly: true);
        player.EnterTargetingMode(spaces, OnTargetChosen, player, "R-23");
    }

    private void OnTargetChosen(Space space, PlayerManager player)
    {
        if (player.IsFrozen) return;
        if (!TrySpend(player)) return;
        player.Teleport(space);
        GameLog.Action($"{player.name} misty-steps to [{space.id[0]}, {space.id[1]}].");
    }
}
