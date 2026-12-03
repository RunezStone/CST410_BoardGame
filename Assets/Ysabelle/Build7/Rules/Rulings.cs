using UnityEngine;

namespace Convergence.Rules
{
    // A refused move: which rule it broke (so a playtester can look it up on the rulesheet) and why.
    public sealed class Refusal
    {
        public readonly string ruleId;
        public readonly string detail;

        public Refusal(string ruleId, string detail)
        {
            this.ruleId = ruleId;
            this.detail = detail;
        }

        public Rule Rule => RuleBook.Get(ruleId);

        // "REFUSED R-13 (Movement squares, no diagonals): ..."
        public override string ToString() => $"REFUSED {ruleId} ({Rule?.title ?? "?"}): {detail}";
    }

    // Build 7: the rules themselves, one small function per rule id, written against plain facts
    // (numbers and yes/no) so BOTH callers use the same code:
    //   - the rules engine (RuleChecks, LegalMoves, TurnStateMachine) in Build4/Rules
    //   - the playable GamePlay scene (PlayerManager, ActionCard and the card scripts)
    // A check returns null when the rule is satisfied and a Refusal naming the rule when it is not.
    // Resolution rules (R-32 onward) return the outcome instead, so both callers compute it the same way.
    public static class Rulings
    {
        static Refusal No(string id, string detail) => new Refusal(id, detail);

        // Build 8: every number a rule compares against comes from the BalanceConfig asset.
        static BalanceConfig B => BalanceConfig.Current;

        // ================= Setup =================

        // R-01. Returns how many Heroes each Hero player controls, or a refusal.
        public static Refusal PlayerCount(int players)
        {
            if (players < B.minPlayers || players > B.maxPlayers) return No("R-01", $"{players} players; Convergence is for {B.minPlayers} to {B.maxPlayers}.");
            return null;
        }

        // R-01: Hero split for a player count (index = Hero player, value = number of Heroes).
        // Build 8: worked out from the Hero count instead of a table of literals. One player is the Villain;
        // the Heroes are dealt out one at a time, first Hero player first (4 Heroes: 4 / 2,2 / 2,1,1 / 1,1,1,1).
        public static int[] HeroSplit(int players)
        {
            if (PlayerCount(players) != null) return new int[0];
            int heroPlayers = players - 1;
            var split = new int[heroPlayers];
            for (int h = 0; h < B.heroCount; h++) split[h % heroPlayers]++;
            return split;
        }

        // R-02
        public static Refusal TrackerStart(string who, int hp, int printedHp, int points, int printedPoints)
        {
            if (hp != printedHp) return No("R-02", $"{who} starts at {hp} HP; the character card says {printedHp}.");
            if (points != printedPoints) return No("R-02", $"{who} starts at {points} action points; the character card says {printedPoints}.");
            return null;
        }

        // R-03
        public static Refusal OpeningHand(string who, bool isVillain, int handSize, bool holdsSummon)
        {
            if (isVillain)
            {
                if (!holdsSummon) return No("R-03", "The Villain's opening hand must include Summon (Must Have).");
                int villainHand = B.villainOpeningDraw + 1;   // + Summon
                if (handSize != villainHand) return No("R-03", $"The Villain's opening hand is {handSize} cards; it must be Summon plus {B.villainOpeningDraw} = {villainHand}.");
                return null;
            }
            if (handSize != B.heroOpeningKeep) return No("R-03", $"{who} kept {handSize} cards; a Hero draws {B.heroOpeningDraw} and keeps exactly {B.heroOpeningKeep}.");
            return null;
        }

        // R-04
        public static Refusal PiecePlacement(bool inStartZone, bool squareEmpty, int placedSoFar, int rolled)
        {
            if (placedSoFar >= rolled) return No("R-04", $"The d6 showed {rolled}; {placedSoFar} pieces are already on the board.");
            if (inStartZone) return No("R-04", "Environment pieces may not go in a start zone.");
            if (!squareEmpty) return No("R-04", "Environment pieces go on empty squares.");
            return null;
        }

        // R-05
        public static Refusal PathStillOpen(bool pathExists) =>
            pathExists ? null : No("R-05", "That piece would cut every up/down/left/right path between the two start zones.");

