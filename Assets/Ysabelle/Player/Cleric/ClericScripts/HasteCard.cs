using UnityEngine;

// Haste: one ally (or yourself) within range gets +movement and extra actions per turn for a number of its turns
// (ticks at the end of the ally's turn). Refreshes, doesn't stack.
// Cast on yourself, the current turn counts as turn 1 and you get the extra action right away.
// Build 8: range, bonuses, duration and cost are on the Haste Card asset.
public class HasteCard : ActionCard
{
    [SerializeField] private bool includeDiagonals = false;
    [SerializeField] private bool canTargetSelf = true;

    public override void InitiateAction(PlayerManager player)
    {
        int range = Numbers.range;
        var spaces = GetAllySpacesInRange(player, range, includeDiagonals, canTargetSelf);
        if (spaces.Count == 0) { Debug.Log($"No allies within {range} squares to haste."); return; }
        player.EnterTargetingMode(spaces, OnTargetChosen, player, "R-22");
    }

    private void OnTargetChosen(Space space, PlayerManager caster)
    {
        PlayerManager target = CharacterOnOrSelf(space, caster);
        if (target == null || !caster.IsAllyOf(target)) { Debug.Log("Haste only works on allies."); return; }   // free
        if (target.playerData.IsDead) { Debug.Log($"{target.name} is downed."); return; }
        if (!TrySpend(caster)) return;

        CardData n = Numbers;
        StatModifierEffect.Apply(target, "Haste", n.durationTurns, movement: n.movementBonus, actions: n.extraActions);
        GameLog.Action($"{caster.name} hastes {target.name}: +{n.movementBonus} movement, +{n.extraActions} action per turn.");
    }
}
