using UnityEngine;
using UnityEngine.UI;
using YG;
using TMPro;

public class GetAuthorize : MonoBehaviour
{
    [SerializeField] TMP_Text status;
    [SerializeField] Button loginButton; 

    private void OnEnable() { YG2.onGetSDKData += Refresh; }
    private void OnDisable() { YG2.onGetSDKData -= Refresh; }

    private void Start()
    {
        if (loginButton != null)
            loginButton.onClick.AddListener(() => YG2.OpenAuthDialog());

        if (YG2.isSDKEnabled) Refresh();
    }


    private void Refresh()
    {
        bool auth = YG2.player.auth;

        if (status != null)
            status.text = auth ? YG2.player.name + "\n" + YG2.player.id : "Гость";

        if (loginButton != null)
            loginButton.gameObject.SetActive(!auth);
    }
}