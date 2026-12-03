using UnityEngine;

// Palm Strike: attack one adjacent character for the card's dice. On a FULL hit, the target makes an
// Athletics check (d20 + athletics); at or below the card's DC it is pushed directly away from the Monk.
// Build 8: dice, DC, push squares and cost are on the Palm Strike Card asset; "adjacent" is the BalanceConfig reach.
public class PalmStrikeCard : ActionCard
{
    [Tooltip("true = all 8 surrounding squares (Cards.xlsx: Adjacent, 8 sq)")]
    [SerializeField] private bool includeDiagonals = true;

    public override void InitiateAction(PlayerManager player)
    {
        player.EnterTargetingMode(GetSpacesInRange(player.currSpace, Reach, includeDiagonals), OnTargetChosen, player, "R-20");
    }

    private void OnTargetChosen(Space space, PlayerManager monk)
    {
        PlayerManager target = FindCharacterOn(space, monk);
        if (target == null) { Debug.Log("Nobody there to strike."); return; }   // free
        if (!TrySpend(monk)) return;

        // Copy the numbers into locals for the dice callbacks
        Vector2Int pushDir = DirectionBetween(monk.currSpace, target.currSpace);
        int dc = Numbers.checkDC + 1;   // RollSave fails on "total < dc", so "at or below 12" means dc 13
        int squares = Numbers.pushSquares;

        ResolveAttack(monk, target, Numbers.dice,
            onHit: () => RollSave(target, SaveStat.Athletics, dc,
                                  onFail: () => PushCharacter(target, pushDir, squares)));
    }
}
