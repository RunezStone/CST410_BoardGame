using UnityEngine;

// Meditation (1 focus point): heal yourself for 2d6.
// Heal = flatHeal + (healDiceCount d healDieSides). Set dice count to 0 for a flat heal.
public class MeditationCard : ActionCard
{
    [SerializeField] private int flatHeal = 0;
    [SerializeField] private int healDieSides = 6;
    [SerializeField] private int healDiceCount = 2;

    void Reset() { points = 1; }

    // R-24: "Cannot be played at full HP."
    protected override Convergence.Rules.Refusal CardCondition(PlayerManager p) =>
        Convergence.Rules.Rulings.MeditationNotFull(p.playerData.hitPoints, p.playerData.maxHitPoints);

    public override void InitiateAction(PlayerManager player)
    {
        if (!TrySpend(player)) return;

        int flat = flatHeal;
        int count = healDieSides > 0 ? healDiceCount : 0;   // RollDice(0, ...) reports 0 instantly

        RollDice(count, healDieSides, roll =>
        {
            int healed = player.playerData.Heal(roll + flat);
            GameLog.Action($"{player.name} meditates: +{healed} HP ({player.playerData.hitPoints} HP).");
        });
    }
}