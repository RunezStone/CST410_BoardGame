using UnityEngine;

// Rage (1 AP): +5 damage and +1 movement for 3 turns.
public class RageCard : ActionCard
{
    [SerializeField] private int damageBonus = 5;
    [SerializeField] private int movementBonus = 1;
    [SerializeField] private int durationTurns = 3;

    void Reset() { points = 1; }

    // R-26: Rage cannot be played while Rage is active.
    protected override Convergence.Rules.Refusal CardCondition(PlayerManager p) =>
        Convergence.Rules.Rulings.RageNotActive(p.GetComponent<RageEffect>() != null);

    public override void InitiateAction(PlayerManager player)
    {
        if (!TrySpend(player)) return;

        player.gameObject.AddComponent<RageEffect>().Begin(player, damageBonus, movementBonus, durationTurns);
    }
}