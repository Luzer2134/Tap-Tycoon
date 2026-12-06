using UnityEngine;
using UnityEngine.UI;


[RequireComponent(typeof(Button))]
public class LanguageSwitcher : MonoBehaviour
{
    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(Loc.Toggle);
    }
}