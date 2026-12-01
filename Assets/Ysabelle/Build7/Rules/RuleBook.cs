using System.Collections.Generic;
using System.Linq;

namespace Convergence.Rules
{
    // Build 7: every rule on the rulesheet that a program can evaluate as satisfied or violated,
    // with the id the team posted to the Rules section of the Index Cards Padlet.
    // Section numbers are the rewritten rulesheet's (1 What you are trying to do ... 8 Glossary).
    //
    //   Legality   - a player's choice. The game refuses it before anything happens, and the refusal names the id.
    //                LegalMoves never lists it; TurnStateMachine.Attempt refuses it if something asks anyway.
    //   Setup      - a setup step (placing a piece or a figure, dealing hands). Refused the same way during setup.
    //   Resolution - not a choice: what happens after a legal move (hit rule, pushes, revive rolls...).
    //                The code computes it with the shared Rulings functions; the rule check run verifies it.
    //
    // Rules that are advice or tone are not on the list. Rules that depend on a system the table has not
    // designed are in Excluded with the reason.
    public enum RuleKind { Legality, Setup, Resolution }

    public sealed class Rule
    {
        public readonly string id;
        public readonly string section;
        public readonly RuleKind kind;
        public readonly string title;   // short name, shown in a refusal
        public readonly string text;    // the rulesheet wording the check implements

        public Rule(string id, string section, RuleKind kind, string title, string text)
        {
            this.id = id; this.section = section; this.kind = kind; this.title = title; this.text = text;
        }
    }

