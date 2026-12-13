using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;

public enum Team
{
    HERO,
    VILLAIN
}

public class PlayerManager : MonoBehaviour
{
    [Tooltip("Set this per character in the Inspector (Wizard, Fighter, Monk, Cleric = HERO; Warlock = VILLAIN)")]
    public Team team;

    [Tooltip("Build 5: which figure this is, so a scenario can place it. None = read it from the GameObject name (Player_Fighter, ...).")]
    [SerializeField] CharacterRole role = CharacterRole.None;

    public CharacterRole Role
    {
        get
        {
            if (role != CharacterRole.None || isMinion) return role;
            string n = gameObject.name.ToLowerInvariant();
            if (n.Contains("fighter")) return CharacterRole.Fighter;
            if (n.Contains("monk")) return CharacterRole.Monk;
            if (n.Contains("cleric")) return CharacterRole.Cleric;
            if (n.Contains("wizard")) return CharacterRole.Wizard;
            if (n.Contains("warlock") || n.Contains("villain")) return CharacterRole.Villain;
            return CharacterRole.None;
        }
    }

    [Tooltip("Set by MinionManager when it spawns a minion. Minions take their turns right after the Villain's.")]
    public bool isMinion = false;

    [SerializeField] bool isTurn = false;
    [SerializeField] bool hasMoved = false;          // one move per turn
    [SerializeField] bool turnEnded = false;         // set only by End Turn
    [SerializeField] bool isInTargetingMode = false;
    [SerializeField] bool skipNextTurn = false;      // set by Stun

    [Header("Actions")]
    [Tooltip("Build 8: set at setup from the BalanceConfig character card (actionsPerTurn). Haste changes it during play.")]
    [SerializeField] int actionsPerTurn;
    [SerializeField] int actionsLeft = 0;

    // Downed (R-36): the self-revive line and HP are no longer Inspector numbers. They come from
    // Convergence.Rules.Rulings (10 or higher, 1 HP), the same code the rules engine uses (Build 7).

    [Header("CurrentSpace")]
    public Space currSpace;

    [Header("User Interface")]
    public Canvas playerUICanvas;

    [Header("Player Reference Scripts")]
    public PlayerData playerData;
    [SerializeField] CardInventory inventory;
    [SerializeField] UIManager uiManager;

    // Sprint 3: how the squares are marked. The colours are BoardLook's, from Palette.asset.
    enum SquareMark { None, Move, Target }

    private List<Space> validMovementSpaces = new List<Space>();
    private List<Space> validTargetSpaces = new List<Space>();
    private System.Action<Space, PlayerManager> targetingCallback;
    private string targetMissRule = "R-19";

    public CardInventory Inventory
    {
        get
        {
            if (inventory == null) inventory = GetComponentInChildren<CardInventory>(true);
            if (inventory == null)
            {
                CardUIManager ui = GetComponentInChildren<CardUIManager>(true);
                if (ui != null) inventory = ui.Inventory;
            }
            return inventory;
        }
    }

    public bool IsTurn => isTurn;
    public bool HasMoved => hasMoved;
    public bool IsTargeting => isInTargetingMode;
    public int ActionsLeft => actionsLeft;
    public int ActionsPerTurn => actionsPerTurn;

    // Build 8: setup only (GameManager, MinionManager), from the BalanceConfig character card.
    public void SetActionsPerTurn(int actions) => actionsPerTurn = Mathf.Max(0, actions);

    // Judgement: can't walk or teleport itself while this is on (pushes still move it).
    public bool IsFrozen => GetComponent<FrozenEffect>() != null;

    // True if `other` is on the same team (false for null). Attacks ignore this on purpose --
    // friendly fire is part of the game. Use it for support cards (Surge, Heal, Haste, Swap).
    public bool IsAllyOf(PlayerManager other) => other != null && other.team == team;

