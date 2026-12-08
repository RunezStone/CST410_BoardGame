using UnityEngine;

// Defensive Stance: +defense for a number of rounds of combat.
// Counts down at the START of the monk's turns, so the bonus covers full rounds of
// everyone else attacking. Playing it again while active refreshes it (no stacking).
// Build 8: bonus, duration and cost are on the Defensive Stance Card asset.
public class DefensiveStanceCard : ActionCard
{
    public override void InitiateAction(PlayerManager player)
    {
        if (!TrySpend(player)) return;
        StatModifierEffect.Apply(player, "Defensive Stance", Numbers.durationTurns,
                                 defense: Numbers.defenseBonus, countsDownAtTurnStart: true);
        GameLog.Action($"{player.name} takes a defensive stance (Defense {player.playerData.defense}).");
    }
}
