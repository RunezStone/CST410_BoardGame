using UnityEngine;

// Heal: one ally (or yourself) within range heals the card's dice in HP.
// Can't heal a downed hero, and can't be played on someone at full HP.
// Build 8: range, dice and cost are on the Heal Card asset.
public class HealCard : ActionCard
{
    [SerializeField] private bool includeDiagonals = false;
    [SerializeField] private bool canTargetSelf = true;

    public override void InitiateAction(PlayerManager player)
    {
        int range = Numbers.range;
        var spaces = GetAllySpacesInRange(player, range, includeDiagonals, canTargetSelf);
        if (spaces.Count == 0) { Debug.Log($"No allies within {range} squares to heal."); return; }
        player.EnterTargetingMode(spaces, OnTargetChosen, player, "R-22");
    }

    private void OnTargetChosen(Space space, PlayerManager caster)
    {
        PlayerManager target = CharacterOnOrSelf(space, caster);
        if (target == null || !caster.IsAllyOf(target)) { Debug.Log("Heal only works on allies."); return; }   // free
        if (target.playerData.IsDead) { Debug.Log($"{target.name} is downed and can't be healed."); return; }
        if (target.playerData.hitPoints >= target.playerData.maxHitPoints) { Debug.Log($"{target.name} is already at full health."); return; }
        if (!TrySpend(caster)) return;

        RollDice(Numbers.dice, roll =>
        {
            int healed = target.playerData.Heal(roll);
            GameLog.Action($"{caster.name} heals {target.name}: +{healed} HP ({target.playerData.hitPoints} HP).");
        });
    }
}
