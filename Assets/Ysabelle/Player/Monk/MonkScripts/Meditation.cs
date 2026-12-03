using UnityEngine;

// Meditation: heal yourself for the card's dice.
// Build 8: dice and cost are on the Meditation Card asset.
public class MeditationCard : ActionCard
{
    // R-24: "Cannot be played at full HP."
    protected override Convergence.Rules.Refusal CardCondition(PlayerManager p) =>
        Convergence.Rules.Rulings.MeditationNotFull(p.playerData.hitPoints, p.playerData.maxHitPoints);

    public override void InitiateAction(PlayerManager player)
    {
        if (!TrySpend(player)) return;

        RollDice(Numbers.dice, roll =>
        {
            int healed = player.playerData.Heal(roll);
            GameLog.Action($"{player.name} meditates: +{healed} HP ({player.playerData.hitPoints} HP).");
        });
    }
}
