using UnityEngine;
public class SelectButton : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private CharacterEntry[] characterEntries; // same array order as characterIDs
    public int IDselected = -1;
    private TMPro.TextMeshProUGUI buttonText;
    void Start()
    {
        buttonText = GetComponentInChildren<TMPro.TextMeshProUGUI>();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Activate(int id)
    {
        GetComponent<UnityEngine.UI.Button>().interactable = true;
        GetComponent<UnityEngine.UI.Image>().color = new Color(1, 1, 1, 1);
        if (characterEntries[id].isEntered) buttonText.text = "Remove";
        else buttonText.text = "Enter";
        IDselected = id;
    }

    public void Deactivate()
    {
        GetComponent<UnityEngine.UI.Button>().interactable = false;
        GetComponent<UnityEngine.UI.Image>().color = new Color(0.25f, 0.25f, 0.25f, 0.25f);
        buttonText.text = "";
        IDselected = -1;
    }

    public void Press()
    {
        if (IDselected != -1)
        {
            characterEntries[IDselected].isSelected = false;
            characterEntries[IDselected].isEntered = !characterEntries[IDselected].isEntered;
            if (characterEntries[IDselected].isEntered) characterEntries[IDselected].indicator.color = new Color(0, 1, 0, 1);
            else characterEntries[IDselected].indicator.color = new Color(1, 0, 0, 1);
            Debug.Log("Character Entered/Removed: " + IDselected);
            Deactivate();
        }
    }
}
