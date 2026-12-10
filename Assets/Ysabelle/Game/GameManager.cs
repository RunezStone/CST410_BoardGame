using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public TileManager tileManager;
    public GameUIManager gameUIManager;

    [Header("Players")]
    public List<PlayerManager> players = new List<PlayerManager>();

    [Header("Scenario (Build 5)")]
    [Tooltip("Only used when GamePlay is played directly in the editor. Normally the Scenario Select screen picks it. " +
             "Empty = the first scenario in teaching order.")]
    [SerializeField] ScenarioConfig editorTestScenario;

    [Header("Hand")]
    [Tooltip("On: every character starts holding its whole deck (minus cards the scenario removes), and the " +
             "hand limit is not applied. Off: the table rule from GDD 4.4 and the player aid, draw 4 keep 2 " +
             "(Villain: Summon + draw 3), +1 card each round, hand limit 5.")]
    [SerializeField] bool wholeDeckInHand = true;
    public bool WholeDeckInHand => wholeDeckInHand;

    [Header("Startup")]
    [Tooltip("Extra pause after everything has loaded, before the first turn starts")]
    [SerializeField] float startDelay = 0.5f;   // not balance: a loading pause before turn one

    private PlayerManager currentPlayer;
    private bool gameReady = false;
    private ScenarioConfig scenario;
    private int round = 1;
    private bool timeUp = false;
    private bool gameOver = false;
    private int turnsStarted = 0;

    public bool GameReady => gameReady;
    public ScenarioConfig Scenario => scenario;
    public int Round => round;
    // Build 7 (R-07): over the moment a win condition is met, even in the middle of a turn, not only at the Check.
    public bool IsOver => gameOver || (gameReady && IsGameOver());
    public PlayerManager CurrentPlayer => currentPlayer;
    public int TurnsStarted => turnsStarted;
    public string ResultText { get; private set; } = "";

    // Start can be a coroutine: Unity runs it over several frames.
    IEnumerator Start()
    {
        // Hide every player's UI so nothing is clickable while loading
        foreach (var player in players) player.HidePlayerUI();

        // 1. Which scenario? (chosen on the select screen, or the editor test one)
        scenario = ScenarioSession.Selected != null ? ScenarioSession.Selected
                 : editorTestScenario != null ? editorTestScenario
                 : ScenarioSession.SelectedOrDefault();
        if (scenario == null)
        {
            Debug.LogError("GameManager: no ScenarioConfig found in Resources/Scenarios.");
            yield break;
        }
        foreach (string problem in scenario.Validate())
            Debug.LogWarning($"Scenario '{scenario.displayName}': {problem}");

        // 2. Build the board and place the pieces, all from the scenario asset
        tileManager.InitializeBoard(scenario);
        SetUpFigures();

        // 3. Tell physics about the new tiles right away, so mouse raycasts can hit them
        Physics.SyncTransforms();

        // 4. Let every other script finish its own Start(), then one physics step
        yield return null;
        yield return new WaitForFixedUpdate();

        // Minions placed by the scenario (if any) need MinionManager awake, so they come after the first frame
        SetUpStartingMinions();
        LogSetup();

        // 5. Short breather so the first click isn't swallowed by the scene loading
        if (startDelay > 0f) yield return new WaitForSeconds(startDelay);

        gameReady = true;
        StartCoroutine(GameLoop());
    }

    // Every figure goes to the square its scenario start names, with the points and opening hand it lists.
    void SetUpFigures()
    {
        if (gameUIManager != null) gameUIManager.SetScenario(scenario);
        HelpDownedAllyButton.Ensure(this);

        foreach (PlayerManager player in new List<PlayerManager>(players))
        {
            CharacterStart start = scenario.StartFor(player.Role);
            if (start == null)
            {
                // Player-count dial: a figure the scenario doesn't use sits this game out.
                GameLog.Action($"{player.name} is not in {scenario.displayName}.");
                players.Remove(player);
                player.gameObject.SetActive(false);
                continue;
            }

            Space space = tileManager.GetSpace(start.square);
            if (space == null || space.IsBlocked() || space.CharacterExistsInSpace())
            {
                Debug.LogError($"{scenario.displayName}: {player.Role} cannot start at {start.square}.");
                continue;
            }
            player.PlaceCharacter(space);

            PlayerData data = player.playerData;
            ApplyCharacterCard(player.Role, data);                       // Build 7, R-02
            player.SetActionsPerTurn(BalanceConfig.Current.For(player.Role).actionsPerTurn);   // Build 8
            data.actionPoints = start.startingPoints < 0 ? data.maxActionPoints
                              : Mathf.Min(start.startingPoints, data.maxActionPoints);
            if (start.movementOverride >= 0) data.movement = start.movementOverride;
            if (start.startingHp >= 0) { data.hitPoints = Mathf.Min(start.startingHp, data.maxHitPoints); GameLog.Action($"{player.name} starts at {data.hitPoints} HP (playtest reproduction)."); }
            else RuleRefusals.Show(Convergence.Rules.Rulings.TrackerStart(player.name, data.hitPoints, data.maxHitPoints,
                     data.actionPoints, start.startingPoints < 0 ? data.maxActionPoints : data.actionPoints));

            if (player.team == Team.HERO && !player.isMinion) HelpDownedAllyButton.GiveTo(player);   // Build 7: R-29
            CardInventory inventory = player.Inventory;
            if (inventory != null) inventory.SetUpOpeningHand(scenario, start, player.Role == CharacterRole.Villain, wholeDeckInHand);
            else Debug.LogWarning($"{player.name} has no CardInventory; opening hand skipped.");
        }

        if (MinionManager.instance != null)
            MinionManager.instance.FiguresAvailable = scenario.minionFiguresAvailable;

        // Collectables (obstacle course): placed from the scenario, picked up by a hero ending a move on them.
        if (scenario.collectables.Count > 0)
        {
            collectables = gameObject.AddComponent<CollectableManager>();
            collectables.SetUp(scenario, tileManager, players);
            // Picking up the last one ends the game at once, without waiting for End Turn.
            if (scenario.victoryCondition == VictoryCondition.CollectAll)
                collectables.OnAllCollected += OnEndTurnPressed;
        }
    }

    // Build 7 (R-02): every tracker starts at the numbers printed on the character card (rulesheet section 2).
    // Before Build 7 the scene's PlayerData held older numbers (20 HP for everyone, 6 points for the Wizard and Cleric).
    // Brain and Athletics are not printed on the rulesheet yet, so they keep the scene values.
    public static void ApplyCharacterCard(CharacterRole role, PlayerData data)
    {
        if (role == CharacterRole.None) return;
        var s = Convergence.Rules.Rulesheet.For(ToRulesRole(role));
        data.maxHitPoints = data.hitPoints = s.hp;
        data.defense = s.defense;
        data.attackBonus = s.attackBonus;
        data.magicBonus = s.attackBonus;          // "Spell Bonus; it is the same number"
        data.constitution = s.constitution;
        data.movement = s.movement;
        data.maxActionPoints = data.actionPoints = s.maxPoints;
    }

    public static Convergence.Rules.Role ToRulesRole(CharacterRole r) =>
        r == CharacterRole.Fighter ? Convergence.Rules.Role.Fighter : r == CharacterRole.Monk ? Convergence.Rules.Role.Monk
      : r == CharacterRole.Cleric ? Convergence.Rules.Role.Cleric : r == CharacterRole.Wizard ? Convergence.Rules.Role.Wizard
      : Convergence.Rules.Role.Villain;

    private CollectableManager collectables;
    public CollectableManager Collectables => collectables;
    bool AllCollected() => collectables != null && collectables.AllCollected;

    void SetUpStartingMinions()
    {
        if (MinionManager.instance == null) return;
        foreach (Vector2Int sq in scenario.startingMinions)
            MinionManager.instance.Spawn(tileManager.GetSpace(sq));
    }

    void LogSetup()
    {
        GameLog.Action($"Scenario: {scenario.displayName} ({scenario.experience}). {scenario.fourWords}");
        GameLog.Action($"Board: {tileManager.Columns}x{tileManager.Rows} = {tileManager.Columns * tileManager.Rows} spaces, " +
                       $"{scenario.tiles.Count} tiles, {tileManager.OpenSquares} open, {tileManager.AdjacencyEdges} links. " +
                       $"Win: {scenario.VictoryText()}. Limit: {scenario.RoundLimitText()}.");
        foreach (PlayerManager p in players)
        {
            CharacterStart s = scenario.StartFor(p.Role);
            string hand = p.Inventory != null ? p.Inventory.HandText() : "-";
            Debug.Log($"[Setup] {p.name} pad {s.padLabel} at ({s.square.x},{s.square.y}), " +
                      $"HP {p.playerData.hitPoints}, pts {p.playerData.actionPoints}/{p.playerData.maxActionPoints}, hand: {hand}");
        }
    }

    IEnumerator GameLoop()
    {
        round = 1;
        while (true)
        {
            if (gameUIManager != null) gameUIManager.SetRound(round, scenario.roundLimit);
            GameLog.Action($"Round {round}" + (scenario.roundLimit > 0 ? $" of {scenario.roundLimit}" : ""));

            foreach (var player in players)
            {
                // Downed heroes still get their turn: PlayerTurn starts it with a self-revive roll.
                // Anyone else at 0 HP (shouldn't happen: the Villain ends the game) is skipped.
                if (player.playerData.IsDead && !ReviveCard.CanBeRevived(player)) continue;

                currentPlayer = player;
                turnsStarted++;
                gameUIManager.ChangePlayerTurnDisplay(player.gameObject.name);

                // Waits here until this player presses End Turn (PlayerTurn shows/hides its own UI)
                StealCard.StartOfTurn(player);    // Build 9, R-28: a stolen card is playable from the thief's next turn
                yield return StartCoroutine(player.PlayerTurn());
                StealCard.EndOfTurn(player);      // ... for stolenCardTurns turns, then it goes back

                if (IsGameOver()) break;

                // Minions act as part of the Villain's turn, right after the Villain ends it.
                // They aren't in `players`, so a minion dying never ends the game.
                if (player.team == Team.VILLAIN && !player.isMinion && MinionManager.instance != null)
                {
                    yield return StartCoroutine(MinionManager.instance.RunMinionTurns(minion =>
                    {
                        currentPlayer = minion;   // so the shared End Turn button ends the minion's turn
                        gameUIManager.ChangePlayerTurnDisplay(minion.gameObject.name);
                    }, IsGameOver));

                    if (IsGameOver()) break;
                }
            }

            if (IsGameOver()) break;

            // Scenario time limit: the Check after the last turn of the last round (GDD 4.5).
            if (scenario.roundLimit > 0 && round >= scenario.roundLimit)
            {
                timeUp = true;
                break;
            }

            EndOfRound();
            round++;
        }

        currentPlayer = null;
        gameOver = true;
        ResultText = HeroesWin() ? "The Heroes win!" : "The Villain wins!";
        string why = AllCollected() && scenario.victoryCondition == VictoryCondition.CollectAll
                   ? $"all {scenario.collectables.Count} collectables found"
                   : VillainDefeated() ?(HeroesWin() ? "the Villain is at 0 HP" : "the Villain fell while a hero was downed")
                   : AllHeroesDown() ? "all four heroes are down"
                   : timeUp ? $"round {scenario.roundLimit} ended with the Villain standing" : "";
        GameLog.Action($"Game over: {ResultText} ({why})");
        if (gameUIManager != null) gameUIManager.ShowGameOver(ResultText);
    }

    // GDD 4.4: if you were the last player in the round, every player regains points and draws.
    // Build 8 (change B8-2, table: "at the end of every round you get another action point"): the numbers are on the
    // BalanceConfig asset: actionPointsPerRound, roundPointsOverMax (can it go past the card maximum?), cardsPerRound, handLimit.
    void EndOfRound()
    {
        BalanceConfig b = BalanceConfig.Current;
        foreach (PlayerManager p in players)
        {
            if (p.isMinion) continue;
            PlayerData d = p.playerData;
            int before = d.actionPoints;
            d.actionPoints = b.PointsAfterRound(d.actionPoints, d.maxActionPoints);
            if (d.actionPoints != before) GameLog.Action($"  {p.name}: {before} -> {d.actionPoints} action points.");
            if (p.Inventory != null) p.Inventory.Draw(b.cardsPerRound, wholeDeckInHand ? 0 : b.handLimit);
        }
        GameLog.Action($"End of round {round}: everyone regains {b.actionPointsPerRound} action point(s) " +
                       $"(up to the card maximum{(b.roundPointsOverMax > 0 ? $" + {b.roundPointsOverMax}" : "")}) and draws {b.cardsPerRound} card(s).");
    }

    // Build 7 (R-07): the moment a win condition is met, the turn in progress ends; the loop then declares the result.
    void Update()
    {
        if (gameReady && !gameOver && currentPlayer != null && currentPlayer.IsTurn && IsGameOver())
            currentPlayer.EndTurn();
    }

    // Hook a shared End Turn button's OnClick to this
    public void OnEndTurnPressed()
    {
        if (currentPlayer != null)
            currentPlayer.EndTurn();
    }

    // The end trigger (GDD 4.5): Villain at 0 HP, all heroes down at once, or (checked in the loop) the round limit.
    // NoHeroDowned scenarios also end the moment the Villain falls; HeroesWin() decides who that favours.
    bool IsGameOver() => VillainDefeated() || AllHeroesDown()
                      || (scenario.victoryCondition == VictoryCondition.CollectAll && AllCollected());

    // The victory condition (GDD 4.5 and the scenario's victory dial).
    bool HeroesWin()
    {
        if (scenario.victoryCondition == VictoryCondition.CollectAll) return AllCollected();
        if (!VillainDefeated()) return false;
        if (scenario.victoryCondition == VictoryCondition.NoHeroDowned) return !AnyHeroDown();
        return true;   // both true at the same Check: heroes win
    }

    bool VillainDefeated()
    {
        foreach (var player in players)
            if (player.team == Team.VILLAIN && !player.isMinion && player.playerData.IsDead) return true;
        return false;
    }

    bool AnyHeroDown()
    {
        foreach (var player in players)
            if (player.team == Team.HERO && player.playerData.IsDead) return true;
        return false;
    }

    bool AllHeroesDown()
    {
        bool anyHero = false;
        foreach (var player in players)
        {
            if (player.team != Team.HERO) continue;
            anyHero = true;
            if (!player.playerData.IsDead) return false;
        }
        return anyHero;
    }
}
