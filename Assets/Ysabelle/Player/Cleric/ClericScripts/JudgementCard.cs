using UnityEngine;
using System.Collections.Generic;

// Judgement: one enemy within range makes a Constitution check (d20 + Con).
// Below the card's DC, it's Frozen for a number of its turns: no normal move, no card teleports, no Swap.
// No attack roll and no damage.
// Build 8: range, DC, duration and cost are on the Judgement Card asset.
public class JudgementCard : ActionCard
{
    [SerializeField] private bool includeDiagonals = false;

    public override void InitiateAction(PlayerManager player)
    {
        int range = Numbers.range;
        List<Space> spaces = new List<Space>();
        foreach (Space s in GetSpacesInRange(player.currSpace, range, includeDiagonals))
        {
            PlayerManager p = FindCharacterOn(s, player);
            if (p != null && !player.IsAllyOf(p) && !p.playerData.IsDead) spaces.Add(s);   // enemies only
        }

        if (spaces.Count == 0) { Debug.Log($"No enemies within {range} squares to judge."); return; }
        player.EnterTargetingMode(spaces, OnTargetChosen, player);
    }

    private void OnTargetChosen(Space space, PlayerManager caster)
    {
        PlayerManager target = FindCharacterOn(space, caster);
        if (target == null || caster.IsAllyOf(target)) { Debug.Log("Judgement only works on enemies."); return; }   // free
        if (!TrySpend(caster)) return;

        int turns = Numbers.durationTurns;
        RollSave(target, SaveStat.Constitution, Numbers.checkDC, onFail: () => FrozenEffect.Apply(target, turns));
    }
}
