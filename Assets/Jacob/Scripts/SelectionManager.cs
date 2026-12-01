using UnityEngine;
public class SelectionManager : MonoBehaviour
{
    [SerializeField] private GameObject playerStats;
    [SerializeField] private SelectButton selectButton;
    [SerializeField] private UnityEngine.Sprite blank;
    [SerializeField] private UnityEngine.Sprite[] statSprites;
    // 0 = fighter, 1 = wizard, 2 = cleric, 3 = monk, 4 = warlock

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void StatsDisplay(int index)
    {
        if (index != -1) playerStats.GetComponent<UnityEngine.UI.Image>().sprite = statSprites[index];
        else playerStats.GetComponent<UnityEngine.UI.Image>().sprite = blank;
    }

    public void selButtonActivate(int index)
    {
        if (index != selectButton.IDselected) selectButton.Activate(index);
        else selectButton.Deactivate();
    }
}
