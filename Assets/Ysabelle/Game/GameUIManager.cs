using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameUIManager : MonoBehaviour
{
    public static GameUIManager instance;

    [SerializeField] TextMeshProUGUI playerTurnDisplay;

    [Header("Message Board")]
    [Tooltip("ScrollRect that holds the message board (used to auto-scroll to the newest message).")]
    [SerializeField] ScrollRect messageScrollRect;
    [Tooltip("The Content object inside the ScrollRect. Should have a Vertical Layout Group + Content Size Fitter (Vertical Fit = Preferred Size).")]
    [SerializeField] Transform messageContainer;
    [Tooltip("Prefab with a TextMeshProUGUI on it. One is spawned per message.")]
    [SerializeField] TextMeshProUGUI messagePrefab;
    [Tooltip("Oldest messages are removed once this many are on the board.")]
    [SerializeField] int maxMessages = 50;

    readonly Queue<TextMeshProUGUI> messages = new Queue<TextMeshProUGUI>();

    void Awake()
    {
        instance = this;
    }

    // Posts a message to the board. Normally called through GameLog.Action(...),
    // which also writes it to the Console. Plain Debug.Log does NOT show up here.
    public void DisplayActions(string displayString)
    {
        AddMessage(displayString);
        if (GameHud.Instance != null) GameHud.Instance.Log(displayString);
    }

    void AddMessage(string text)
    {
        if (messagePrefab == null || messageContainer == null) return;

        TextMeshProUGUI entry = Instantiate(messagePrefab, messageContainer);
        entry.text = text;
        messages.Enqueue(entry);

        while (messages.Count > maxMessages)
        {
            TextMeshProUGUI oldest = messages.Dequeue();
            if (oldest != null) Destroy(oldest.gameObject);
        }

        if (messageScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            messageScrollRect.verticalNormalizedPosition = 0f; // jump to newest (bottom)
        }
    }

    public void ClearMessages()
    {
        while (messages.Count > 0)
        {
            TextMeshProUGUI m = messages.Dequeue();
            if (m != null) Destroy(m.gameObject);
        }
    }

    public void ChangePlayerTurnDisplay(string name)
    {
        Debug.Log("Current Manager: " + name);
        if (name == "Player_Warlock") { playerTurnDisplay.text = "Warlock's Turn"; }
        else if (name == "Player_Fighter") { playerTurnDisplay.text = "Fighter's Turn"; }
        else if (name == "Player_Wizard") { playerTurnDisplay.text = "Wizard's Turn"; }
        else if (name == "Player_Monk") { playerTurnDisplay.text = "Monk's Turn"; }
        else if (name == "Player_Cleric") { playerTurnDisplay.text = "Cleric's Turn"; }
        else { playerTurnDisplay.text = $"{name}'s Turn"; }   // minions ("Minion 1"), etc.

        if (!string.IsNullOrEmpty(roundLine)) playerTurnDisplay.text += "\n" + roundLine;
        if (GameHud.Instance != null) GameHud.Instance.TurnPasses(roundLine);
    }

    // ---------------- Build 5: scenario, round marker, result ----------------

    string scenarioName = "";
    string roundLine = "";

    public void SetScenario(ScenarioConfig scenario)
    {
        scenarioName = scenario != null ? scenario.displayName : "";
    }

    // The round marker on the board edge (Siege Clock shows rounds 1 to 6).
    public void SetRound(int round, int roundLimit)
    {
        roundLine = $"{scenarioName} - Round {round}" + (roundLimit > 0 ? $" / {roundLimit}" : "");
    }

    public void ShowGameOver(string result, string why = "")
    {
        if (GameHud.Instance != null) GameHud.Instance.GameWon(result, why);
        if (playerTurnDisplay != null) playerTurnDisplay.text = $"{result}\n{scenarioName}";
    }
}
