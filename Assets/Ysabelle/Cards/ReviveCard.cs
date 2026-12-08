using UnityEngine;
using System.Collections.Generic;
using Convergence.Rules;

// Help a Downed Ally (no cost, uses the action): an adjacent downed ally rolls d20 + Con.
// At or above the revive target (BalanceConfig): back up at max HP / helpReviveHpDivisor, rounded down. (Villain/minions never revive.)
// Also holds the self-revive roll that PlayerManager makes at the start of a downed hero's turn.
//
// Build 7 (stranger test confusion #4): the draft said "higher than 10" for the self-revive and
// "equal to or greater than 10" for Help, and this script had copied both. The team settled on
// "10 or higher" for both; the line now comes from Rulings.ReviveSucceeds, shared with the rules engine.
public class ReviveCard : ActionCard
{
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
        foreach (Space s in GetSpacesInRange(player.currSpace, Reach, includeDiagonals: true))
        {
            PlayerManager p = FindCharacterOn(s, player);
            if (CanBeRevived(p) && player.IsAllyOf(p)) spaces.Add(s);
        }

        if (spaces.Count == 0)
        {
            RuleRefusals.Show("R-29", "Your figure must be adjacent to a downed Hero to help it.");
            return;
        }
        player.EnterTargetingMode(spaces, OnTargetChosen, player, "R-29");
    }

    private void OnTargetChosen(Space space, PlayerManager helper)
    {
        PlayerManager target = FindCharacterOn(space, helper);
        var refusal = target == null ? new Refusal("R-29", "Nobody to help there.")
                    : Rulings.HelpDownedAlly(true, target.playerData.IsDead, target.team == Team.HERO && !target.isMinion, helper.IsAllyOf(target));
        if (RuleRefusals.Show(refusal)) return;   // free
        if (!TrySpend(helper)) return;

        RollDie(D20, d20 =>
        {
            int con = target.playerData.constitution;
            int total = d20 + con;
            bool success = Rulings.ReviveSucceeds(total);
            GameLog.Action($"{helper.name} helps {target.name}: {d20} + {con} = {total} vs {Rulings.ReviveTarget} or higher -> {(success ? "REVIVED" : "still down")}");
            if (success) target.playerData.Revive(Rulings.HelpReviveHp(target.playerData.maxHitPoints));
        });
    }

    // Only downed heroes can come back. The Villain at 0 HP ends the game; minions are removed.
    public static bool CanBeRevived(PlayerManager p)
    {
        return p != null && p.playerData.IsDead && p.team == Team.HERO && !p.isMinion;
    }

    // R-36: self-revive at the start of a downed hero's turn: d20 + Con, 10 or higher stands up with 1 HP
    // and plays the turn; 9 or lower ends the turn. onDone(true) = revived, onDone(false) = still down.
    public static void RollSelfRevive(PlayerManager player, System.Action<bool> onDone)
    {
        RollDie(D20, d20 =>
        {
            int con = player.playerData.constitution;
            int total = d20 + con;
            bool success = Rulings.ReviveSucceeds(total);
            GameLog.Action($"{player.name} tries to get up: {d20} + {con} = {total} vs {Rulings.ReviveTarget} or higher -> {(success ? "REVIVED" : "still down")}");
            if (success) player.playerData.Revive(Rulings.SelfReviveHp);
            onDone(success);
        });
    }
}
