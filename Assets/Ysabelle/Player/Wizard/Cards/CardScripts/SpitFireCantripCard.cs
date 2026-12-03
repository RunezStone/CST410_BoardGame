using UnityEngine;

// Spitfire Cantrip: a small ball of fire at a character within the card's range for the card's dice.
// Build 8: range, dice and cost are on the Spitfire Cantrip Card asset.
public class SpitfireCantripCard : ActionCard
{
    [Tooltip("false = count squares like movement (up/down/left/right). true = a diagonal step counts as 1.")]
    [SerializeField] private bool includeDiagonals = false;

    public override void InitiateAction(PlayerManager player)
    {
        var spaces = GetSpacesInRange(player.currSpace, Numbers.range, includeDiagonals);
        player.EnterTargetingMode(spaces, OnTargetChosen, player);
    }

    private void OnTargetChosen(Space space, PlayerManager attacker)
    {
        PlayerManager target = FindCharacterOn(space, attacker);
        if (target == null) { Debug.Log("Nobody there to burn."); return; }   // free: no cost spent
        if (!TrySpend(attacker)) return;

        ResolveAttack(attacker, target, Numbers.dice);
    }
}