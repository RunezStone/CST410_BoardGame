using UnityEngine;

// Use GameLog.Action(...) for anything the players should see on the in-game message board
// (rolls, hits, heals, status effects...). It still goes to the Console too.
// Plain Debug.Log stays Console-only.
public static class GameLog
{
    public static void Action(string message)
    {
        Debug.Log(message);
        if (GameUIManager.instance != null) GameUIManager.instance.DisplayActions(message);
    }
}
