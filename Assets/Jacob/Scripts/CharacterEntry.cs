using UnityEngine;

public class CharacterEntry : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public bool isSelected = false;
    public bool isEntered = false;
    [SerializeField] public int characterID;
    [SerializeField] public SelectionManager selectionManager;
    [SerializeField] public UnityEngine.UI.Image indicator;
    void Start()
    {
        if (characterID == 4) isEntered = true;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Pressed()
    {
        if (!isSelected)
        {
            isSelected = true;
            selectionManager.StatsDisplay(characterID);
        }
        else if (!isEntered && characterID != 4)
        {
            isSelected = false;
            if (characterID != 4)isEntered = true;
            selectionManager.StatsDisplay(-1);
            indicator.color = new Color(0, 1, 0, 1);
        }
        else
        {
            isSelected = false;
            if (characterID != 4)isEntered = false;
            selectionManager.StatsDisplay(-1);
            if (characterID != 4) indicator.color = new Color(1, 0, 0, 1);
        }
    }

    public void Deselect()
    {
        isSelected = false;
    }
}
