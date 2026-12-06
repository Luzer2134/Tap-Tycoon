using UnityEngine;
using UnityEngine.UI;
using TMPro;
using YG;

public class AuthUI : MonoBehaviour
{
    [Header("UI Элементы")]
    public GameObject authorizedPanel;  
    public TextMeshProUGUI nameText;    
    public Image avatarImage;          
    public Button authButton;          

    private void Start()
    {
        UpdateUI();

        YG2.onGetSDKData += UpdateUI;

        if (authButton != null)
        {
            authButton.onClick.AddListener(OnAuthButtonClicked);
        }
    }

    private void OnDestroy()
    {
        YG2.onGetSDKData -= UpdateUI;
    }

    private void UpdateUI()
    {
        if (YG2.player != null)
        {
            if (YG2.player.auth)
            {
                if (authorizedPanel != null) authorizedPanel.SetActive(true);
                if (authButton != null) authButton.gameObject.SetActive(false); 
                if (nameText != null) nameText.text = YG2.player.name;

                if (avatarImage != null && !string.IsNullOrEmpty(YG2.player.photo))
                {
                    StartCoroutine(LoadAvatar(YG2.player.photo));
                }
            }
            else
            {
                if (authorizedPanel != null) authorizedPanel.SetActive(false);
                if (authButton != null) authButton.gameObject.SetActive(true);
            }
        }
    }

    private void OnAuthButtonClicked()
    {
        YG2.OpenAuthDialog();
    }

    private System.Collections.IEnumerator LoadAvatar(string url)
    {
        using (UnityEngine.Networking.UnityWebRequest www = UnityEngine.Networking.UnityWebRequestTexture.GetTexture(url))
        {
            yield return www.SendWebRequest();

            if (www.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                Texture2D tex = ((UnityEngine.Networking.DownloadHandlerTexture)www.downloadHandler).texture;
                if (avatarImage != null)
                    avatarImage.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            }
        }
    }
}