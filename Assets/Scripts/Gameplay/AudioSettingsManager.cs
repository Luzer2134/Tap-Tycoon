
using UnityEngine;
using UnityEngine.UI;

public class AudioSettingsManager : MonoBehaviour
{
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Toggle musicToggle;

    private void Start()
    {
        if (musicSource == null || musicSlider == null || musicToggle == null)
        {
            Debug.LogError("Не все объекты подключены!");
            return;
        }

        musicSlider.minValue = 0f;
        musicSlider.maxValue = 1f;

        musicSlider.onValueChanged.RemoveListener(SetMusicVolume);
        musicSlider.onValueChanged.AddListener(SetMusicVolume);

        musicToggle.onValueChanged.RemoveListener(SetMusicEnabled);
        musicToggle.onValueChanged.AddListener(SetMusicEnabled);

        musicSlider.value = 0.7f;
        musicToggle.isOn = true;

        SetMusicVolume(musicSlider.value);
        SetMusicEnabled(true);
    }

    private void SetMusicVolume(float value)
    {
        musicSource.volume = value;
        Debug.Log("Громкость музыки: " + value);
    }

    private void SetMusicEnabled(bool enabled)
    {
        musicSource.mute = !enabled;
    }
}
