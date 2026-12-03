using UnityEngine;
using System.Collections.Generic;

// Lightning Strike: hit a character within the card's range for the card's dice. On a FULL hit, the lightning
// arcs to everyone adjacent to the target except the caster (friendly fire included).
// Arc targets take the card's arc percentage of the damage, rounded up, with no attack roll.
// Build 8: range, dice, arc percentage, arc jumps and cost are on the Lightning Strike Card asset.
public class LightningStrikeCard : ActionCard
{
    [SerializeField] private bool includeDiagonals = false;

    [Header("Chain")]
    [Tooltip("Does 'adjacent' include diagonal squares?")]
    [SerializeField] private bool chainIncludesDiagonals = true;
    [Tooltip("Can the arc hit the wizard who cast it?")]
    [SerializeField] private bool chainCanHitCaster = false;

    public override void InitiateAction(PlayerManager player)
    {
        var spaces = GetSpacesInRange(player.currSpace, Numbers.range, includeDiagonals);
        player.EnterTargetingMode(spaces, OnTargetChosen, player);
    }

    private void OnTargetChosen(Space space, PlayerManager attacker)
    {
        PlayerManager target = FindCharacterOn(space, attacker);
        if (target == null) { Debug.Log("Nobody there to strike."); return; }
        if (!TrySpend(attacker)) return;

        // Copy the numbers into locals so the dice callback doesn't depend on this card still existing
        int jumps = Numbers.arcJumps, percent = Numbers.arcPercent;
        bool diag = chainIncludesDiagonals, hitCaster = chainCanHitCaster;

        ResolveAreaAttack(attacker, new List<PlayerManager> { target }, Numbers.dice,
            onHit: (mainTarget, damage) =>
                Chain(attacker, mainTarget, Convergence.Rules.Rulings.ArcDamage(damage, percent), jumps, diag, hitCaster));
    }

    // Spreads outward from the main target one "ring" of neighbours at a time.
    // Each character is only shocked once.
    static void Chain(PlayerManager caster, PlayerManager mainTarget, int damage, int jumps, bool diag, bool hitCaster)
    {
        if (damage <= 0 || jumps <= 0) return;

        HashSet<PlayerManager> shocked = new HashSet<PlayerManager> { mainTarget };
        if (!hitCaster) shocked.Add(caster);   // marked as "done" so the arc skips them

        List<PlayerManager> frontier = new List<PlayerManager> { mainTarget };

        for (int jump = 0; jump < jumps && frontier.Count > 0; jump++)
        {
            List<PlayerManager> next = new List<PlayerManager>();

            foreach (PlayerManager from in frontier)
            {
                foreach (Space s in GetSpacesInRange(from.currSpace, Reach, diag))
                {
                    PlayerManager p = FindCharacterOn(s);
                    if (p == null || shocked.Contains(p)) continue;

                    shocked.Add(p);
                    next.Add(p);
                }
            }

            foreach (PlayerManager p in next)
            {
                GameLog.Action($"Lightning arcs to {p.name}!");
                ApplyDamage(caster, p, damage);
            }
            frontier = next;
        }
    }
}
