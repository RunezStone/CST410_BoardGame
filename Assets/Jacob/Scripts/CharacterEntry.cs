using UnityEngine;

public class CharacterEntry : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public bool isSelected = false;
    public bool isEntered = false;
    [SerializeField] public int characterID;
    [SerializeField] public SelectionManager selectionManager;
    void Start()
    {
        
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
        else if (!isEntered)
        {
            isSelected = false;
            isEntered = true;
        }
        else
        {
            isSelected = false;
            isEntered = false;
        }
    }

    public void Deselect()
    {
        isSelected = false;
    }
}
