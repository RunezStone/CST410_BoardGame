using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Build 9: the rule sheet's "The Setup", step for step, as code.
//
// Hold the rule sheet next to this file: every numbered line on it is one method below, named after it, and
// Run() calls them in the same order. Nothing in GameManager sets up the game any more; it calls Run() and waits.
//
//   The rule sheet                                                       This file
//   (before step 1) open the box, take out what the scenario uses        Step0_OpenTheBoxAndSeatThePlayers
//   Step 1. Draw opening hands
//     1. Each player shuffles their character's deck and grabs their     Step1_1_ShuffleDeckAndTakeCharacterCard
//        character card.
//     2. Heroes draw 4 cards, keep 2, and shuffle the other 2 back.      Step1_2_HeroesDrawFourKeepTwo
//     3. The Villain takes the "Must Have" card out first, shuffles,     Step1_3_VillainTakesMustHaveThenDrawsThree
//        then draws 3 more.
//   Step 2. Build the board
//     1. Lay out the board. The first 2 rows at each end are the         Step2_1_LayOutTheBoard
//        start zones.
//     2. One player rolls 1d6: how many environment pieces.              Step2_2_RollD6ForEnvironmentPieces
//     3. Every player rolls 1d20. Highest places first, then clockwise.  Step2_3_RollD20ForWhoPlacesFirst
//        Reroll ties.
//     4. Draw the top environment card and place the matching piece      Step2_4_DrawCardsAndPlacePieces
//        (not in a start zone; a path must stay open; a river gets a
//        bridge from the next player, or the river moves).
//     5. Environment pieces block movement and attacks.                  Step2_5_PiecesBlockMovementAndAttacks
//   Step 3. Place the figures
//     1. The heroes choose a starting edge; the Villain takes the other. Step3_1_HeroesChooseAStartingEdge
//     2. Each player places their figure on any square in their zone.    Step3_2_PlaceFiguresInStartZones
//     3. Set every character's HP and points to the card's maximum.      Step3_3_SetHpAndPointsToMaximum
//   Step 4. Roll for turn order: every player rolls 1d20, highest goes   Step4_RollForTurnOrder
//      first, play goes clockwise. Reroll ties.
//
// Where a person decides by judgement, the code decides by a rule, and the method says which rule
// (Docs/Build9/Build9_NOTES.md lists them). Where a Build 5 scenario's setup card fixes something (its pieces, its
// start squares), that step lays out what the card says, the way a player reading the card would.
public class SetupProcedure : MonoBehaviour
{
    // ------------------------------------------------------------------ what the setup did (for the cold start check)

    public bool Done { get; private set; }
    public string CurrentStep { get; private set; } = "";
    public readonly List<string> StepsDone = new List<string>();
    public readonly List<string> Record = new List<string>();          // every roll, draw and placement, in order
    public int PiecesRolled { get; private set; } = -1;                // -1 = the scenario card fixed the pieces
    public readonly List<(string by, string card, TerrainType type, List<Vector2Int> squares)> Placements =
        new List<(string, string, TerrainType, List<Vector2Int>)>();
    public readonly Dictionary<PlayerManager, int> TurnOrderRolls = new Dictionary<PlayerManager, int>();
    public PlayerManager FirstPlayer { get; private set; }
    public bool HeroesOnRowZeroEdge { get; private set; } = true;
    public string StartingPosition { get; private set; } = "";

    // ------------------------------------------------------------------ inputs

    GameManager gm;
    ScenarioConfig scenario;
    TileManager tiles;
    GameBox box;
    BalanceConfig balance;
    float pause;
    List<PlayerManager> seats = new List<PlayerManager>();   // the players in the game, clockwise
    List<GameBox.EnvironmentCard> environmentDeck;
    Dictionary<TerrainType, int> piecesLeft;
    bool showPanel = true;

    bool ByRuleSheet => scenario.ruleSheetSetup;
    bool IsPlaytestReproduction => scenario.leadDial == "Playtest reproduction";
    BoardDefinition Board => tiles.Board;

