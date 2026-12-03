using UnityEngine;

// Restore: one OTHER hero (Fighter, Monk or Wizard) within range regains the card's points.
// Can't be played on someone already at max action points.
// Build 8: range, points (the card's dice: 0 dice + 1 = exactly 1) and cost are on the Restore Card asset.
public class RestoreCard : ActionCard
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
        if (target == null || !caster.IsAllyOf(target)) { Debug.Log("Restore only works on other heroes."); return; }   // free
        PlayerData d = target.playerData;
        if (d.actionPoints >= d.maxActionPoints) { Debug.Log($"{target.name} is already at full action points."); return; }
        if (!TrySpend(caster)) return;

        RollDice(Numbers.dice, amount =>
        {
            int gained = d.RestorePoints(amount);
            GameLog.Action($"{caster.name} restores {target.name}: +{gained} action point(s) ({d.actionPoints}/{d.maxActionPoints}).");
        });
    }
}
