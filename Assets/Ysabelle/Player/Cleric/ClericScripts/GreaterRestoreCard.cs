using UnityEngine;

// Greater Restore: roll the card's dice; one OTHER hero (Fighter, Monk or Wizard) within range
// regains that many action points, up to their max. Can't be played on someone already full.
// Build 8: range, dice and cost are on the Greater Restore Card asset.
public class GreaterRestoreCard : ActionCard
{
    [SerializeField] private bool includeDiagonals = false;

    public override void InitiateAction(PlayerManager player)
    {
        int range = Numbers.range;
        var spaces = GetAllySpacesInRange(player, range, includeDiagonals, includeSelf: false);
        if (spaces.Count == 0) { Debug.Log($"No other heroes within {range} squares."); return; }
        player.EnterTargetingMode(spaces, OnTargetChosen, player, "R-22");
    }

    private void OnTargetChosen(Space space, PlayerManager caster)
    {
        PlayerManager target = FindCharacterOn(space, caster);
        if (target == null || !caster.IsAllyOf(target)) { Debug.Log("Greater Restore only works on other heroes."); return; }   // free
        PlayerData d = target.playerData;
        if (d.actionPoints >= d.maxActionPoints) { Debug.Log($"{target.name} is already at full action points."); return; }
        if (!TrySpend(caster)) return;

        RollDice(Numbers.dice, roll =>
        {
            int gained = d.RestorePoints(roll);
            GameLog.Action($"{caster.name} greater-restores {target.name}: rolled {roll}, +{gained} action point(s) ({d.actionPoints}/{d.maxActionPoints}).");
        });
    }
}
