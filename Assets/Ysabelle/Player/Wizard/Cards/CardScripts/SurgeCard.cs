using UnityEngine;
using System.Collections.Generic;

// Surge: boost an ALLY's attacks by the card's damage bonus (Build 8: range, bonus, duration, cost on the Surge Card asset).
// Only teammates in range light up red, so you can't surge an enemy by accident.
// Lasts until the end of that ally's next turn (duration 1 on the card), so they get to use it.
// Casting it again on someone already surged just refreshes the duration -- it doesn't stack.
public class SurgeCard : ActionCard
{
    [SerializeField] private bool includeDiagonals = false;
    [SerializeField] private bool canTargetSelf = false;

    public override void InitiateAction(PlayerManager player)
    {
        List<Space> spaces = new List<Space>();

        // Only squares with a teammate on them are targetable
        foreach (Space s in GetSpacesInRange(player.currSpace, Numbers.range, includeDiagonals))
        {
            PlayerManager p = FindCharacterOn(s, player);
            if (player.IsAllyOf(p)) spaces.Add(s);
        }
        if (canTargetSelf) spaces.Add(player.currSpace);

        if (spaces.Count == 0)
        {
            Debug.Log($"No allies within {Numbers.range} squares to surge.");
            return;
        }

        player.EnterTargetingMode(spaces, OnTargetChosen, player, "R-22");
    }

    private void OnTargetChosen(Space space, PlayerManager caster)
    {
        PlayerManager target = space == caster.currSpace ? caster : FindCharacterOn(space, caster);
        if (target == null) { Debug.Log("Nobody there to surge."); return; }      // free
        if (!caster.IsAllyOf(target)) { Debug.Log("Surge only works on allies."); return; }
        if (!TrySpend(caster)) return;

        StatModifierEffect.Apply(target, "Surge", Numbers.durationTurns, damage: Numbers.damageBonus);
        GameLog.Action($"{caster.name} surges {target.name}: +{Numbers.damageBonus} damage.");
    }
}