        // R-06
        public static Refusal StartingSquare(string who, bool inOwnStartZone, bool squareEmpty)
        {
            if (!inOwnStartZone) return No("R-06", $"{who} must start in its own start zone (the {GameState.StartZoneDepth} rows nearest its edge).");
            if (!squareEmpty) return No("R-06", $"{who} must start on an empty square.");
            return null;
        }

        // ================= Who may act =================

        public static Refusal GameOver(bool over) =>
            over ? No("R-07", "The game is over. A win condition has been met.") : null;

        public static Refusal OnTurn(string who, bool isTheirTurn) =>
            isTheirTurn ? null : No("R-08", $"It is not {who}'s turn.");

        public static Refusal NotDowned(string who, bool downed) =>
            downed ? No("R-09", $"{who} is downed (0 HP) and cannot move or take actions.") : null;

        public static Refusal NotStunned(string who, bool stunned) =>
            stunned ? No("R-10", $"{who} is stunned and loses this turn.") : null;

        // ================= Movement =================

        public static Refusal MoveOnce(string who, bool hasMoved) =>
            hasMoved ? No("R-12", $"{who} has already moved this turn.") : null;

        public static Refusal NotFrozen(string who, bool frozen, string what = "move") =>
            frozen ? No("R-15", $"{who} is Frozen and cannot {what}.") : null;

        // R-13 / R-14. `straightSteps` = the up/down/left/right count ignoring everything;
        // `pathSteps` = the shortest legal path (around pieces and figures), -1 if there is none.
        public static Refusal MoveTo(string who, bool destinationIsBlocked, bool destinationHasFigure,
                                     int straightSteps, int pathSteps, int movement)
        {
            if (straightSteps == 0) return No("R-13", $"{who} is already on that square.");
            if (destinationIsBlocked) return No("R-14", "That square has an environment piece on it.");
            if (destinationHasFigure) return No("R-14", "That square has another figure on it.");
            if (straightSteps > movement)
                return No("R-13", $"That square is {straightSteps} squares away counting up/down/left/right (no diagonals); {who}'s Movement is {movement}.");
            if (pathSteps < 0 || pathSteps > movement)
                return No("R-14", pathSteps < 0
                    ? "Every path there goes through an environment piece or another figure."
                    : $"The way around the pieces and figures in between is {pathSteps} squares; {who}'s Movement is {movement}.");
            return null;
        }

        // ================= Actions and cost =================

        public static Refusal HasAction(string who, int actionsLeft, int actionsPerTurn) =>
            actionsLeft > 0 ? null : No("R-16", $"{who} has used {actionsPerTurn} of {actionsPerTurn} action(s) this turn.");

        public static Refusal CanPay(string who, string card, int points, int cost) =>
            points >= cost ? null : No("R-17", $"{card} costs {cost} action point(s); {who} has {points}.");

        public static Refusal InHand(string who, string card, bool inHand) =>
            inHand ? null : No("R-18", $"{card} is not in {who}'s hand.");

        // ================= Targeting =================

        public static Refusal InRange(string card, int distance, int range) =>
            distance >= 0 && distance <= range ? null
            : No("R-19", distance < 0 ? $"No way around the environment pieces to that target for {card}."
                                      : $"That target is {distance} squares away; {card} has range {range}.");

        public static Refusal IsAdjacent(string card, bool adjacent) =>
            adjacent ? null : No("R-20", $"{card} needs a target on one of the 8 squares touching yours.");

        public static Refusal FirstInLine(string card, bool inStraightLine, bool firstCharacter, bool blockedByPiece)
        {
            if (!inStraightLine) return No("R-21", $"{card} fires up, down, left or right only.");
            if (blockedByPiece) return No("R-21", $"{card} stops at the environment piece in the way.");
            if (!firstCharacter) return No("R-21", $"{card} stops at the first character it reaches; another character is in the way.");
            return null;
        }

        public static Refusal HelpTarget(string card, bool ok, string who) =>
            ok ? null : No("R-22", $"{card} can only target {who}.");

        public static Refusal EmptyDestination(string card, bool empty) =>
            empty ? null : No("R-23", $"{card} must land on an empty square.");

        // ================= Card conditions =================

        public static Refusal MeditationNotFull(int hp, int maxHp) =>
            hp < maxHp ? null : No("R-24", $"Meditation cannot be played at full HP ({hp}/{maxHp}).");

