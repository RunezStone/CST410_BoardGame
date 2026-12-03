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
