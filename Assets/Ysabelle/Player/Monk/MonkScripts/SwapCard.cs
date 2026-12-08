using UnityEngine;
using System.Collections.Generic;

// Swap: trade squares with one teammate.
// Only allies light up. Neither character uses up their normal move.
// Build 8: range (0 = anywhere on the board) and cost are on the Swap Card asset.
public class SwapCard : ActionCard
{
    [SerializeField] private bool includeDiagonals = false;

    // R-15: a Frozen Monk cannot swap.
    protected override Convergence.Rules.Refusal CardCondition(PlayerManager p) =>
        Convergence.Rules.Rulings.NotFrozen(p.name, p.IsFrozen, "swap");

    public override void InitiateAction(PlayerManager player)
    {
        int range = Numbers.range;
        List<Space> spaces = new List<Space>();
        foreach (PlayerManager p in Object.FindObjectsByType<PlayerManager>(FindObjectsSortMode.None))
        {
            if (p == player || !player.IsAllyOf(p) || p.currSpace == null || p.playerData.IsDead || p.IsFrozen) continue;   // R-15: a Frozen ally is not offered
            if (range > 0 && !InRange(player.currSpace, p.currSpace, range)) continue;
            spaces.Add(p.currSpace);
        }

        if (spaces.Count == 0) { RuleRefusals.Show("R-22", "Swap needs an ally who is standing and not Frozen."); return; }
        player.EnterTargetingMode(spaces, OnTargetChosen, player, "R-22");
    }

    bool InRange(Space a, Space b, int range)
    {
        int dx = Mathf.Abs(a.id[0] - b.id[0]), dy = Mathf.Abs(a.id[1] - b.id[1]);
        int dist = includeDiagonals ? Mathf.Max(dx, dy) : dx + dy;
        return dist <= range;
    }

    private void OnTargetChosen(Space space, PlayerManager player)
    {
        PlayerManager ally = FindCharacterOn(space, player);
        if (RuleRefusals.Show(Convergence.Rules.Rulings.HelpTarget("Swap", player.IsAllyOf(ally) && ally != player, "an ally"))) return;
        if (RuleRefusals.Show(Convergence.Rules.Rulings.NotFrozen(ally.name, ally.IsFrozen, "be swapped"))) return;   // free
        if (!TrySpend(player)) return;

        player.SwapPlaces(ally);
        GameLog.Action($"{player.name} swaps places with {ally.name}.");
    }
}
