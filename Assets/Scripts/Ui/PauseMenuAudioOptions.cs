using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class PauseMenuAudioOptions : MonoBehaviour
{
    private const float DefaultVolume = 1f;
    private const float MinimumVolume = 0f;
    private const float MaximumVolume = 2f;
    private const float MuteDecibels = -80f;

    [Header("Panels")]
    [SerializeField] private Button optionsButton;

    [Header("General Volume")]
    [SerializeField] private Slider generalVolumeSlider;
    [SerializeField] private TMP_InputField generalVolumeInput;

    [Header("Music Volume")]
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private TMP_InputField musicVolumeInput;

    [Header("SFX Volume")]
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private TMP_InputField sfxVolumeInput;

    [Header("Audio Mixer")]
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private string generalVolumeParameter = "MasterVolume";
    [SerializeField] private string musicVolumeParameter = "MusicVolume";
    [SerializeField] private string sfxVolumeParameter = "SFXVolume";

    private bool updatingControls;

    private void Start()
    {
        ConfigureSlider(generalVolumeSlider);
        ConfigureSlider(musicVolumeSlider);
        ConfigureSlider(sfxVolumeSlider);
        ConfigureInput(generalVolumeInput);
        ConfigureInput(musicVolumeInput);
        ConfigureInput(sfxVolumeInput);

        if (generalVolumeSlider != null)
            generalVolumeSlider.onValueChanged.AddListener(SetGeneralVolume);
        if (musicVolumeSlider != null)
            musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);
        if (sfxVolumeSlider != null)
            sfxVolumeSlider.onValueChanged.AddListener(SetSfxVolume);

        if (generalVolumeInput != null)
            generalVolumeInput.onEndEdit.AddListener(SetGeneralVolumeFromInput);
        if (musicVolumeInput != null)
            musicVolumeInput.onEndEdit.AddListener(SetMusicVolumeFromInput);
        if (sfxVolumeInput != null)
            sfxVolumeInput.onEndEdit.AddListener(SetSfxVolumeFromInput);
        if (optionsButton != null)
            optionsButton.onClick.AddListener(OpenOptions);

        SetGeneralVolume(DefaultVolume);
        SetMusicVolume(DefaultVolume);
        SetSfxVolume(DefaultVolume);

    }

    private void OnDestroy()
    {
        if (generalVolumeSlider != null)
            generalVolumeSlider.onValueChanged.RemoveListener(SetGeneralVolume);
        if (musicVolumeSlider != null)
            musicVolumeSlider.onValueChanged.RemoveListener(SetMusicVolume);
        if (sfxVolumeSlider != null)
            sfxVolumeSlider.onValueChanged.RemoveListener(SetSfxVolume);

        if (generalVolumeInput != null)
            generalVolumeInput.onEndEdit.RemoveListener(SetGeneralVolumeFromInput);
        if (musicVolumeInput != null)
            musicVolumeInput.onEndEdit.RemoveListener(SetMusicVolumeFromInput);
        if (sfxVolumeInput != null)
            sfxVolumeInput.onEndEdit.RemoveListener(SetSfxVolumeFromInput);
        if (optionsButton != null)
            optionsButton.onClick.RemoveListener(OpenOptions);
    }

    public void OpenOptions()
    {
        PauseMenu pauseMenu = GetComponent<PauseMenu>();
        if (pauseMenu != null)
            pauseMenu.OpenOptionsMenu();
    }

    public void CloseOptions()
    {
        PauseMenu pauseMenu = GetComponent<PauseMenu>();
        if (pauseMenu != null)
            pauseMenu.CloseOptionsMenu();
    }

    public bool IsOptionsButton(Button button)
    {
        return button != null && button == optionsButton;
    }

    private void SetGeneralVolume(float value)
    {
        UpdateVolume(value, generalVolumeSlider, generalVolumeInput, generalVolumeParameter);
    }

    private void SetMusicVolume(float value)
    {
        UpdateVolume(value, musicVolumeSlider, musicVolumeInput, musicVolumeParameter);
    }

    private void SetSfxVolume(float value)
    {
        UpdateVolume(value, sfxVolumeSlider, sfxVolumeInput, sfxVolumeParameter);
    }

    private void SetGeneralVolumeFromInput(string value)
    {
        SetGeneralVolume(ParseInput(value));
    }

    private void SetMusicVolumeFromInput(string value)
    {
        SetMusicVolume(ParseInput(value));
    }

    private void SetSfxVolumeFromInput(string value)
    {
        SetSfxVolume(ParseInput(value));
    }

    private void UpdateVolume(float value, Slider slider, TMP_InputField input, string parameter)
    {
        if (updatingControls)
            return;

        float normalizedValue = Mathf.Round(Mathf.Clamp(value, MinimumVolume, MaximumVolume) * 100f) / 100f;
        updatingControls = true;

        if (slider != null)
            slider.SetValueWithoutNotify(normalizedValue);
        if (input != null)
            input.SetTextWithoutNotify(normalizedValue.ToString("F2", CultureInfo.InvariantCulture));

        updatingControls = false;

        if (audioMixer != null && !string.IsNullOrWhiteSpace(parameter))
            audioMixer.SetFloat(parameter, VolumeToDecibels(normalizedValue));
    }

    private static float ParseInput(string value)
    {
        if (!float.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out float parsed))
            return DefaultVolume;

        return Mathf.Round(Mathf.Clamp(parsed, MinimumVolume, MaximumVolume) * 100f) / 100f;
    }

    private static float VolumeToDecibels(float value)
    {
        return value <= 0f ? MuteDecibels : Mathf.Max(MuteDecibels, 20f * Mathf.Log10(value));
    }

    private static void ConfigureSlider(Slider slider)
    {
        if (slider == null)
            return;

        slider.minValue = MinimumVolume;
        slider.maxValue = MaximumVolume;
        slider.wholeNumbers = false;
    }

    private static void ConfigureInput(TMP_InputField input)
    {
        if (input == null)
            return;

        input.contentType = TMP_InputField.ContentType.DecimalNumber;
        input.characterValidation = TMP_InputField.CharacterValidation.Decimal;
        input.characterLimit = 4;
    }
}
