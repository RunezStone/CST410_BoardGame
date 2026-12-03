using UnityEngine;

// Second Wind: heal yourself the card's dice.
// Build 7: no longer refused at full HP. The rulesheet only says that of Meditation (R-24); healing just caps (R-38).
// Build 8: dice and cost are on the Second Wind Card asset.
public class SecondWindCard : ActionCard
{
    public override void InitiateAction(PlayerManager player)
    {
        if (!TrySpend(player)) return;

        RollDice(Numbers.dice, roll =>
        {
            int healed = player.playerData.Heal(roll);
            GameLog.Action($"{player.name} used Second Wind: +{healed} HP ({player.playerData.hitPoints} HP).");
        });
    }
}
