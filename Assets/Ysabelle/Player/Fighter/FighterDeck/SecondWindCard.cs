using UnityEngine;

// Second Wind (1 AP): heal yourself 1d12.
// Build 7: no longer refused at full HP. The rulesheet only says that of Meditation (R-24); healing just caps (R-38).
public class SecondWindCard : ActionCard
{
    [SerializeField] private int flatHeal = 0;
    [SerializeField] private int healDieSides = 12;
    [SerializeField] private int healDiceCount = 1;

    void Reset() { points = 1; }

    public override void InitiateAction(PlayerManager player)
    {
        if (!TrySpend(player)) return;

        int flat = flatHeal;
        RollDice(healDiceCount, healDieSides, roll =>
        {
            int healed = player.playerData.Heal(roll + flat);
            GameLog.Action($"{player.name} used Second Wind: +{healed} HP ({player.playerData.hitPoints} HP).");
        });
    }
}
