using UnityEngine;

// Rage: +damage and +movement for a number of turns.
// Build 8: bonuses, duration and cost are on the Rage Card asset.
public class RageCard : ActionCard
{
    // R-26: Rage cannot be played while Rage is active.
    protected override Convergence.Rules.Refusal CardCondition(PlayerManager p) =>
        Convergence.Rules.Rulings.RageNotActive(p.GetComponent<RageEffect>() != null);

    public override void InitiateAction(PlayerManager player)
    {
        if (!TrySpend(player)) return;
        CardData n = Numbers;
        player.gameObject.AddComponent<RageEffect>().Begin(player, n.damageBonus, n.movementBonus, n.durationTurns);
    }
}