    void Update()
    {
        if (!isTurn) return;

        // Escape cancels targeting (right mouse is used by the camera)
        if (isInTargetingMode && Input.GetKeyDown(KeyCode.Escape))
        {
            ExitTargetingMode();
            return;
        }

        if (!Input.GetMouseButtonDown(0)) return;

        // Ignore clicks on UI (End Turn, cards, etc.) so they don't also click the board
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        Space clicked = GetClickedSpace();
        if (clicked == null) return;

        if (isInTargetingMode)
        {
            if (validTargetSpaces.Contains(clicked))
            {
                var callback = targetingCallback;
                ExitTargetingMode();             // exit first so the card can start a new targeting if it wants
                callback?.Invoke(clicked, this);
            }
            else if (clicked != currSpace || !validTargetSpaces.Contains(currSpace))
            {
                // Build 7: a direct attempt at a square the card can't take is refused, naming the rule.
                RuleRefusals.Show(targetMissRule, $"[{clicked.id[0]}, {clicked.id[1]}] is not a legal target for this card; " +
                                                  "the legal ones are marked. Escape cancels without spending anything.");
            }
        }
        else if (!hasMoved && validMovementSpaces.Contains(clicked))
        {
            PlaceCharacter(clicked);
        }
        else if (clicked != currSpace)
        {
            // Build 7: the dotted squares are the legal moves; clicking anywhere else is a direct attempt and is refused.
            RuleRefusals.Show(WhyCantMoveTo(clicked));
        }
    }

    // Build 7: which rule a move to `target` breaks (R-09, R-30, R-12, R-15, R-13, R-14), via the shared Rulings.
    public Convergence.Rules.Refusal WhyCantMoveTo(Space target)
    {
        string who = name;
        PlayerManager other = null;
        foreach (PlayerManager p in Object.FindObjectsByType<PlayerManager>(FindObjectsSortMode.None))
            if (p != this && p.currSpace == target) other = p;

        int straight = Mathf.Abs(target.id[0] - currSpace.id[0]) + Mathf.Abs(target.id[1] - currSpace.id[1]);
        return Convergence.Rules.Rulings.NotDowned(who, playerData.IsDead)
            ?? (isMinion ? Convergence.Rules.Rulings.MinionMayMove(HasBitten) : null)
            ?? Convergence.Rules.Rulings.MoveOnce(who, hasMoved)
            ?? Convergence.Rules.Rulings.NotFrozen(who, IsFrozen)
            ?? Convergence.Rules.Rulings.MoveTo(who, target.IsBlocked(), other != null, straight, WalkSteps(target), playerData.movement)
            ?? new Convergence.Rules.Refusal("R-14", "That square can't be reached this turn.");
    }

    // A minion has bitten once its one action is spent (R-30: no moving after the Bite).
    public bool HasBitten => isMinion && isTurn && actionsLeft < actionsPerTurn;

    // Shortest up/down/left/right walk to `target` that never enters a piece or another figure (-1 = none).
    int WalkSteps(Space target) => WalkPath(target).Count - 1;

    // The squares of that walk, first to last (empty = none).
    List<Space> WalkPath(Space target)
    {
        if (currSpace == null) return new List<Space>();   // not on the board yet: setup puts it down
        var cameFrom = new Dictionary<Space, Space> { { currSpace, null } };
        var queue = new Queue<Space>();
        queue.Enqueue(currSpace);
        while (queue.Count > 0)
        {
            Space s = queue.Dequeue();
            if (s == target)
            {
                var path = new List<Space>();
                for (Space at = s; at != null; at = cameFrom[at]) path.Insert(0, at);
                return path;
            }
            foreach (Space n in s.neighbors)
            {
                if (cameFrom.ContainsKey(n) || n.IsBlocked() || n.CharacterExistsInSpace()) continue;
                cameFrom[n] = s;
                queue.Enqueue(n);
            }
        }
        return new List<Space>();
    }

