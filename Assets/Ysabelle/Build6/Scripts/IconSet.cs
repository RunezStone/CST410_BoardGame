using System.Collections.Generic;
using UnityEngine;

// The sprite set derived from the icon sheet: one sprite per IconId.
// Lives at Resources/Build6/IconSet so the card prefab and the help panel share one lookup.
[CreateAssetMenu(menuName = "Convergence/Icon Set", fileName = "IconSet")]
public class IconSet : ScriptableObject
{
    [System.Serializable]
    public struct Entry
    {
        public IconId id;
        public Sprite sprite;
    }

    public List<Entry> icons = new List<Entry>();

    public const string ResourcePath = "Build6/IconSet";

    static IconSet cached;
    public static IconSet Main
    {
        get
        {
            if (cached == null) cached = Resources.Load<IconSet>(ResourcePath);
            return cached;
        }
    }

    public Sprite Get(IconId id)
    {
        foreach (Entry e in icons)
            if (e.id == id) return e.sprite;
        Debug.LogError($"IconSet has no sprite for {id}.", this);
        return null;
    }
}
