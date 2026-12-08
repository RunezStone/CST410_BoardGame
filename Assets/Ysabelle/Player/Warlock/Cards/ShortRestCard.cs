using UnityEngine;

// Short Rest: regain the card's points (Build 8: on the Short Rest Card asset), up to the Warlock's max.
// Uses the turn's action, so resting means not attacking this turn.
public class ShortRestCard : ActionCard
{

    // R-25: "Cannot be played at full action points."
    protected override Convergence.Rules.Refusal CardCondition(PlayerManager p) =>
        Convergence.Rules.Rulings.ShortRestNotFull(p.playerData.actionPoints, p.playerData.maxActionPoints);

    public override void InitiateAction(PlayerManager player)
    {
        PlayerData data = player.playerData;
        if (!TrySpend(player)) return;

        int gained = data.RestorePoints(Numbers.pointsRestored);
        GameLog.Action($"{player.name} takes a short rest: +{gained} spell points ({data.actionPoints}/{data.maxActionPoints}).");
    }
}