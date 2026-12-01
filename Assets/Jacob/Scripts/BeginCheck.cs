using Unity.VisualScripting;
using UnityEngine;

public class BeginCheck : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private bool ready = false;
    [SerializeField] private CharacterEntry[] characterEntries;
    private TMPro.TextMeshProUGUI buttonText;
    void Start()
    {
        for (int i = 0; i < characterEntries.Length; i++)
        {
            if (characterEntries[i].isEntered)
            {
                ready = true;
                break;
            }
        }
        GetComponent<UnityEngine.UI.Button>().interactable = true;
        buttonText = GetComponentInChildren<TMPro.TextMeshProUGUI>();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Check()
    {
        for (int i = 0; i < characterEntries.Length; i++)
        {
            if (characterEntries[i].isEntered)
            {
                ready = true;
                break;
            }
            else ready = false;
        }
        if (ready)
        {
            GetComponent<UnityEngine.UI.Button>().interactable = true;
            GetComponent<UnityEngine.UI.Image>().color = new Color(0, 1, 0, 1);
            buttonText.text = "BEGIN";
            Debug.Log("Ready to Begin");
        }
        else
        {
            GetComponent<UnityEngine.UI.Button>().interactable = false;
            GetComponent<UnityEngine.UI.Image>().color = new Color(0, 0.25f, 0, 0.25f);
            buttonText.text = "";
            Debug.Log("Not Ready to Begin");
        }
    }

    public void Press()
    {
        if (ready)
        {
            Debug.Log("Game Started");
            string path = System.IO.Path.Combine(Application.dataPath, "Jacob", "character_entries.txt");
            System.IO.File.WriteAllText(path, "fighter: " + characterEntries[0].isEntered + "\n" +
                "wizard: " + characterEntries[1].isEntered + "\n" +
                "cleric: " + characterEntries[2].isEntered + "\n" +
                "monk: " + characterEntries[3].isEntered);
            // Insert Begin Game Logic Here
        }
        else
        {
            Debug.Log("Not Ready to Begin");
            // Should be unreachable, but here just in case.
        }
    }
}
