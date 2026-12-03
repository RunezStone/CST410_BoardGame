using UnityEngine;
using System.Collections.Generic;

// Absorb: drain the card's dice in HP (Build 8: dice and cost on the Absorb Card asset) from every character on the 8 squares around the Villain
// (rolled separately for each). Enemies get an attack roll first (one d20 vs each Defense:
// full hit = full drain, miss = half). Allies (minions) take it with no roll.
// The Villain heals the total HP actually taken, capped at max HP.
public class AbsorbCard : ActionCard
{
    [Tooltip("true = all 8 surrounding squares (Cards.xlsx: Adjacent, 8 sq)")]
    [SerializeField] private bool includeDiagonals = true;


    public override void InitiateAction(PlayerManager player)
    {
        List<PlayerManager> targets = new List<PlayerManager>();
        foreach (Space s in GetSpacesInRange(player.currSpace, Reach, includeDiagonals))
        {
            PlayerManager p = FindCharacterOn(s, player);
            if (p != null && !p.playerData.IsDead) targets.Add(p);   // nothing to drain from a downed character
        }

        if (targets.Count == 0) { Debug.Log("Nobody close enough to drain."); return; }   // free
        if (!TrySpend(player)) return;

        Convergence.Rules.DiceSpec drain = Numbers.dice;

        RollDie(D20, d20 =>
        {
            // full = no roll needed (ally) or a full hit; false = a miss (half drain)
            List<bool> full = new List<bool>();
            foreach (PlayerManager t in targets)
                full.Add(player.IsAllyOf(t) || IsFullHit(player, t, d20));

            DrainNext(player, targets, full, 0, 0, drain);
        });
    }

    // Rolls each target's drain one after another (physical dice land one set at a time).
    static void DrainNext(PlayerManager villain, List<PlayerManager> targets, List<bool> full, int index,
                          int totalTaken, Convergence.Rules.DiceSpec dice)
    {
        if (index >= targets.Count)
        {
            int healed = villain.playerData.Heal(totalTaken);
            GameLog.Action($"{villain.name} absorbs {totalTaken} HP and heals {healed} ({villain.playerData.hitPoints} HP).");
            return;
        }

        PlayerManager t = targets[index];
        RollDice(dice, roll =>
        {
            int drain = roll + villain.playerData.damageBonus;
            if (!full[index]) drain = HalfDamage(drain);

            int before = t.playerData.hitPoints;
            ApplyDamage(villain, t, drain, full[index] ? "drains" : "partly drains");
            int taken = before - t.playerData.hitPoints;

            DrainNext(villain, targets, full, index + 1, totalTaken + taken, dice);
        });
    }
}
