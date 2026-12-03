using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Convergence.Rules
{
    public enum Role { Fighter, Wizard, Monk, Cleric, Villain, Minion }
    public enum Faction { Heroes, Villain }

    // How a card finds its targets (rulesheet section 5, "Range, adjacency and lines").
    public enum Targeting
    {
        Adjacent,            // one character on the 8 squares around you
        AllAdjacent,         // everyone on the 8 squares around you (Roundhouse Kick, Ribbit, Absorb)
        Range,               // one character within N squares, counted around environment pieces
        RangeIgnoresPieces,  // one character within N squares, straight through pieces and figures (Eldritch Blast)
        Line,                // straight line, stops at the first character (Bow Shot, Force Blast)
        LinePierce,          // straight line through every character (Bubble Beam): pick a direction
        Self,
        Ally,                // one ally within N (0 = anywhere)
        Enemy,               // one enemy within N
        EmptySquare,         // teleport to an empty square within N
        AllLivingHeroes,     // Mass Heal
        Summon,              // minions onto empty squares within N
        HeroHand             // Steal: a Hero holding at least one card
    }

    public enum EffectTick { StartOfTurn, EndOfTurn }

    public class CardDef
    {
        public string name;
        public PlayerAction verb;
        public int cost;
        public Targeting targeting;
        public int range;

        public DiceSpec damage;
        public int push;
        public bool arcsToAdjacent;      // Lightning Strike: arcPercent of the damage, rounded up, to everyone next to the target
        public int arcPercent;
        public bool pushOnAthleticsSave; // Palm Strike: push only if the target's d20 + Athletics is saveDC or lower
        public bool absorb;              // Absorb

        public DiceSpec heal;
        public bool allyIncludesSelf;    // "an ally or yourself"
        public bool heroesOnly;          // Beacon of Hope: "One Hero or yourself"
        public bool fighterMonkWizard;   // Restore / Greater Restore: "The Fighter, Monk or Wizard"

        public string buffName;          // Support buffs and Judgement
        public int buffTurns;
        public int buffDamage, buffMove, buffDefense, buffActions;
        public EffectTick buffTick = EffectTick.EndOfTurn;
        public bool cannotReplayWhileActive;   // Rage (R-26)

        public int saveDC;               // Stunning Strike 15, Judgement 13: below this fails
        public bool stun;                // Stunning Strike
        public int restorePoints;        // Short Rest: +2 to yourself
        public DiceSpec restoreTarget;   // Restore 1, Greater Restore 1d4
        public bool notAtFullHp;         // Meditation (R-24)
        public bool notAtFullPoints;     // Short Rest (R-25)
        public bool swap;                // Swap
        public DiceSpec summonDice;      // Summon (Must Have): 1d4

        public bool Helps => verb == PlayerAction.Support || swap || !restoreTarget.IsNone;

        public CardDef Clone() => (CardDef)MemberwiseClone();
    }

    // A timed token on a character (Rage 3, Surge 1, Defensive Stance 3, Haste 3, Beacon 4, Frozen 2).
    public class Effect
    {
        public string name;
        public int counter;
        public EffectTick tick;
        public int damage, move, defense, actions;
        public bool frozen;
    }

    // A card the Villain took with Steal (R-28).
    public class StolenCard
    {
        public CardDef card;
        public Character from;
        public int turnsLeft = BalanceConfig.Current.stolenCardTurns;
        public bool usableNow;           // false on the turn it was stolen: "for your NEXT 2 turns"
    }

    public class Character
    {
        public string name;
        public Role role;
        public Faction faction;

        public int maxHp, hp, baseDefense, attackBonus, con, athletics, baseMove, points, maxPoints;
        public int baseActions = 1;      // "Every character starts with 1 Action."

        public Vector2Int pos;
        public bool onBoard = true;

        public List<CardDef> hand = new List<CardDef>();
        public List<CardDef> deck = new List<CardDef>();
        public List<Effect> effects = new List<Effect>();
        public List<StolenCard> stolen = new List<StolenCard>();

        // Turn state
        public int actionsLeft;
        public bool hasMoved;
        public bool hasBitten;           // minions
        public bool stunned;             // loses its next turn

        public bool IsDowned => hp <= 0;
        public bool IsHero => faction == Faction.Heroes;
        public bool IsMinion => role == Role.Minion;
        public bool IsVillain => role == Role.Villain;
        public bool IsActive => onBoard && !IsDowned;

        public int DamageBonus => effects.Sum(e => e.damage);
        public int Movement => baseMove + effects.Sum(e => e.move);
        public int Defense => baseDefense + effects.Sum(e => e.defense);
        public int ActionsPerTurn => baseActions + effects.Sum(e => e.actions);
        public bool IsFrozen => effects.Any(e => e.frozen);

        public Effect GetEffect(string effectName) => effects.Find(e => e.name == effectName);
        public bool HasEffect(string effectName) => GetEffect(effectName) != null;
        public bool IsAllyOf(Character other) => other != null && other.faction == faction;

        public string Status() =>
            $"{name} HP {hp}/{maxHp}  AP {points}/{maxPoints}  at {GameAction.Sq(pos)}" +
            (IsDowned && !IsMinion ? "  DOWNED" : "") +
            (effects.Count > 0 ? "  [" + string.Join(", ", effects.ConvertAll(e => $"{e.name} {e.counter}")) + "]" : "") +
            (stunned ? "  [Stunned]" : "");
    }

    public class GameState
    {
        // Rulesheet section 2: "A foam-board grid of 10 squares by 15 squares." Row 0 is the Heroes' short edge.
        // Build 8: the board size comes from the board asset named on the BalanceConfig, the start zones from the config.
        public static int Columns => BalanceConfig.Current.engineBoard.columns;
        public static int Rows => BalanceConfig.Current.engineBoard.rows;
        public static int StartZoneDepth => BalanceConfig.Current.engineBoard.startZoneRows;   // on the board asset: one number, one place (Build 8)

        public readonly bool[,] blocked = new bool[Columns, Rows];
        public readonly List<Character> characters = new List<Character>();   // Heroes, Villain, minions on the board

        // Turn order (R-43): one entry per character turn; minions are not in it, they act inside the Villain's turn.
        public readonly List<Character> turnOrder = new List<Character>();
        public int turnIndex;
        public int round = 1;
        public int turnsTaken;

        // Seats (R-01): seat i controls these characters.
        public readonly List<List<Character>> seats = new List<List<Character>>();

        // Minion turns (R-30): filled when the Villain ends its turn, emptied one minion at a time.
        public readonly List<Character> minionQueue = new List<Character>();
        public Character activeMinion;

        // Setup (R-04)
        public int piecesRolled;
        public int piecesPlaced;

        public bool gameOver;
        public Faction? winner;

        public DiceLabConfig lab;
        public DiceService dice;
        int minionSerial;

        public Character Villain => characters.Find(c => c.IsVillain);
        public List<Character> Heroes => characters.FindAll(c => c.IsHero);
        public List<Character> MinionsOnBoard => characters.FindAll(c => c.IsMinion && c.onBoard);
        public int HeroesNotDowned => Heroes.Count(h => !h.IsDowned);

        // Whoever may act right now: a minion during the Villain's minion phase, otherwise the turn-order character.
        public Character Active => activeMinion ?? (turnOrder.Count > 0 ? turnOrder[turnIndex] : null);
        public Character CurrentActor => Active;

        public GameState(DiceLabConfig lab, DiceService dice)
        {
            this.lab = lab;
            this.dice = dice;
        }

        // ---------------- Board ----------------

        public static bool InBounds(Vector2Int p) => p.x >= 0 && p.y >= 0 && p.x < Columns && p.y < Rows;
        public bool IsBlocked(Vector2Int p) => !InBounds(p) || blocked[p.x, p.y];

        // Any figure on the square, downed ones included: a downed figure lies on its side but is still there (R-14).
        public Character CharacterAt(Vector2Int p)
        {
            foreach (var c in characters)
                if (c.onBoard && c.pos == p) return c;
            return null;
        }

        public bool IsEmpty(Vector2Int p) => InBounds(p) && !IsBlocked(p) && CharacterAt(p) == null;

        public static bool InStartZone(Faction f, Vector2Int p) =>
            f == Faction.Heroes ? p.y < StartZoneDepth : p.y >= Rows - StartZoneDepth;

        public static int Orthogonal(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        public static bool Adjacent(Vector2Int a, Vector2Int b) =>
            a != b && Mathf.Abs(a.x - b.x) <= 1 && Mathf.Abs(a.y - b.y) <= 1;

        public static readonly Vector2Int[] Straight = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        public IEnumerable<Vector2Int> AdjacentSquares(Vector2Int p)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    var q = new Vector2Int(p.x + dx, p.y + dy);
                    if ((dx != 0 || dy != 0) && InBounds(q)) yield return q;
                }
        }

        public static IEnumerable<Vector2Int> AllSquares()
        {
            for (int y = 0; y < Rows; y++)
                for (int x = 0; x < Columns; x++)
                    yield return new Vector2Int(x, y);
        }

        // A fingerprint of everything a path depends on (pieces and figure squares). Floods are cached per
        // fingerprint, so LegalMoves can ask about every square on the board without redoing the search each time.
        int BoardStamp()
        {
            unchecked
            {
                int h = 17;   // not balance: hash seed
                for (int x = 0; x < Columns; x++)
                    for (int y = 0; y < Rows; y++)
                        if (blocked[x, y]) h = h * 31 + x * Rows + y;   // not balance: hash multiplier
                foreach (var c in characters)
                    if (c.onBoard) h = h * 31 + c.pos.x * 1000 + c.pos.y + 7;   // not balance: hash multiplier
                return h;
            }
        }

        int cacheStamp;
        readonly Dictionary<(Vector2Int, bool), Dictionary<Vector2Int, int>> floodCache = new Dictionary<(Vector2Int, bool), Dictionary<Vector2Int, int>>();

        Dictionary<Vector2Int, int> CachedFlood(Vector2Int from, bool figuresBlock)
        {
            int stamp = BoardStamp();
            if (stamp != cacheStamp) { floodCache.Clear(); cacheStamp = stamp; }
            if (!floodCache.TryGetValue((from, figuresBlock), out var d))
            {
                d = figuresBlock ? Flood(from, IsEmpty) : Flood(from, q => !IsBlocked(q));
                floodCache[(from, figuresBlock)] = d;
            }
            return d;
        }

        // Up/down/left/right steps from `from`, entering only squares `canEnter` allows. -1 = unreachable.
        Dictionary<Vector2Int, int> Flood(Vector2Int from, System.Func<Vector2Int, bool> canEnter)
        {
            var dist = new Dictionary<Vector2Int, int> { { from, 0 } };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                foreach (var d in Straight)
                {
                    var q = p + d;
                    if (dist.ContainsKey(q) || !InBounds(q) || !canEnter(q)) continue;
                    dist[q] = dist[p] + 1;
                    queue.Enqueue(q);
                }
            }
            return dist;
        }

        // R-13/R-14: shortest walk that never enters or crosses a piece or a figure. -1 = no way there.
        public int WalkDistance(Vector2Int from, Vector2Int to)
        {
            var d = CachedFlood(from, true);
            return d.TryGetValue(to, out int n) ? n : -1;
        }

        public List<Vector2Int> Reachable(Vector2Int from, int steps) =>
            CachedFlood(from, true).Where(kv => kv.Value >= 1 && kv.Value <= steps).Select(kv => kv.Key)
                                .OrderBy(p => p.y).ThenBy(p => p.x).ToList();

        // R-19: range counted up/down/left/right around environment pieces. Figures do not block range.
        public int RangeDistance(Vector2Int from, Vector2Int to)
        {
            var d = CachedFlood(from, false);
            return d.TryGetValue(to, out int n) ? n : -1;
        }

        // R-05: is there a path of open squares (no pieces; figures don't matter) from one start zone to the other?
        public bool StartZonesConnected()
        {
            for (int x = 0; x < Columns; x++)
            {
                var from = new Vector2Int(x, 0);
                if (IsBlocked(from)) continue;
                var d = CachedFlood(from, false);
                if (d.Keys.Any(p => p.y >= Rows - StartZoneDepth)) return true;
            }
            return false;
        }

        // Squares along a straight line, stopping before an environment piece or the edge (R-21).
        public List<Vector2Int> LineSquares(Vector2Int from, Vector2Int dir, int range)
        {
            var result = new List<Vector2Int>();
            for (int step = 1; step <= range; step++)
            {
                var q = from + dir * step;
                if (IsBlocked(q)) break;
                result.Add(q);
            }
            return result;
        }

        public Character NearestEnemy(Character c, bool standingOnly = true)
        {
            Character best = null;
            int bestDist = int.MaxValue;
            foreach (var o in characters)
            {
                if (!o.onBoard || o.IsAllyOf(c) || (standingOnly && o.IsDowned)) continue;
                int d = Orthogonal(c.pos, o.pos);
                if (d < bestDist) { bestDist = d; best = o; }
            }
            return best;
        }

        public Character SpawnMinion(Vector2Int at)
        {
            var m = new Character
            {
                name = $"Minion {++minionSerial}",
                role = Role.Minion,
                faction = Faction.Villain,
                maxHp = Rulesheet.MinionHp,
                hp = Rulesheet.MinionHp,
                baseDefense = Rulesheet.MinionDefense,
                attackBonus = Rulesheet.MinionAttackBonus,
                con = Rulesheet.MinionConstitution,
                baseMove = Rulesheet.MinionMovement,
                pos = at
            };
            characters.Add(m);
            return m;
        }
    }
}
