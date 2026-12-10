using UnityEngine;
using System.Collections.Generic;


public class CardInventory : MonoBehaviour
{
    // The cards in hand (what the card panel shows). Before Build 5 this was the whole deck.
    public List<ActionCard> cards = new List<ActionCard>();

    // Build 5: the rest of the character's deck, face down. Filled by SetUpOpeningHand.
    public List<ActionCard> deck = new List<ActionCard>();

    // Build 5 (GDD 4.4 "Draw opening hands"): the scenario says how many cards are drawn and kept.
    // The whole deck as set in the Inspector is the starting point; removed cards (e.g. Steal) leave the game,
    // must-have cards (Summon) go straight to the hand, the rest is shuffled and `draw` cards are seen,
    // of which `keep` stay in hand and the others are shuffled back.
    // At the table the player chooses which to keep; here the first `keep` drawn are kept.
    // wholeDeck = true (GameManager "Whole Deck In Hand"): every card that is not removed goes straight to the hand.
    public void SetUpOpeningHand(ScenarioConfig scenario, CharacterStart start, bool isVillain, bool wholeDeck = false)
    {
        List<ActionCard> full = new List<ActionCard>(cards);
        full.AddRange(deck);
        cards.Clear();
        deck.Clear();

        foreach (ActionCard card in full)
        {
            if (card == null) continue;
            if (scenario.IsRemoved(card.cardName)) { GameLog.Action($"{name}: {card.cardName} is removed in {scenario.displayName}."); continue; }
            bool mustHave = isVillain && scenario.villainMustHave.Exists(n => CardNames.Same(n, card.cardName));
            if (mustHave) cards.Add(card);
            else deck.Add(card);
        }

        if (wholeDeck)
        {
            cards.AddRange(deck);
            deck.Clear();
            return;
        }

        Shuffle(deck);
        List<ActionCard> seen = new List<ActionCard>();
        int draw = start.Draw(isVillain), keep = start.Keep(isVillain);
        for (int i = 0; i < draw && deck.Count > 0; i++)
        {
            seen.Add(deck[0]);
            deck.RemoveAt(0);
        }

        for (int i = 0; i < seen.Count; i++)
        {
            if (i < keep) cards.Add(seen[i]);
            else deck.Add(seen[i]);
        }
        Shuffle(deck);
    }

    // ---------------- Build 9: setup step 1, one physical action per call ----------------

    // Before step 1: every card the character owns goes into its deck, face down, minus cards the scenario takes out.
    public void GatherDeck(ScenarioConfig scenario)
    {
        List<ActionCard> full = new List<ActionCard>(cards);
        full.AddRange(deck);
        cards.Clear();
        deck.Clear();
        foreach (ActionCard card in full)
        {
            if (card == null) continue;
            if (scenario != null && scenario.IsRemoved(card.cardName)) { GameLog.Action($"{name}: {card.DisplayName} is removed in {scenario.displayName}."); continue; }
            deck.Add(card);
        }
    }

    // Step 1.1 and 1.3: "shuffles their character's deck".
    public void ShuffleDeck() => Shuffle(deck);

    // Step 1.3: "takes the Must Have card out of their deck first". Returns the cards taken (normally Summon).
    public List<ActionCard> TakeOut(List<string> names)
    {
        List<ActionCard> taken = deck.FindAll(c => names.Exists(n => CardNames.Same(n, c.cardName) || CardNames.Same(n, c.DisplayName)));
        foreach (ActionCard c in taken) { deck.Remove(c); cards.Add(c); }
        return taken;
    }

    // Step 1.2 and 1.3: draw the top `count` cards of the deck.
    public List<ActionCard> DrawFromDeck(int count)
    {
        List<ActionCard> seen = new List<ActionCard>();
        for (int i = 0; i < count && deck.Count > 0; i++) { seen.Add(deck[0]); deck.RemoveAt(0); }
        return seen;
    }

    // Step 1.2: "keep 2, and shuffle the other 2 back into their deck".
    // At the table the player chooses which to keep. The code has to choose by a rule: keep the cheapest cards
    // (fewest action points), so the character can play something on its first turn; ties keep the one drawn first.
    public List<ActionCard> KeepAndShuffleBack(List<ActionCard> seen, int keep)
    {
        List<ActionCard> byCost = new List<ActionCard>(seen);
        byCost.Sort((a, b) => a.Cost != b.Cost ? a.Cost.CompareTo(b.Cost) : seen.IndexOf(a).CompareTo(seen.IndexOf(b)));
        List<ActionCard> kept = byCost.GetRange(0, Mathf.Min(keep, byCost.Count));
        foreach (ActionCard c in seen)
        {
            if (kept.Contains(c)) cards.Add(c);
            else deck.Add(c);
        }
        Shuffle(deck);
        return kept;
    }

    // The digital option (GameManager > Whole Deck In Hand): every card goes straight to the hand.
    public void TakeWholeDeck()
    {
        cards.AddRange(deck);
        deck.Clear();
    }

    // End of round: draw `count` cards, then return extras over the hand limit to the deck.
    public void Draw(int count, int handLimit)
    {
        for (int i = 0; i < count && deck.Count > 0; i++)
        {
            cards.Add(deck[0]);
            deck.RemoveAt(0);
        }
        while (handLimit > 0 && cards.Count > handLimit)
        {
            ActionCard extra = cards[cards.Count - 1];
            cards.RemoveAt(cards.Count - 1);
            deck.Add(extra);
        }
    }

    static void Shuffle(List<ActionCard> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    public string HandText()
    {
        List<string> names = new List<string>();
        foreach (ActionCard c in cards) if (c != null) names.Add(c.cardName);
        return string.Join(", ", names);
    }
}
