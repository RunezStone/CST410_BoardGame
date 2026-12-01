using UnityEngine;
using System.Collections.Generic;

// Help a Downed Ally (0 pts, 1 action): an adjacent downed ally rolls d20 + Con.
// 10 or higher: they're back up at half their max HP. (Villain/minions never revive.)
// Also holds the self-revive roll that PlayerManager makes at the start of a downed hero's turn.
public class ReviveCard : ActionCard
{
    [Tooltip("Ally revive succeeds when d20 + Con is AT LEAST this (rulebook: 10 or higher)")]
    [SerializeField] private int allyReviveTarget = 10;
    [Tooltip("Ally revive brings the target back at maxHP / this, rounded down (rulebook: half)")]
    [SerializeField] private int allyReviveHpDivisor = 2;

    void Reset()
    {
        points = 0;
        costsAction = true;
        cardName = "Help a Downed Ally";
        cardDescription = "An adjacent downed ally rolls d20 + Constitution. On 10 or higher, they're back up with half their HP.";
    }

    public override void InitiateAction(PlayerManager player)
    {
        List<Space> spaces = new List<Space>();
        foreach (Space s in GetSpacesInRange(player.currSpace, 1, includeDiagonals: true))
        {
            PlayerManager p = FindCharacterOn(s, player);
            if (CanBeRevived(p) && player.IsAllyOf(p)) spaces.Add(s);
        }

        if (spaces.Count == 0) { Debug.Log($"{player.name} has no downed ally next to them."); return; }
        player.EnterTargetingMode(spaces, OnTargetChosen, player);
    }

    private void OnTargetChosen(Space space, PlayerManager helper)
    {
        PlayerManager target = FindCharacterOn(space, helper);
        if (!CanBeRevived(target) || !helper.IsAllyOf(target)) { Debug.Log("Nobody to revive there."); return; }   // free
        if (!TrySpend(helper)) return;

        int dc = allyReviveTarget;
        int divisor = Mathf.Max(1, allyReviveHpDivisor);
        RollDie(20, d20 =>
        {
            int con = target.playerData.constitution;
            int total = d20 + con;
            bool success = total >= dc;
            GameLog.Action($"{helper.name} helps {target.name}: {d20} + {con} = {total} vs {dc}+ -> {(success ? "REVIVED" : "still down")}");
            if (success) target.playerData.Revive(target.playerData.maxHitPoints / divisor);
        });
    }

    // Only downed heroes can come back. The Villain at 0 HP ends the game; minions are removed.
    public static bool CanBeRevived(PlayerManager p)
    {
        return p != null && p.playerData.IsDead && p.team == Team.HERO && !p.isMinion;
    }

    // Self-revive at the start of a downed hero's turn: d20 + Con, success when the total is ABOVE `beatThis`
    // (rulebook: "higher than 10"). Success brings them back at `hpOnRevive` HP and they play the turn.
    // onDone(true) = revived, onDone(false) = still down.
    public static void RollSelfRevive(PlayerManager player, int beatThis, int hpOnRevive, System.Action<bool> onDone)
    {
        RollDie(20, d20 =>
        {
            int con = player.playerData.constitution;
            int total = d20 + con;
            bool success = total > beatThis;
            GameLog.Action($"{player.name} tries to get up: {d20} + {con} = {total} vs more than {beatThis} -> {(success ? "REVIVED" : "still down")}");
            if (success) player.playerData.Revive(hpOnRevive);
            onDone(success);
        });
    }
}