    // Returns the tile under the mouse. Clicking a player counts as clicking the tile they stand on.
    Space GetClickedSpace()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit)) return null;

        PlayerManager clickedPlayer = hit.collider.GetComponentInParent<PlayerManager>();
        if (clickedPlayer != null) return clickedPlayer.currSpace;

        return hit.collider.GetComponentInParent<Space>();
    }

    // Normal walk: uses up this turn's move.
    public void PlaceCharacter(Space space)
    {
        GameHud.Path = WalkPath(space);   // Sprint 3: the figure is shown walking these squares
        MoveTo(space);
        hasMoved = true;
        ClearMovementSpaces();   // only clears movement; targeting is untouched
    }

    // Card-driven move (Tactical Shift, Misty Step, Shadow Veil): does NOT use up the normal move.
    // Frozen characters can't reposition themselves; forced = true is for pushes, which still work.
    // Returns false if the move was refused.
    public bool Teleport(Space space, bool forced = false)
    {
        if (!forced && IsFrozen)
        {
            Debug.Log($"{name} is frozen and can't reposition.");
            return false;
        }
        MoveTo(space);
        RefreshMovementSpaces();   // green tiles follow the new position
        return true;
    }

    // Swap: both characters trade squares. Neither uses up their normal move.
    // Done in one step so neither square ever "holds" two characters at once.
    public void SwapPlaces(PlayerManager other)
    {
        if (other == null || other == this) return;
        if (IsFrozen || other.IsFrozen)
        {
            Debug.Log("A frozen character can't be swapped.");
            return;
        }

        Space mine = currSpace, theirs = other.currSpace;
        mine.RemoveObject();
        theirs.RemoveObject();

        currSpace = theirs;
        theirs.PlaceObject(gameObject);
        other.currSpace = mine;
        mine.PlaceObject(other.gameObject);

        RefreshMovementSpaces();
        other.RefreshMovementSpaces();
    }

    // Stun: this character loses their next turn (effects still tick, so Rage etc. count it).
    public void SkipThisTurn()
    {
        skipNextTurn = true;
    }

    void MoveTo(Space space)
    {
        if (currSpace != null)
            currSpace.RemoveObject();

        currSpace = space;
        currSpace.PlaceObject(gameObject);
    }

    // Recalculate the green move tiles (after a teleport, or when movement changes mid-turn).
    public void RefreshMovementSpaces()
    {
        if (!isTurn || hasMoved) return;

        Paint(validMovementSpaces, SquareMark.None);
        validMovementSpaces = ComputeMovementSpaces();

        if (isInTargetingMode) Paint(validTargetSpaces, SquareMark.Target);   // aiming: keep only red showing
        else Paint(validMovementSpaces, SquareMark.Move);
    }

    // Where this character can walk this turn. Empty while Frozen.
    List<Space> ComputeMovementSpaces()
    {
        if (IsFrozen || HasBitten || playerData.IsDead) return new List<Space>();   // R-15, R-30, R-09
        return new List<Space>(TileManager.instance.GetValidMovementSpaces(currSpace, playerData.movement));
    }

    public void UseAction()
    {
        actionsLeft = Mathf.Max(0, actionsLeft - 1);
        if (isMinion) RefreshMovementSpaces();   // R-30: a minion that has bitten has no moves left
    }

    // For cards that grant an extra action this turn
    public void GrantAction(int amount = 1)
    {
        actionsLeft += amount;
    }

    // Timed effects (Haste) that change how many actions this character gets each turn.
    // If it's their turn right now, the change applies to this turn too.
    public void ModifyActionsPerTurn(int amount)
    {
        actionsPerTurn = Mathf.Max(0, actionsPerTurn + amount);
        if (isTurn) actionsLeft = Mathf.Max(0, actionsLeft + amount);
    }

    public void EndTurn()
    {
        if (!isTurn) return;
        if (isInTargetingMode) ExitTargetingMode();
        turnEnded = true;
    }

    // ---------------- Targeting ----------------

    // missRule (Build 7): the rule id a click on a square that is NOT a legal target breaks, so the refusal
    // can name it (R-20 adjacent cards, R-21 lines, R-22 ally-only cards, R-23 teleports and Summon, R-19 range).
    public void EnterTargetingMode(List<Space> targetSpaces, System.Action<Space, PlayerManager> callback, PlayerManager playerManager,
                                   string missRule = "R-19")
    {
        if (!isTurn) return;
        if (isInTargetingMode) ExitTargetingMode();

        targetMissRule = missRule;
        isInTargetingMode = true;
        validTargetSpaces = new List<Space>(targetSpaces);   // copy so we never clear the caller's list
        targetingCallback = callback;

        // Hide the green move tiles while aiming so only red targets show
        Paint(validMovementSpaces, SquareMark.None);
        Paint(validTargetSpaces, SquareMark.Target);
    }

    public void ExitTargetingMode()
    {
        Paint(validTargetSpaces, SquareMark.None);
        validTargetSpaces.Clear();
        targetingCallback = null;
        isInTargetingMode = false;

        // Bring the move tiles back if they haven't moved yet (attack first, then move)
        if (!hasMoved) Paint(validMovementSpaces, SquareMark.Move);
    }

    // ---------------- Turn ----------------

    public IEnumerator PlayerTurn()
    {
        isTurn = true;
        hasMoved = false;
        turnEnded = false;
        actionsLeft = actionsPerTurn;

        // Downed: roll to get back up first. Success = 1 HP and a normal turn; failure = the turn passes.
        bool stillDown = false;
        if (playerData.IsDead)
        {
            bool? revived = null;
            if (ReviveCard.CanBeRevived(this))
                ReviveCard.RollSelfRevive(this, ok => revived = ok);
            else
                revived = false;   // Villain/minions never revive (GameManager shouldn't give them a turn anyway)

            yield return new WaitUntil(() => revived.HasValue);
            stillDown = !revived.Value;
        }

        foreach (ITurnEffect effect in GetComponents<ITurnEffect>())
            effect.OnTurnStart();

        // Stunned or still downed: show it briefly, tick end-of-turn effects, and hand over to the next player
        if (skipNextTurn || stillDown)
        {
            if (stillDown) GameLog.Action($"{name} is still downed and loses this turn.");
            else
            {
                skipNextTurn = false;
                GameLog.Action($"{name} is stunned and loses this turn!");
            }
            yield return new WaitForSeconds(1f);

            foreach (ITurnEffect effect in GetComponents<ITurnEffect>())
                effect.OnTurnEnd();

            isTurn = false;
            yield break;
        }

        DisplayPlayerUI();

        if (IsFrozen) GameLog.Action($"{name} is frozen and can't move this turn.");
        validMovementSpaces = ComputeMovementSpaces();
        Paint(validMovementSpaces, SquareMark.Move);

        // Player can move and play cards freely until they press End Turn
        yield return new WaitUntil(() => turnEnded);

        if (isInTargetingMode) ExitTargetingMode();
        ClearMovementSpaces();

        foreach (ITurnEffect effect in GetComponents<ITurnEffect>())
            effect.OnTurnEnd();

        isTurn = false;
        HidePlayerUI();
    }

    // ---------------- Highlighting ----------------

    void ClearMovementSpaces()
    {
        Paint(validMovementSpaces, SquareMark.None);
        validMovementSpaces.Clear();

        // Re-apply red in case a target tile overlapped a move tile
        if (isInTargetingMode) Paint(validTargetSpaces, SquareMark.Target);
    }

    void Paint(List<Space> spaces, SquareMark mark)
    {
        foreach (Space space in spaces)
        {
            if (space == null) continue;
            if (mark == SquareMark.Move) space.MarkMove();
            else if (mark == SquareMark.Target) space.MarkTarget();
            else space.ClearMark();
        }
    }

    // ---------------- UI ----------------

    // Null-safe: minions may not have a canvas (they can use MinionManager's keyboard fallback).
    public void DisplayPlayerUI()
    {
        if (playerUICanvas != null) playerUICanvas.gameObject.SetActive(true);
    }

    public void HidePlayerUI()
    {
        // Close any open card panel too (the player's own, or the shared minion canvas's),
        // so it doesn't stay on screen into the next character's turn.
        CardUIManager cards = GetComponent<CardUIManager>();
        if (cards != null) cards.HideCardPanel();
        if (playerUICanvas == null) return;
        CardUIManager canvasCards = playerUICanvas.GetComponent<CardUIManager>();
        if (canvasCards != null) canvasCards.HideCardPanel();
        playerUICanvas.gameObject.SetActive(false);
    }
}