    public IEnumerator Run(GameManager gm, ScenarioConfig scenario, int seed, float pauseBetweenSteps)
    {
        this.gm = gm;
        this.scenario = scenario;
        tiles = gm.tileManager;
        box = GameBox.Current;
        balance = BalanceConfig.Current;
        pause = pauseBetweenSteps;
        foreach (string p in box.Validate()) Debug.LogWarning("GameBox: " + p);
        if (seed != 0) UnityEngine.Random.InitState(seed);
        Note($"Setup of {scenario.displayName}" + (seed != 0 ? $" (seed {seed})" : "") +
             (ByRuleSheet ? ", by the rule sheet." : ", with the pieces and start squares from its setup card."));

        yield return Do("0", "Open the box and seat the players", Step0_OpenTheBoxAndSeatThePlayers);

        yield return Do("1.1", "Each player shuffles their deck and takes their character card", Step1_1_ShuffleDeckAndTakeCharacterCard);
        yield return Do("1.2", "Heroes draw 4 cards, keep 2, shuffle 2 back", Step1_2_HeroesDrawFourKeepTwo);
        yield return Do("1.3", "Villain takes the Must Have card, shuffles, draws 3", Step1_3_VillainTakesMustHaveThenDrawsThree);

        yield return Do("2.1", "Lay out the board and its start zones", Step2_1_LayOutTheBoard);
        yield return Do("2.2", "One player rolls 1d6 for environment pieces", Step2_2_RollD6ForEnvironmentPieces);
        yield return Do("2.3", "Every player rolls 1d20: highest places first", Step2_3_RollD20ForWhoPlacesFirst);
        yield return Do("2.4", "Draw environment cards and place the pieces", Step2_4_DrawCardsAndPlacePieces);
        yield return Do("2.5", "Environment pieces block movement and attacks", Step2_5_PiecesBlockMovementAndAttacks);

        yield return Do("3.1", "Heroes choose a starting edge", Step3_1_HeroesChooseAStartingEdge);
        yield return Do("3.2", "Each player places their figure in their start zone", Step3_2_PlaceFiguresInStartZones);
        yield return Do("3.3", "Set HP and points to the character card maximum", Step3_3_SetHpAndPointsToMaximum);

        yield return Do("4", "Roll for turn order", Step4_RollForTurnOrder);

        StartingPosition = DescribeStartingPosition();
        Debug.Log(StartingPosition);
#if UNITY_EDITOR
        try { System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath, "..", "Logs", "Build9_LastSetup.txt"), StartingPosition); }
        catch (Exception e) { Debug.LogWarning("Could not write Logs/Build9_LastSetup.txt: " + e.Message); }