        public static Refusal ShortRestNotFull(int points, int maxPoints) =>
            points < maxPoints ? null : No("R-25", $"Short Rest cannot be played at full action points ({points}/{maxPoints}).");

        public static Refusal RageNotActive(bool raging) =>
            raging ? No("R-26", "Rage is already active; it cannot be played again until it ends.") : null;

        // R-27: the limit itself, shared by both callers.
        // Build 8 (change B8-1): limit = minionsPerStandingHero x Heroes not downed + minionLimitFlat, both on the asset.
        public static int MinionLimit(int heroesNotDowned) => B.MinionLimit(heroesNotDowned);

        public static Refusal MinionRoom(int minionsOnBoard, int heroesNotDowned) =>
            minionsOnBoard < MinionLimit(heroesNotDowned) ? null
            : No("R-27", $"{minionsOnBoard} minions on the board and {heroesNotDowned} Heroes not downed; the limit is {MinionLimit(heroesNotDowned)}.");

        public static Refusal StealTarget(bool isHero, int cardsInHand)
        {
            if (!isHero) return No("R-28", "Steal takes a card from a Hero's hand.");
            if (cardsInHand <= 0) return No("R-28", "That Hero has no cards in hand to steal.");
            return null;
        }

        public static Refusal StolenCardPlayable(string card, bool availableNow) =>
            availableNow ? null : No("R-28", $"The stolen {card} can be played on the Villain's next {B.stolenCardTurns} turns, not the turn it was stolen.");

        // ================= Help and minions =================

        public static Refusal HelpDownedAlly(bool adjacent, bool targetIsDowned, bool targetIsHero, bool sameTeam)
        {
            if (!targetIsHero) return No("R-29", "Only a downed Hero can be helped. The Villain cannot be helped.");
            if (!sameTeam) return No("R-29", "Help a downed ally works on your own team only.");
            if (!targetIsDowned) return No("R-29", "That Hero is not downed.");
            if (!adjacent) return No("R-29", "Your figure must be adjacent to the downed Hero.");
            return null;
        }

        public static Refusal MinionMayMove(bool hasBitten) =>
            hasBitten ? No("R-30", "A minion moves and then Bites; it cannot move after it Bites.") : null;

        public static Refusal MinionMayBite(bool hasBitten) =>
            hasBitten ? No("R-30", "Each minion may Bite once.") : null;

        public static Refusal MinionTurnNow(bool villainFinished) =>
            villainFinished ? null : No("R-30", "Minions act after the Villain finishes its turn.");

        public static Refusal OnlyMinionsBite(bool isMinion) =>
            isMinion ? null : No("R-31", "Only minions Bite.");

        // ================= Resolution (R-32 onward): computed the same way everywhere =================

        // R-32: true = full hit.
        public static bool IsFullHit(int d20, int total, int defense)
        {
            if (d20 >= B.naturalFullHit) return true;
            if (d20 <= B.naturalHalfHit) return false;
            return total > defense;
        }

        // R-32: half the damage, rounded down. 1 damage halves to 0; the rulesheet allows it.
        public static int HalfDamage(int damage) => damage <= 0 ? 0 : damage / B.halfHitDivisor;

        // R-36 and R-37: the same 10-or-higher line for getting up alone and for being helped.
        public static int ReviveTarget => B.reviveTarget;
        public static bool ReviveSucceeds(int d20PlusCon) => d20PlusCon >= ReviveTarget;
        public static int SelfReviveHp => B.selfReviveHp;
        public static int HelpReviveHp(int maxHp) => maxHp / B.helpReviveHpDivisor;

        // R-38
        public static int HealTo(int hp, int maxHp, int amount, bool downed) => downed ? hp : Mathf.Min(maxHp, hp + amount);

        // R-42: null = nobody has won yet.
        public static Faction? Winner(bool villainDowned, bool allHeroesDowned)
        {
            if (villainDowned) return Faction.Heroes;          // includes the tiebreaker
            if (allHeroesDowned) return Faction.Villain;
            return null;
        }

        // Lightning Strike's arc: a percentage of the damage, rounded UP, no roll. The percentage is on the card asset.
        public static int ArcDamage(int damage, int percent) => Mathf.CeilToInt(damage * percent / 100f);   // not balance: percent to fraction
    }
}
