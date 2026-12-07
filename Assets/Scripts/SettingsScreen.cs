using UnityEngine;
using UnityEngine.UI;

public class SettingsScreen : MonoBehaviour
{
    [Header("Scene UI")]
    [SerializeField] Button openButton;
    [SerializeField] GameObject overlay;
    [SerializeField] Button closeButton;
    [SerializeField] Slider masterSlider;
    [SerializeField] Slider musicSlider;
    [SerializeField] Slider sfxSlider;
    [SerializeField] Button creditsButton;
    [SerializeField] GameObject creditsOverlay;
    [SerializeField] Button creditsCloseButton;

    bool _open;

    public bool IsOpen => _open;

    void Start()
    {
        if (openButton != null)
            openButton.onClick.AddListener(Open);
        if (closeButton != null)
            closeButton.onClick.AddListener(Close);
        if (creditsButton != null)
            creditsButton.onClick.AddListener(OpenCredits);
        if (creditsCloseButton != null)
            creditsCloseButton.onClick.AddListener(CloseCredits);

        BindSlider(masterSlider, GameAudio.Master, GameAudio.SetMaster);
        BindSlider(musicSlider, GameAudio.Music, GameAudio.SetMusic);
        BindSlider(sfxSlider, GameAudio.Sfx, GameAudio.SetSfx);

        if (overlay != null)
            overlay.SetActive(false);
        else
            Debug.LogError("SettingsScreen has no overlay in the scene.", this);

        CloseCredits();
    }

    public void Open()
    {
        _open = true;
        if (overlay != null)
        {
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
        }

        CloseCredits();
        RefreshSliders();
    }

    public void Close()
    {
        _open = false;
        CloseCredits();
        if (overlay != null)
            overlay.SetActive(false);
    }

    public void OpenCredits()
    {
        if (creditsOverlay == null)
            return;
        creditsOverlay.SetActive(true);
        creditsOverlay.transform.SetAsLastSibling();
    }

    public void CloseCredits()
    {
        if (creditsOverlay != null)
            creditsOverlay.SetActive(false);
    }

    void RefreshSliders()
    {
        SetSlider(masterSlider, GameAudio.Master);
        SetSlider(musicSlider, GameAudio.Music);
        SetSlider(sfxSlider, GameAudio.Sfx);
    }

    static void BindSlider(Slider slider, float value, System.Action<float> setter)
    {
        if (slider == null)
            return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(v => setter(v));
    }

    static void SetSlider(Slider slider, float value)
    {
        if (slider != null)
            slider.SetValueWithoutNotify(value);
    }
}