#endif
        CurrentStep = "";
        Done = true;
    }

    IEnumerator Do(string number, string title, Action step)
    {
        CurrentStep = $"Step {number}. {title}";
        GameLog.Action($"<b>Setup step {number}</b>: {title}");
        Record.Add($"Step {number}. {title}");
        step();
        StepsDone.Add(CurrentStep);
        if (pause > 0f) yield return new WaitForSeconds(pause);
        else yield return null;
    }

    void Note(string line)
    {
        Record.Add("   " + line);
        GameLog.Action("   " + line);
    }

    // ================================================================== before step 1

    // Not a numbered step on the rule sheet, but the first thing a player does: open the box, take out the figures
    // and cards the scenario uses, and sit down. Characters are assigned here: each figure the scenario lists is a
    // player, seated clockwise in the order on the GameBox asset. A figure the scenario does not use stays in the box.
    void Step0_OpenTheBoxAndSeatThePlayers()
    {
        if (gm.gameUIManager != null) gm.gameUIManager.SetScenario(scenario);
        HelpDownedAllyButton.Ensure(gm);
        StealCard.ClearAll();

        foreach (PlayerManager player in new List<PlayerManager>(gm.players))
        {
            if (scenario.StartFor(player.Role) != null) continue;
            Note($"{player.name} is not in {scenario.displayName}: the figure stays in the box.");
            gm.players.Remove(player);
            player.gameObject.SetActive(false);
        }

        seats = new List<PlayerManager>(gm.players);
        seats.Sort((a, b) => box.SeatOf(a.Role).CompareTo(box.SeatOf(b.Role)));
        for (int i = 0; i < seats.Count; i++) Note($"Seat {i + 1}: {seats[i].name} ({seats[i].Role})");

        int minionsOut = scenario.minionFiguresAvailable > 0 ? Mathf.Min(scenario.minionFiguresAvailable, box.minionFigures) : box.minionFigures;
        if (MinionManager.instance != null) MinionManager.instance.FiguresAvailable = minionsOut;
        Note($"{minionsOut} of the {box.minionFigures} minion figures go next to the Villain.");
    }

    // ================================================================== Step 1. Draw opening hands

    // 1.1 "Each player shuffles their character's deck and grabs their character card."
    // The character card is the row for that character on the BalanceConfig asset; taking it puts its numbers on the figure.
    void Step1_1_ShuffleDeckAndTakeCharacterCard()
    {
        foreach (PlayerManager p in seats)
        {
            GameManager.ApplyCharacterCard(p.Role, p.playerData);
            p.SetActionsPerTurn(balance.For(p.Role).actionsPerTurn);
            if (p.team == Team.HERO && !p.isMinion) HelpDownedAllyButton.GiveTo(p);   // R-29: every Hero can Help

            CardInventory inv = p.Inventory;
            if (inv == null) { Debug.LogWarning($"{p.name} has no CardInventory."); continue; }
            inv.GatherDeck(scenario);
            inv.ShuffleDeck();
            BalanceConfig.CharacterNumbers c = balance.For(p.Role);
            Note($"{p.name} shuffles {inv.deck.Count} cards and takes the {p.Role} card: HP {c.hp}, Defense {c.defense}, " +
                 $"Attack +{c.attackBonus}, Move {c.movement}, Points {c.maxPoints}, Actions {c.actionsPerTurn}.");
        }
    }

    // 1.2 "Heroes draw 4 cards, keep 2, and shuffle the other 2 back into their deck."
    // Judgement -> rule: the player picks which 2 to keep; the code keeps the cheapest (CardInventory.KeepAndShuffleBack).
    // A scenario's start pad may change the numbers (Build 5: pads B-D keep more), so they come from the CharacterStart.
    void Step1_2_HeroesDrawFourKeepTwo()
    {
        foreach (PlayerManager p in seats)
        {
            if (p.Role == CharacterRole.Villain || p.Inventory == null) continue;
            CharacterStart start = scenario.StartFor(p.Role);
            if (gm.WholeDeckInHand) { p.Inventory.TakeWholeDeck(); Note($"{p.name} takes the whole deck (Whole Deck In Hand is on)."); continue; }

            List<ActionCard> seen = p.Inventory.DrawFromDeck(start.Draw(false));
            List<ActionCard> kept = p.Inventory.KeepAndShuffleBack(seen, start.Keep(false));
            Note($"{p.name} draws {Names(seen)}; keeps {Names(kept)}; shuffles {seen.Count - kept.Count} back ({p.Inventory.deck.Count} in deck).");
        }
    }

    // 1.3 "The Villain takes the Must Have card out of their deck first, shuffles, then draws 3 more. The Villain starts with 4 cards."
    void Step1_3_VillainTakesMustHaveThenDrawsThree()
    {
        foreach (PlayerManager p in seats)
        {
            if (p.Role != CharacterRole.Villain || p.Inventory == null) continue;
            CharacterStart start = scenario.StartFor(p.Role);
            List<ActionCard> mustHave = p.Inventory.TakeOut(scenario.villainMustHave);
            p.Inventory.ShuffleDeck();
            if (gm.WholeDeckInHand) { p.Inventory.TakeWholeDeck(); Note($"{p.name} takes the whole deck (Whole Deck In Hand is on)."); continue; }

            List<ActionCard> drawn = p.Inventory.DrawFromDeck(start.Draw(true));
            p.Inventory.KeepAndShuffleBack(drawn, start.Keep(true));
            Note($"{p.name} takes out {Names(mustHave)}, shuffles, draws {Names(drawn)}: {p.Inventory.cards.Count} cards in hand.");
        }
    }

    // ================================================================== Step 2. Build the board

    // 2.1 "Lay out the board. The two short edges are the starting edges: the first 2 rows at each end are the start zones."
    void Step2_1_LayOutTheBoard()
    {
        tiles.InitializeBoard(scenario, placeTiles: false);
        Physics.SyncTransforms();
        Note($"{Board.displayName}: {Board.columns} x {Board.rows} squares. Start zones: rows 0-{Board.startZoneRows - 1} " +
             $"and {Board.rows - Board.startZoneRows}-{Board.rows - 1} (the two short edges).");
    }

    // 2.2 "One player rolls 1d6. The result is how many environment pieces go on the board."
    void Step2_2_RollD6ForEnvironmentPieces()
    {
        if (!ByRuleSheet)
        {
            Note($"The {scenario.displayName} setup card fixes the pieces ({scenario.tiles.Count} squares): no roll.");
            return;
        }
        PiecesRolled = Roll(balance.environmentPieceDie);
        Note($"{seats[0].name} rolls 1d{balance.environmentPieceDie}: {PiecesRolled} environment piece(s).");
    }

    int placerSeat;

    // 2.3 "Every player rolls 1d20. The highest roll places the first piece; players then take turns placing pieces clockwise. Reroll ties."
    void Step2_3_RollD20ForWhoPlacesFirst()
    {
        if (!ByRuleSheet) { Note("The setup card places the pieces: no roll."); return; }
        PlayerManager first = RollOff("places first", null);
        placerSeat = seats.IndexOf(first);
    }

    // 2.4 "To place a piece, draw the top environment card and put the matching piece on any empty squares":
    //   - no piece in a start zone;
    //   - after every placement there is still a path of open squares (up, down, left, right) from one start zone to the other;
    //   - a river: the next player places a bridge on a square of that river (does not count toward the roll).
    //     If no bridge can keep a path open, move the river.
    // Judgement -> rule: the player chooses where; the code tries the legal squares in a random order and takes the
    // first one that keeps the path open. A piece that covers several squares (the river) lies along one row.
    void Step2_4_DrawCardsAndPlacePieces()
    {
        if (!ByRuleSheet)
        {
            foreach (TilePlacement t in scenario.tiles) tiles.PlacePiece(t.type, t.square);
            Physics.SyncTransforms();
            Note($"Laid out the setup card's {scenario.tiles.Count} tile(s).");
            return;
        }

        environmentDeck = new List<GameBox.EnvironmentCard>(box.environmentDeck);
        Shuffle(environmentDeck);
        piecesLeft = new Dictionary<TerrainType, int>();
        foreach (GameBox.PieceStock s in box.pieces) piecesLeft[s.terrain] = s.count;
        Note($"Shuffle the {environmentDeck.Count} environment cards.");

        for (int placed = 0; placed < PiecesRolled; placed++)
        {
            PlayerManager placer = seats[placerSeat % seats.Count];
            placerSeat++;

            if (!DrawPlaceableCard(out GameBox.EnvironmentCard card))
            {
                Note("No environment card left whose piece is still in the box: stop placing.");
                break;
            }

            if (card.piece == TerrainType.River) PlaceRiverAndBridge(placer, card);
            else if (!TryPlace(placer, card.cardName, card.piece, out _))
                Note($"{placer.name} draws {card.cardName}, but no empty square keeps a path open: the piece goes back in the box.");
        }
        Physics.SyncTransforms();
    }

    bool DrawPlaceableCard(out GameBox.EnvironmentCard card)
    {
        while (environmentDeck.Count > 0)
        {
            card = environmentDeck[0];
            environmentDeck.RemoveAt(0);
            if (piecesLeft.TryGetValue(card.piece, out int left) && left > 0) return true;
            Note($"{card.cardName}: every {box.Stock(card.piece).tableName} is already on the board, draw again.");
        }
        card = default;
        return false;
    }

    void PlaceRiverAndBridge(PlayerManager placer, GameBox.EnvironmentCard card)
    {
        PlayerManager bridger = seats[placerSeat % seats.Count];   // "the next player"
        GameBox.PieceStock river = box.Stock(TerrainType.River);
        bool bridgeInBox = piecesLeft.TryGetValue(TerrainType.Bridge, out int bridges) && bridges > 0;

        foreach (List<Vector2Int> squares in Candidates(river.squares))
        {
            foreach (Vector2Int sq in squares) tiles.PlacePiece(TerrainType.River, sq);
            Vector2Int? bridgeAt = bridgeInBox ? FindBridgeSquare(squares) : null;
            if (bridgeAt == null && !tiles.StartZonesConnected())
            {
                foreach (Vector2Int sq in squares) tiles.RemovePiece(sq);   // "If no bridge can keep a path open, move the river."
                continue;
            }

            Placed(placer, card.cardName, TerrainType.River, squares);
            if (bridgeAt != null)
            {
                Vector2Int b = bridgeAt.Value;
                tiles.PlacePiece(TerrainType.Bridge, b);
                piecesLeft[TerrainType.Bridge]--;
                placerSeat++;   // the bridge used the next player's turn at the table
                Placements.Add((bridger.name, "(bridge for the river)", TerrainType.Bridge, new List<Vector2Int> { b }));
                Note($"{bridger.name} places a bridge on the river at {Sq(b)} (does not count toward the roll).");
            }
            return;
        }
        Note($"{placer.name} draws {card.cardName}, but there is nowhere a river can go: it goes back in the box.");
    }

    // Judgement -> rule: the next player picks the bridge square; the code tries the river's squares in a random
    // order and takes the first one that leaves a path between the start zones. null = no square does.
    Vector2Int? FindBridgeSquare(List<Vector2Int> riverSquares)
    {
        List<Vector2Int> order = new List<Vector2Int>(riverSquares);
        Shuffle(order);
        foreach (Vector2Int sq in order)
        {
            tiles.PlacePiece(TerrainType.Bridge, sq);
            bool open = tiles.StartZonesConnected();
            tiles.PlacePiece(TerrainType.River, sq);
            if (open) return sq;
        }
        return null;
    }

    bool TryPlace(PlayerManager placer, string cardName, TerrainType type, out List<Vector2Int> at)
    {
        foreach (List<Vector2Int> squares in Candidates(box.Stock(type).squares))
        {
            foreach (Vector2Int sq in squares) tiles.PlacePiece(type, sq);
            if (tiles.StartZonesConnected())
            {
                Placed(placer, cardName, type, squares);
                at = squares;
                return true;
            }
            foreach (Vector2Int sq in squares) tiles.RemovePiece(sq);
        }
        at = null;
        return false;
    }

    void Placed(PlayerManager placer, string cardName, TerrainType type, List<Vector2Int> squares)
    {
        piecesLeft[type]--;
        Placements.Add((placer.name, cardName, type, squares));
        Note($"{placer.name} draws {cardName} and places a {box.Stock(type).tableName} on {string.Join(" ", squares.ConvertAll(Sq))}.");
    }

    // Every way a piece of `length` squares fits along one row on empty squares outside both start zones, in random order.
    List<List<Vector2Int>> Candidates(int length)
    {
        var list = new List<List<Vector2Int>>();
        length = Mathf.Max(1, length);
        for (int row = 0; row < Board.rows; row++)
            for (int col = 0; col + length <= Board.columns; col++)
            {
                var squares = new List<Vector2Int>();
                bool ok = true;
                for (int k = 0; k < length && ok; k++)
                {
                    Vector2Int sq = new Vector2Int(col + k, row);
                    Space s = tiles.GetSpace(sq);
                    ok = s != null && !Board.InStartZone(sq) && s.Terrain == TerrainType.Open && !s.CharacterExistsInSpace();
                    squares.Add(sq);
                }
                if (ok) list.Add(squares);
            }
        Shuffle(list);
        return list;
    }

    // 2.5 "Environment pieces block movement and block attacks that would pass through them."
    // This is a rule, not an action: TerrainRules (ScenarioTypes.cs) makes every piece block both. Checked here.
    void Step2_5_PiecesBlockMovementAndAttacks()
    {
        int blocking = 0, bridges = 0;
        for (int c = 0; c < Board.columns; c++)
            for (int r = 0; r < Board.rows; r++)
            {
                Space s = tiles.GetSpace(new Vector2Int(c, r));
                if (s.Terrain == TerrainType.Bridge) bridges++;
                else if (s.Terrain != TerrainType.Open && s.IsBlocked() && s.BlocksAttacks()) blocking++;
            }
        Note($"{blocking} square(s) block movement and attacks; {bridges} bridge(s) are open ground. " +
             $"{tiles.OpenSquares} open squares; a path joins the start zones: {(tiles.StartZonesConnected() ? "yes" : "NO")}.");
    }

    // ================================================================== Step 3. Place the figures

    // 3.1 "The heroes choose a starting edge; the Villain takes the other one."
    // Judgement -> rule: the board is the same at both ends (step 2.4 keeps pieces out of both start zones), so the
    // choice changes nothing but where the figures stand. The code always gives the heroes the row-0 edge, which is the
    // edge every Build 5 setup card already names as the heroes' edge.
    void Step3_1_HeroesChooseAStartingEdge()
    {
        HeroesOnRowZeroEdge = true;
        Note($"The heroes take the row-0 edge (rows 0-{Board.startZoneRows - 1}); the Villain takes the far edge " +
             $"(rows {Board.rows - Board.startZoneRows}-{Board.rows - 1}).");
    }

    // 3.2 "Each player places their figure on any square in their start zone."
    // Judgement -> rule: heroes stand on the front row of their zone (the row nearer the middle), spread evenly
    // across it in seat order; the Villain stands on the front row of its zone, in the middle column.
    // A Build 5 setup card names each figure's start pad instead, and its starting minions.
    void Step3_2_PlaceFiguresInStartZones()
    {
        int heroes = seats.FindAll(p => p.team == Team.HERO).Count, heroIndex = 0;
        foreach (PlayerManager p in seats)
        {
            Vector2Int sq;
            if (!ByRuleSheet) sq = scenario.StartFor(p.Role).square;
            else if (p.team == Team.HERO)
                sq = FreeSquareInRow(Board.startZoneRows - 1, Mathf.RoundToInt((heroIndex++ + 1) * Board.columns / (float)(heroes + 1)) - 1);
            else
                sq = FreeSquareInRow(Board.rows - Board.startZoneRows, Board.columns / 2);

            Space space = tiles.GetSpace(sq);
            if (space == null || space.IsBlocked() || space.CharacterExistsInSpace())
            {
                Debug.LogError($"{scenario.displayName}: {p.Role} cannot start at {sq}.");
                continue;
            }
            p.PlaceCharacter(space);
            string pad = ByRuleSheet ? "" : $" (pad {scenario.StartFor(p.Role).padLabel})";
            Note($"{p.name} stands on {Sq(sq)}{pad}.");
        }

        if (!ByRuleSheet && MinionManager.instance != null)
            foreach (Vector2Int m in scenario.startingMinions)
                MinionManager.instance.Spawn(tiles.GetSpace(m));
    }

    Vector2Int FreeSquareInRow(int row, int column)
    {
        for (int d = 0; d < Board.columns; d++)
            foreach (int c in new[] { column + d, column - d })
            {
                Space s = tiles.GetSpace(new Vector2Int(c, row));
                if (s != null && !s.IsBlocked() && !s.CharacterExistsInSpace()) return new Vector2Int(c, row);
            }
        return new Vector2Int(column, row);
    }

    // 3.3 "Set every character's HP and points to the maximum on their character card."
    // A playtest reproduction (Build 7) may start a figure lower; the scenario asset says so.
    void Step3_3_SetHpAndPointsToMaximum()
    {
        foreach (PlayerManager p in seats)
        {
            CharacterStart start = scenario.StartFor(p.Role);
            PlayerData d = p.playerData;
            d.hitPoints = d.maxHitPoints;
            d.actionPoints = start.startingPoints < 0 ? d.maxActionPoints : Mathf.Min(start.startingPoints, d.maxActionPoints);
            if (start.movementOverride >= 0) d.movement = start.movementOverride;
            if (start.startingHp >= 0) d.hitPoints = Mathf.Min(start.startingHp, d.maxHitPoints);
            RuleRefusals.Show(Convergence.Rules.Rulings.TrackerStart(p.name, d.hitPoints, d.maxHitPoints,
                d.actionPoints, start.startingPoints < 0 ? d.maxActionPoints : d.actionPoints));
            Note($"{p.name}: HP {d.hitPoints}/{d.maxHitPoints}, points {d.actionPoints}/{d.maxActionPoints}" +
                 (start.startingHp >= 0 ? " (playtest reproduction)" : "") + ".");
        }
    }

    // ================================================================== Step 4. Roll for turn order

    // "Every player rolls 1d20. The highest roll goes first, and play goes clockwise around the table from that player. Reroll ties."
    // GameManager plays its `players` list in order, so the list becomes the seats, starting at the winner.
    // Minions are not players: they act inside the Villain's turn.
    void Step4_RollForTurnOrder()
    {
        if (IsPlaytestReproduction)
        {
            FirstPlayer = gm.players[0];
            Note("Playtest reproduction: the turn order is the one the reproduction was written with (no roll).");
            return;
        }
        FirstPlayer = RollOff("goes first", TurnOrderRolls);
        int first = seats.IndexOf(FirstPlayer);
        gm.players.Clear();
        for (int i = 0; i < seats.Count; i++) gm.players.Add(seats[(first + i) % seats.Count]);
        Note("Turn order, clockwise: " + string.Join(" -> ", gm.players.ConvertAll(p => p.name)) + ". Minions act inside the Villain's turn.");
    }

    // ================================================================== dice and helpers

    // Every seated player rolls a d20; the highest wins; tied highest players roll again.
    PlayerManager RollOff(string what, Dictionary<PlayerManager, int> keep)
    {
        List<PlayerManager> rolling = new List<PlayerManager>(seats);
        while (true)
        {
            var rolls = new Dictionary<PlayerManager, int>();
            foreach (PlayerManager p in rolling) rolls[p] = Roll(balance.d20Sides);
            if (keep != null) foreach (var kv in rolls) keep[kv.Key] = kv.Value;
            int top = int.MinValue;
            foreach (int r in rolls.Values) top = Mathf.Max(top, r);
            Note("d20: " + string.Join(", ", rolling.ConvertAll(p => $"{p.name} {rolls[p]}")));
            rolling = rolling.FindAll(p => rolls[p] == top);
            if (rolling.Count == 1)
            {
                Note($"{rolling[0].name} rolled highest ({top}) and {what}.");
                return rolling[0];
            }
            Note($"Tie at {top} between {string.Join(" and ", rolling.ConvertAll(p => p.name))}: reroll.");
        }
    }

    static int Roll(int sides) => UnityEngine.Random.Range(1, sides + 1);

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    static string Names(List<ActionCard> cards) =>
        cards.Count == 0 ? "nothing" : string.Join(", ", cards.ConvertAll(c => c.DisplayName));

    static string Sq(Vector2Int s) => $"({s.x},{s.y})";

    // What the parity check compares with the table: one line per thing a player could see on the table.
    string DescribeStartingPosition()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Starting position: {scenario.displayName}");
        sb.AppendLine($"Board {Board.columns} x {Board.rows}, start zones rows 0-{Board.startZoneRows - 1} (heroes) and {Board.rows - Board.startZoneRows}-{Board.rows - 1} (Villain)");
        if (ByRuleSheet) sb.AppendLine($"Environment pieces rolled: {PiecesRolled}");
        foreach (var pl in Placements)
            sb.AppendLine($"  {box.Stock(pl.type).tableName,-14} {string.Join(" ", pl.squares.ConvertAll(Sq)),-32} placed by {pl.by} ({pl.card})");
        if (!ByRuleSheet)
            foreach (TilePlacement t in scenario.tiles) sb.AppendLine($"  {t.type,-14} {Sq(t.square)} (setup card)");
        foreach (PlayerManager p in gm.players)
            sb.AppendLine($"  {p.name,-16} {Sq(p.currSpace != null ? p.currSpace.Square : new Vector2Int(-1, -1)),-8} " +
                          $"HP {p.playerData.hitPoints}/{p.playerData.maxHitPoints}  points {p.playerData.actionPoints}/{p.playerData.maxActionPoints}  " +
                          $"hand ({p.Inventory?.cards.Count}): {p.Inventory?.HandText()}  deck {p.Inventory?.deck.Count}");
        sb.AppendLine($"First player: {FirstPlayer?.name}. Order: {string.Join(" -> ", gm.players.ConvertAll(p => p.name))}");
        return sb.ToString();
    }

    // ================================================================== on-screen step list (for the video)

    void OnGUI()
    {
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.F2) showPanel = !showPanel;
        if (!showPanel)
        {
            if (GUI.Button(new Rect(10, 10, 130, 24), "Setup steps (F2)")) showPanel = true;
            return;
        }

        float w = 470, h = 26 + 19 * (StepsDone.Count + (Done ? 1 : 2));
        GUI.Box(new Rect(10, 10, w, h), Done ? "Setup complete (F2 hides this)" : "Setting up: the rule sheet's steps");
        float y = 32;
        foreach (string s in StepsDone) { GUI.Label(new Rect(20, y, w - 20, 20), "✓ " + s); y += 19; }
        if (!Done && CurrentStep != "") { GUI.Label(new Rect(20, y, w - 20, 20), "▶ " + CurrentStep); y += 19; }
        if (Done) GUI.Label(new Rect(20, y, w - 20, 20), $"First player: {FirstPlayer?.name}");
        if (GUI.Button(new Rect(w - 60, 12, 54, 18), "Hide")) showPanel = false;
    }
}
