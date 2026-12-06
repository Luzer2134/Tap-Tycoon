using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YG;

public class SettingsPanel : MonoBehaviour
{
    [Header("Кнопки в панели настроек")]
    public Button mainMenuButton;

    private void Start()
    {
        if (mainMenuButton != null)
            mainMenuButton.onClick.AddListener(GoToMainMenu);
    }

    public void GoToMainMenu()
    {
        GameStats.Flush(true);  
        Time.timeScale = 1f;

        YG2.InterstitialAdvShow(); 
        SceneManager.LoadScene("MainMenu");
    }
}