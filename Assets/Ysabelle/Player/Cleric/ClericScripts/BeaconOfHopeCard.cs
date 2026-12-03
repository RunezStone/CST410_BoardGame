using UnityEngine;

// Beacon of Hope: one hero (or yourself) within range gets +damage on attacks and spells for a number of its
// turns (ticks at the end of the ally's turn). Refreshes, doesn't stack.
// Build 8: range, bonus, duration and cost are on the Beacon of Hope Card asset.
public class BeaconOfHopeCard : ActionCard
{
    [SerializeField] private bool includeDiagonals = false;
    [SerializeField] private bool canTargetSelf = true;

    public override void InitiateAction(PlayerManager player)
    {
        int range = Numbers.range;
        var spaces = GetAllySpacesInRange(player, range, includeDiagonals, canTargetSelf);
        if (spaces.Count == 0) { Debug.Log($"No allies within {range} squares."); return; }
        player.EnterTargetingMode(spaces, OnTargetChosen, player, "R-22");
    }

    private void OnTargetChosen(Space space, PlayerManager caster)
    {
        PlayerManager target = CharacterOnOrSelf(space, caster);
        if (target == null || !caster.IsAllyOf(target)) { Debug.Log("Beacon of Hope only works on allies."); return; }   // free
        if (target.playerData.IsDead) { Debug.Log($"{target.name} is downed."); return; }
        if (!TrySpend(caster)) return;

        StatModifierEffect.Apply(target, "Beacon of Hope", Numbers.durationTurns, damage: Numbers.damageBonus);
        GameLog.Action($"{caster.name} lights a Beacon of Hope over {target.name}: +{Numbers.damageBonus} damage.");
    }
}
