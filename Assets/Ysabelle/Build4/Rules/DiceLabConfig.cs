using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Convergence.Rules
{
    // "2d6", "1d4+2" ...
    [Serializable]
    public struct DiceSpec
    {
        public int count;
        public int sides;
        public int flat;

        public DiceSpec(int count, int sides, int flat = 0)
        {
            this.count = count;
            this.sides = sides;
            this.flat = flat;
        }

        public bool IsNone => count <= 0 && flat == 0;
        public int Max => count * sides + flat;

        public override string ToString()
        {
            if (count <= 0) return flat.ToString();
            return flat == 0 ? $"{count}d{sides}" : $"{count}d{sides}+{flat}";
        }
    }

    // Build 4: the Thursday Dice and Chips Probability Lab (GDD v4.0, Section 4.7).
    // Build 8: this asset no longer holds any balance number. Its minion, melee, heal, stun and hand numbers were a
    // SECOND copy of numbers the game reads elsewhere (and had gone stale: minion Defense 9 / HP 6 here, 13 / 18 in
    // play). They now come from the BalanceConfig asset and the Card assets, and this asset keeps only the random
    // seed and the settings of the dice-generator check, which are not balance.
    [CreateAssetMenu(menuName = "Convergence/Dice Lab Config", fileName = "DiceLab")]
    public class DiceLabConfig : ScriptableObject
    {
        public const int DefaultSeed = 410;   // not balance: the class's seed for repeatable runs

        [Header("Seed - every random thing in the game comes from this one number")]
        public int seed = DefaultSeed;

        [Header("Generator check (2d6 x N, chi-square). Not balance: a test of the random number generator.")]
        public int histogramRolls;
        [Tooltip("Chi-square critical value, 10 degrees of freedom, p = 0.05")]
        public float chiSquareCritical;

        // ------------------------------------------------------------------

        static DiceLabConfig cached;

        // Loads Resources/DiceLab.asset. Falls back to an empty one (seed only) if the asset is missing.
        public static DiceLabConfig Load()
        {
            if (cached != null) return cached;
            cached = Resources.Load<DiceLabConfig>("DiceLab");
            if (cached == null)
            {
                cached = CreateInstance<DiceLabConfig>();
                Debug.LogWarning("[DiceLab] Resources/DiceLab.asset not found, using the default seed.");
            }
            return cached;
        }

        public static void Use(DiceLabConfig config)
        {
            if (config != null) cached = config;
        }

        // ---------------- Odds, computed by counting outcomes ----------------

        // Faces of a d20 that land a FULL hit (R-32): natural high always, natural low never, else d20 + bonus > Defense.
        public static int FullHitFaces(int attackBonus, int defense)
        {
            BalanceConfig b = BalanceConfig.Current;
            int n = 0;
            for (int f = 1; f <= b.d20Sides; f++)
                if (Rulings.IsFullHit(f, f + attackBonus, defense)) n++;
            return n;
        }

        // Ordered outcomes of NdS (+flat) that total at least `target`, out of S^N.
        public static (int ways, int total) WaysAtLeast(DiceSpec d, int target)
        {
            var dist = Distribution(d.count, d.sides);
            int ways = 0, total = 0;
            foreach (var kv in dist)
            {
                total += kv.Value;
                if (kv.Key + d.flat >= target) ways += kv.Value;
            }
            return (ways, total);
        }

        // sum -> number of ordered outcomes
        public static SortedDictionary<int, int> Distribution(int count, int sides)
        {
            var dist = new SortedDictionary<int, int> { { 0, 1 } };
            for (int i = 0; i < count; i++)
            {
                var next = new SortedDictionary<int, int>();
                foreach (var kv in dist)
                    for (int f = 1; f <= sides; f++)
                    {
                        next.TryGetValue(kv.Key + f, out int c);
                        next[kv.Key + f] = c + kv.Value;
                    }
                dist = next;
            }
            return dist;
        }

        static string Pct(int a, int b) => $"{a} of {b}, {100.0 * a / b:0.0}%";

        // Build 8: the dice-lab questions, answered from the numbers the game actually plays with.
        public string BuildReport()
        {
            BalanceConfig b = BalanceConfig.Current;
            int d = b.d20Sides;
            var sb = new StringBuilder();
            sb.AppendLine($"=== DICE LAB, from BalanceConfig and the Card assets  seed = {seed} ===");
            sb.AppendLine($"A  Full hit: d{d} + bonus > Defense (natural {b.naturalFullHit} always full, natural {b.naturalHalfHit} always half)");
            sb.AppendLine($"     Fighter +{b.fighter.attackBonus} vs minion (Def {b.minion.defense}):  {Pct(FullHitFaces(b.fighter.attackBonus, b.minion.defense), d)}");
            sb.AppendLine($"     Wizard +{b.wizard.attackBonus} vs Villain (Def {b.villain.defense}):  {Pct(FullHitFaces(b.wizard.attackBonus, b.villain.defense), d)}");
            sb.AppendLine($"     minion +{b.minion.attackBonus} vs Wizard (Def {b.wizard.defense}):   {Pct(FullHitFaces(b.minion.attackBonus, b.wizard.defense), d)}");
            sb.AppendLine($"     minion +{b.minion.attackBonus} vs Fighter (Def {b.fighter.defense}):  {Pct(FullHitFaces(b.minion.attackBonus, b.fighter.defense), d)}");

            DiceSpec melee = CardData.Find("Great Sword Attack").dice;
            var one = WaysAtLeast(melee, b.minion.hp);
            sb.AppendLine($"B  Great Sword {melee} >= {b.minion.hp} (one-shot a minion): {Pct(one.ways, one.total)}");

            DiceSpec heal = CardData.Find("Heal").dice, bite = Rulesheet.BiteDamage;
            var outheal = WaysAtLeast(heal, bite.Max + 1);
            sb.AppendLine($"C  Heal {heal} > the largest Bite ({bite} = {bite.Max}): {Pct(outheal.ways, outheal.total)}");

            int dc = CardData.Find("Stunning Strike").checkDC, stunMinion = 0, stunVillain = 0;
            for (int f = 1; f <= d; f++)
            {
                if (f + b.minion.constitution < dc) stunMinion++;
                if (f + b.villain.constitution < dc) stunVillain++;
            }
            sb.AppendLine($"D  Stunning Strike, stunned if d{d}+Con < DC {dc}: minion {Pct(stunMinion, d)}, Villain {Pct(stunVillain, d)}");
            sb.AppendLine($"E  Opening hand: a Hero draws {b.heroOpeningDraw} and keeps {b.heroOpeningKeep}; hand limit {b.handLimit}");
            return sb.ToString();
        }

        // Rolls 2d6 `histogramRolls` times on its own DiceService (same seed, so the game's
        // sequence is untouched) and compares with the expected 1-2-3-4-5-6-5-4-3-2-1 shape.
        // Not balance: the 2d6 here is the generator test, not a die from the game.
        public string RunHistogramCheck(out bool passed)
        {
            const int Dice = 2, Sides = 6;                                  // not balance: the test's own dice
            int low = Dice, high = Dice * Sides, mid = (low + high) / 2;   // not balance: middle of the histogram
            double ways = Math.Pow(Sides, Dice);
            var dice = new DiceService(seed);
            int[] observed = new int[high + 1];
            for (int i = 0; i < histogramRolls; i++) observed[dice.Roll(Dice, Sides)]++;

            double Expected(int t) => histogramRolls * (Sides - Mathf.Abs(t - mid)) / ways;

            var sb = new StringBuilder($"{Dice}d{Sides} x {histogramRolls} generator check (seed {seed})\n");
            sb.AppendLine("Total    :  " + Row(low, high, t => t.ToString()));
            sb.AppendLine("Expected :  " + Row(low, high, t => Expected(t).ToString("0.0")));
            sb.AppendLine("Observed :  " + Row(low, high, t => observed[t].ToString()));

            double chi = 0;
            for (int t = low; t <= high; t++)
            {
                double e = Expected(t);
                chi += (observed[t] - e) * (observed[t] - e) / e;
            }
            passed = chi < chiSquareCritical;
            sb.Append($"Chi-square = {chi:0.00} (fail at {chiSquareCritical}) -> {(passed ? "PASS" : "FAIL")}");
            return sb.ToString();
        }

        static string Row(int low, int high, Func<int, string> cell)
        {
            var sb = new StringBuilder();
            for (int t = low; t <= high; t++) sb.Append(cell(t).PadLeft(6));   // not balance: column width
            return sb.ToString();
        }
    }
}
