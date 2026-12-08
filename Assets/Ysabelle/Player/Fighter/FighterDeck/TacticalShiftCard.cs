using UnityEngine;

// Tactical Shift: teleport to an empty square within the card's range. You keep your normal move.
// Build 8: range and cost are on the Tactical Shift Card asset.
public class TacticalShiftCard : ActionCard
{
    [SerializeField] private bool includeDiagonals = false;

    // R-15: a Frozen character cannot teleport.
    protected override Convergence.Rules.Refusal CardCondition(PlayerManager p) =>
        Convergence.Rules.Rulings.NotFrozen(p.name, p.IsFrozen, "teleport");

    public override void InitiateAction(PlayerManager player)
    {
        var spaces = GetSpacesInRange(player.currSpace, Numbers.range, includeDiagonals, emptyOnly: true);
        player.EnterTargetingMode(spaces, OnTargetChosen, player, "R-23");
    }

    private void OnTargetChosen(Space space, PlayerManager player)
    {
        if (player.IsFrozen) return;
        if (!TrySpend(player)) return;
        player.Teleport(space);   // Teleport, not PlaceCharacter: the normal move is kept
        GameLog.Action($"{player.name} shifts to [{space.id[0]}, {space.id[1]}].");
    }
}