    public static class RuleBook
    {
        public static readonly List<Rule> All = new List<Rule>
        {
            // ---------------- Setup (section 1 and 3) ----------------
            new Rule("R-01", "1", RuleKind.Setup, "Players and sides",
                "2 to 5 players. Exactly 1 player is the Villain. The other players share the 4 Heroes as evenly as possible: " +
                "1 Hero player controls all 4; 2 control 2 each; 3 split 2-1-1; 4 control 1 each."),
            new Rule("R-02", "3 (steps 6-7), 2", RuleKind.Setup, "Trackers start full",
                "Each tracker starts at the HP and Action Points printed on its character card (section 2 table)."),
            new Rule("R-03", "3 (steps 8-14)", RuleKind.Setup, "Opening hands",
                "Villain: Summon (Must Have) plus the top 3 cards, a hand of 4. Each Hero: draw 4, keep exactly 2, shuffle 2 back."),
            new Rule("R-04", "3 (steps 18-21)", RuleKind.Setup, "Environment pieces",
                "Place exactly as many environment pieces as the d6 shows, on empty squares, never in a start zone."),
            new Rule("R-05", "3 (step 20)", RuleKind.Setup, "Path between start zones",
                "After each piece is placed there must still be a path of open squares, up/down/left/right, from one start zone to the other."),
            new Rule("R-06", "3 (steps 22-23)", RuleKind.Setup, "Starting squares",
                "Each Hero starts on an empty square of the Hero start zone, the Villain on an empty square of the Villain start zone. Minions start off the board."),

            // ---------------- Legality: whose turn, and who can act (sections 1, 4, 7) ----------------
            new Rule("R-07", "1 (End trigger)", RuleKind.Legality, "Game over",
                "The game ends the moment either win condition is met, even in the middle of a turn. Nothing else may be done."),
            new Rule("R-08", "4", RuleKind.Legality, "Only on your turn",
                "Only the character whose turn it is may move or act. A player with several Heroes takes a separate turn for each and may not pool action points or cards between them."),
            new Rule("R-09", "4 (Downed characters)", RuleKind.Legality, "Downed can't act",
                "A downed character (0 HP) cannot move or take actions."),
            new Rule("R-10", "5 (Stunning Strike)", RuleKind.Legality, "Stunned loses its turn",
                "A character that failed against Stunning Strike loses its next turn."),
            new Rule("R-11", "7 (No legal move)", RuleKind.Legality, "End turn is always legal",
                "You may always skip your move, take no actions and say \"done.\""),

            // ---------------- Legality: movement (section 4) ----------------
            new Rule("R-12", "4 (Move)", RuleKind.Legality, "One move per turn",
                "You may move once per turn, and you may skip moving."),
            new Rule("R-13", "4 (Move)", RuleKind.Legality, "Movement squares, no diagonals",
                "Move up to your Movement in squares, up, down, left or right. You may not move diagonally."),
            new Rule("R-14", "4 (Move)", RuleKind.Legality, "Blocked squares",
                "You may not move onto or through a square with an environment piece or another figure. A downed figure still occupies its square."),
            new Rule("R-15", "5 (Judgement)", RuleKind.Legality, "Frozen",
                "A Frozen character cannot move or teleport (Tactical Shift, Misty Step, Shadow Veil, Swap) for 2 of its turns."),

            // ---------------- Legality: actions and cost (sections 4, 5, 7) ----------------
            new Rule("R-16", "4 (Act), 5", RuleKind.Legality, "Actions per turn",
                "Playing a card or Helping a downed ally uses 1 action. You get your character card's Actions number of actions each turn (1, +1 while Hasted). Unused actions do not carry over."),
            new Rule("R-17", "5 (Play an action card)", RuleKind.Legality, "Pay the full cost",
                "Playing a card costs the action points shown as circles. If you cannot pay the full cost, you cannot play the card."),
            new Rule("R-18", "4, 7 (One player, several Heroes)", RuleKind.Legality, "Your own hand",
                "A character plays only cards in its own hand (a stolen card only while Steal allows it)."),

            // ---------------- Legality: targeting (section 5 "Range, adjacency and lines") ----------------
            new Rule("R-19", "5 (Range)", RuleKind.Legality, "Range",
                "Range is counted in squares up, down, left or right, around environment pieces like movement. The target must be within the card's range. Eldritch Blast and teleports count straight through pieces."),
            new Rule("R-20", "5 (Adjacent)", RuleKind.Legality, "Adjacent",
                "Adjacent means any of the 8 squares touching yours, diagonals included. A card that says adjacent needs the target there."),
            new Rule("R-21", "5 (Line cards)", RuleKind.Legality, "Lines",
                "Line cards fire in one of the 4 straight directions and stop at an environment piece or the edge. Bow Shot and Force Blast hit only the first character they reach."),
            new Rule("R-22", "5 (Friendly fire), card text", RuleKind.Legality, "Who a card may target",
                "Cards that help (Heal, Surge, Haste, Swap, Beacon of Hope, Restore, Greater Restore) work on allies only, as each card says: Heal and Haste an ally or yourself; Surge and Swap an ally; Beacon of Hope a Hero or yourself; Restore and Greater Restore the Fighter, Monk or Wizard. Judgement targets one enemy."),
            new Rule("R-23", "5 (Teleport), Summon", RuleKind.Legality, "Empty destination",
                "A teleport or a summoned minion goes on an empty square within the card's range."),

            // ---------------- Legality: card conditions (section 5 card tables) ----------------
            new Rule("R-24", "5 (Meditation)", RuleKind.Legality, "Meditation not at full HP",
                "Meditation cannot be played at full HP."),
            new Rule("R-25", "5 (Short Rest)", RuleKind.Legality, "Short Rest not at full points",
                "Short Rest cannot be played at full action points."),
            new Rule("R-26", "5 (Rage), 7", RuleKind.Legality, "Rage while raging",
                "Rage cannot be played while Rage is active (the one exception to \"a buff that is already active resets\")."),
            new Rule("R-27", "5 (Summon)", RuleKind.Legality, "Minion limit",
                "There can never be more minions on the board than Heroes who are not downed. Summon places only up to that limit."),
            new Rule("R-28", "5 (Steal)", RuleKind.Legality, "Steal",
                "Steal takes a random card from a Hero who holds at least one. The Villain may play it, paying with its own action points, only during its next 2 turns; then it goes back."),

            // ---------------- Legality: helping and minions (sections 4, 5) ----------------
            new Rule("R-29", "5 (Help a downed ally)", RuleKind.Legality, "Help a downed ally",
                "Costs 1 action and 0 action points. Your figure must be adjacent to a downed Hero. The Villain cannot be helped."),
            new Rule("R-30", "4 (Minions)", RuleKind.Legality, "Minion turns",
                "Minions act during the Villain's turn, after the Villain finishes. Each minion may move up to 5 squares and then Bite once; it cannot move after it Bites. Minions do not use the Villain's actions or action points."),
            new Rule("R-31", "5 (Bite)", RuleKind.Legality, "Bite",
                "Only minions Bite. A Bite attacks one adjacent character."),

            // ---------------- Resolution (computed, verified by the rule check run) ----------------
            new Rule("R-32", "5 (How attacks work)", RuleKind.Resolution, "Full and half hits",
                "d20 + Attack Bonus higher than Defense is a full hit; equal or lower is a half hit (half the damage, rounded down, which can be 0). A natural 20 is always full, a natural 1 always half."),
            new Rule("R-33", "5 (How attacks work)", RuleKind.Resolution, "One roll for many targets",
                "A card that attacks several characters rolls 1 d20 and compares it with each target's Defense, then rolls damage once for everyone hit. Damage bonuses are added to the damage roll."),
            new Rule("R-34", "5 (How attacks work)", RuleKind.Resolution, "Extras on full hits only",
                "Pushes, stuns and other extra effects (Lightning Strike's arc, Palm Strike's push) happen only on a full hit."),
            new Rule("R-35", "5 (Push)", RuleKind.Resolution, "Push",
                "A pushed figure moves straight away from the attacker one square at a time and stops at the edge, a piece or a figure, with no extra damage. Several pushed at once: farthest first."),
            new Rule("R-36", "4 (Downed characters)", RuleKind.Resolution, "Downed and getting up",
                "At 0 HP a character is downed; further damage has no effect. At the start of a downed Hero's turn it rolls d20 + Constitution: 10 or higher stands up with 1 HP and plays the turn; 9 or lower ends the turn. The Villain never rolls."),
            new Rule("R-37", "5 (Help a downed ally)", RuleKind.Resolution, "Help roll",
                "The downed Hero rolls d20 + Constitution. 10 or higher stands up with half its maximum HP, rounded down."),
            new Rule("R-38", "7 (Healing caps)", RuleKind.Resolution, "Healing caps",
                "Healing never raises HP above the character card's maximum, and it does not stand up a downed Hero."),
            new Rule("R-39", "7 (Same buff twice)", RuleKind.Resolution, "Buffs reset, never stack",
                "A buff that is already active resets to its full duration. Two copies never stack."),
            new Rule("R-40", "4 (End of round), 7", RuleKind.Resolution, "End of round",
                "After the last turn of a round every character regains 1 action point (up to its maximum), draws 1 card (nothing if its deck is empty), and returns cards to the bottom of its deck until it holds 5."),
            new Rule("R-41", "4 (Action cards stay)", RuleKind.Resolution, "Cards stay in hand",
                "Playing a card does not discard it. You may play it again on a later action if you can pay."),
            new Rule("R-42", "1 (Win condition, Tiebreaker)", RuleKind.Resolution, "Who wins",
                "The Heroes win when the Villain is downed. The Villain wins when all four Heroes are downed at the same time. If one effect does both, the Heroes win."),
            new Rule("R-43", "3 (steps 24-25), 4", RuleKind.Resolution, "Turn order",
                "Every player rolls a d20 (reroll ties for the highest); the highest goes first and play passes clockwise. A player with several Heroes takes a turn for each, one after the other."),
        };

