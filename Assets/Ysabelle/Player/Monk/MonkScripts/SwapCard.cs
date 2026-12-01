using UnityEngine;
using System.Collections.Generic;

// Swap (1 focus point): trade squares with one teammate.
// Only allies light up. Neither character uses up their normal move.
public class SwapCard : ActionCard
{
    [Tooltip("How far away the teammate can be. 0 = anywhere on the board (GDD doesn't give a range).")]
    [SerializeField] private int range = 0;
    [SerializeField] private bool includeDiagonals = false;

    void Reset() { points = 1; }

    // R-15: a Frozen Monk cannot swap.
    protected override Convergence.Rules.Refusal CardCondition(PlayerManager p) =>
        Convergence.Rules.Rulings.NotFrozen(p.name, p.IsFrozen, "swap");

    public override void InitiateAction(PlayerManager player)
    {
        List<Space> spaces = new List<Space>();

        foreach (PlayerManager p in Object.FindObjectsByType<PlayerManager>(FindObjectsSortMode.None))
        {
            if (p == player || !player.IsAllyOf(p) || p.currSpace == null || p.playerData.IsDead || p.IsFrozen) continue;   // R-15: a Frozen ally is not offered
            if (range > 0 && !InRange(player.currSpace, p.currSpace)) continue;
            spaces.Add(p.currSpace);
        }

        if (spaces.Count == 0) { RuleRefusals.Show("R-22", "Swap needs an ally who is standing and not Frozen."); return; }
        player.EnterTargetingMode(spaces, OnTargetChosen, player, "R-22");
    }

    bool InRange(Space a, Space b)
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