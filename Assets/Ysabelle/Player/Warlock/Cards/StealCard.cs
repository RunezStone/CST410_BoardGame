using UnityEngine;
using System.Collections.Generic;
using Convergence.Rules;

// Build 9 (component manifest row "Villain action cards"): Steal was in the box and on the rulesheet, and the
// rules engine already played it (R-28), but GamePlay had no card for it. Before Build 9 every scenario took it
// out of the deck, and the hand showed 6 of the Villain's 7 cards.
//
// "Take 1 random card from a hero's hand for {stolenTurns} turns. Pay its cost yourself." (R-28)
//   - the target is any Hero holding at least one card (no range: the card names no range);
//   - the card moves from the Hero's hand to the Villain's hand;
//   - the Villain may play it on its NEXT {stolenCardTurns} turns, not the turn it was stolen, paying with its own points;
//   - after those turns it goes back to the Hero's hand.
// The turn count is the BalanceConfig's stolenCardTurns, the same number the engine and the card face use.
public class StealCard : ActionCard
{
    class Stolen
    {
        public ActionCard card;
        public PlayerManager from;
        public PlayerManager by;
        public int turnsLeft;
        public bool usableNow;   // false on the turn it was stolen
    }

    static readonly List<Stolen> stolen = new List<Stolen>();

    // Statics survive between Play sessions in this project ("Reload Domain" is off).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => stolen.Clear();

    public static void ClearAll() => stolen.Clear();

    public override void InitiateAction(PlayerManager player)
    {
        GameManager gm = Object.FindAnyObjectByType<GameManager>();
        if (gm == null) return;

        List<Space> spaces = new List<Space>();
        foreach (PlayerManager p in gm.players)
            if (p.team == Team.HERO && !p.isMinion && p.currSpace != null
                && Rulings.StealTarget(true, p.Inventory != null ? p.Inventory.cards.Count : 0) == null)
                spaces.Add(p.currSpace);

        if (spaces.Count == 0) { RuleRefusals.Show(Rulings.StealTarget(true, 0)); return; }   // free
        player.EnterTargetingMode(spaces, OnTargetChosen, player);
    }

    void OnTargetChosen(Space space, PlayerManager thief)
    {
        PlayerManager hero = FindCharacterOn(space, thief);
        Refusal no = Rulings.StealTarget(hero != null && hero.team == Team.HERO && !hero.isMinion,
                                         hero != null && hero.Inventory != null ? hero.Inventory.cards.Count : 0);
        if (RuleRefusals.Show(no)) return;
        if (!TrySpend(thief)) return;

        List<ActionCard> hand = hero.Inventory.cards;
        ActionCard card = hand[Random.Range(0, hand.Count)];
        hand.Remove(card);
        thief.Inventory.cards.Add(card);
        stolen.Add(new Stolen { card = card, from = hero, by = thief, turnsLeft = Balance.stolenCardTurns, usableNow = false });
        GameLog.Action($"{thief.name} steals {card.DisplayName} from {hero.name}'s hand " +
                       $"(playable on its next {Balance.stolenCardTurns} turns, paid with its own points).");
    }

    // R-28: a stolen card can't be played the turn it was taken. Asked by ActionCard.WhyNot for every card.
    public static Refusal WhyNotStolen(PlayerManager player, ActionCard card)
    {
        foreach (Stolen s in stolen)
            if (s.card == card && s.by == player)
                return Rulings.StolenCardPlayable(card.DisplayName, s.usableNow);
        return null;
    }

    // GameManager calls these around the Villain's turn.
    public static void StartOfTurn(PlayerManager player)
    {
        foreach (Stolen s in stolen) if (s.by == player) s.usableNow = true;
    }

    public static void EndOfTurn(PlayerManager player)
    {
        for (int i = stolen.Count - 1; i >= 0; i--)
        {
            Stolen s = stolen[i];
            if (s.by != player || !s.usableNow) continue;
            if (--s.turnsLeft > 0) continue;
            player.Inventory.cards.Remove(s.card);
            if (s.from != null && s.from.Inventory != null) s.from.Inventory.cards.Add(s.card);
            stolen.RemoveAt(i);
            GameLog.Action($"{s.card.DisplayName} goes back to {s.from?.name}'s hand.");
        }
    }
}