        static Dictionary<string, Rule> byId;

        public static Rule Get(string id)
        {
            byId ??= All.ToDictionary(r => r.id);
            return byId.TryGetValue(id, out var r) ? r : null;
        }

        // Rulesheet rules left off the list, and why. "Do not invent the missing system."
        public static readonly List<(string rule, string why)> Excluded = new List<(string, string)>
        {
            ("Section 3, step 19: \"If the piece is a river, the other team immediately places 1 bridge on a square of that river ... If no bridge square keeps a path open, move the river.\"",
             "The rulesheet does not yet say what a river is: section 2 lists the environment pieces as \"[Describe each type.]\". Without a river's shape and size there is no way to decide which squares are \"that river\" or where a bridge may go. The build places one-square pieces only, and R-05 (the path rule) still applies to every piece."),
            ("Section 5, Palm Strike: \"the target rolls 1 d20 + Athletics; on 12 or lower, push it 6 squares\"",
             "Kept as a resolution rule, but the Athletics number is not designed: the section 2 table prints Constitution only, and Brain and Athletics are named in the glossary without values. The build uses Athletics 0 for everyone until the table prints the numbers. No value was invented."),
            ("Section 2, component counts marked [Confirm] (dice counts, minion figures, board colour)",
             "These describe the box, not play. Nothing a player does can violate them."),
        };
    }
}
