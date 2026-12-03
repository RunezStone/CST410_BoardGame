using UnityEngine;
using System.Collections.Generic;

// Roundhouse Kick: hits EVERYONE on the squares around the monk for the card's dice.
// Friendly fire included -- check where your allies are standing first.
// One d20 is compared against each target's defense; everyone it beats takes the damage.
// No targeting: it fires as soon as you play it.
// Build 8: dice and cost are on the Roundhouse Kick Card asset. Before Build 8 the prefab said
// 12 dice of 2 sides (12d2) while this script and the rulesheet said 2d12; the asset now says 2d12 for both.
public class RoundhouseKickCard : ActionCard
{
    [Tooltip("true = all 8 surrounding squares, false = only up/down/left/right")]
    [SerializeField] private bool includeDiagonals = true;

    public override void InitiateAction(PlayerManager player)
    {
        List<PlayerManager> targets = new List<PlayerManager>();
        foreach (Space s in GetSpacesInRange(player.currSpace, Reach, includeDiagonals))
        {
            PlayerManager p = FindCharacterOn(s, player);
            if (p != null) targets.Add(p);
        }

        if (targets.Count == 0) { Debug.Log("Nobody close enough to kick."); return; }   // free
        if (!TrySpend(player)) return;

        GameLog.Action($"{player.name} spins into a roundhouse kick!");
        ResolveAreaAttack(player, targets, Numbers.dice);
    }
}
