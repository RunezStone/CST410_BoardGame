using UnityEngine;
using System.Collections.Generic;

// Ribbit: a loud croak (Build 8: dice and cost on the Ribbit Card asset). Every character on the 8 squares around the Wizard
// (allies included) is attacked for the card's dice. One d20 against each Defense, one damage roll.
public class RibbitCard : ActionCard
{
    [Tooltip("true = all 8 surrounding squares (Cards.xlsx: Adjacent, 8 sq)")]
    [SerializeField] private bool includeDiagonals = true;

    public override void InitiateAction(PlayerManager player)
    {
        List<PlayerManager> targets = new List<PlayerManager>();
        foreach (Space s in GetSpacesInRange(player.currSpace, Reach, includeDiagonals))
        {
            PlayerManager p = FindCharacterOn(s, player);
            if (p != null) targets.Add(p);
        }

        if (targets.Count == 0) { Debug.Log("Nobody close enough to hear the croak."); return; }   // free
        if (!TrySpend(player)) return;

        GameLog.Action($"{player.name} lets out a deafening RIBBIT!");
        ResolveAreaAttack(player, targets, Numbers.dice);
    }
}
