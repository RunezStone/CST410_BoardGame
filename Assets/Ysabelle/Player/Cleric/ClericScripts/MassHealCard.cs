using UnityEngine;
using System.Collections.Generic;

// Mass Heal: roll the card's dice once; every living hero on the board (the Cleric's team,
// Cleric included) heals that many HP. No targeting: it fires as soon as you play it.
// Build 8: dice and cost are on the Mass Heal Card asset.
public class MassHealCard : ActionCard
{
    public override void InitiateAction(PlayerManager player)
    {
        List<PlayerManager> targets = new List<PlayerManager>();
        bool anyoneHurt = false;

        foreach (PlayerManager p in Object.FindObjectsByType<PlayerManager>())
        {
            if (!player.IsAllyOf(p) || p.playerData.IsDead) continue;   // downed heroes aren't healed
            targets.Add(p);
            if (p.playerData.hitPoints < p.playerData.maxHitPoints) anyoneHurt = true;
        }

        if (!anyoneHurt) { Debug.Log("Every living hero is already at full health."); return; }   // free
        if (!TrySpend(player)) return;

        RollDice(Numbers.dice, amount =>
        {
            GameLog.Action($"{player.name} casts Mass Heal for {amount}!");
            foreach (PlayerManager t in targets)
            {
                int healed = t.playerData.Heal(amount);
                GameLog.Action($"  {t.name}: +{healed} HP ({t.playerData.hitPoints} HP).");
            }
        });
    }
}
