using UnityEngine;

// Eldritch Blast: hit a character within the card's range for the card's dice.
// Build 8: range, dice and cost are on the Eldritch Blast Card asset.
// No line of sight needed: a blast of raw magic, so walls and other characters don't block it.
public class EldritchBlastCard : ActionCard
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
        if (target == null) { Debug.Log("Nobody there to blast."); return; }   // free: no cost spent
        if (!TrySpend(attacker)) return;

        ResolveAttack(attacker, target, Numbers.dice);
    }
}