using TMPro;
using UnityEngine;
using YG;


[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    public string key;

    private TMP_Text text;

    private void Awake()
    {
        text = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        Loc.Changed += Apply;
        YG2.onGetSDKData += Loc.Reload;
        Apply();
    }

    private void OnDisable()
    {
        Loc.Changed -= Apply;
        YG2.onGetSDKData -= Loc.Reload;
    }

    private void Apply()
    {
        if (text != null && !string.IsNullOrEmpty(key))
            text.text = Loc.T(key);
    }
}