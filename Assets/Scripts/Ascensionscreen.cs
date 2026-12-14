using UnityEngine;
using UnityEngine.UI;

public class AscensionScreen : MonoBehaviour
{
    [SerializeField] AscensionSystem ascension;

    [SerializeField] GameObject root;
    [SerializeField] UnityEngine.UI.Text titleText;
    [SerializeField] UnityEngine.UI.Text statsText;
    [SerializeField] UnityEngine.UI.Text rewardText;
    [SerializeField] Button ascendButton;
    [SerializeField] Button keepPlayingButton;
    [SerializeField] ClickerHud hud;

    void Awake()
    {
        if (ascendButton != null)
            ascendButton.onClick.AddListener(OnAscendPressed);
        if (keepPlayingButton != null)
            keepPlayingButton.onClick.AddListener(OnKeepPlaying);

        if (ascension != null)
            ascension.CollectionCompleted += Show;

        if (root != null)
            root.SetActive(false);
    }

    void OnDestroy()
    {
        if (ascension != null)
            ascension.CollectionCompleted -= Show;
    }

    public void Show()
    {
        if (ascension == null)
            return;

        if (titleText != null)
            titleText.text = "ALL PHOBIAS CONQUERED";
        if (statsText != null)
            statsText.text =
                $"Total clicks: {ascension.TotalClicks:N0}\n" +
                $"Ascensions: {ascension.Count}";
        if (rewardText != null)
        {
            if (!ascension.HasAutoOpener)
                rewardText.text =
                    "Ascend to restart and unlock an <b>auto opener</b>.\n" +
                    "Capsules open on their own after that.\n\n" +
                    "All courage and collected phobias will be reset.";
            else
                rewardText.text =
                    $"Ascend to restart and earn <b>x{ascension.NextMultiplier:0.##}</b> courage permanently.\n" +
                    $"(Currently x{ascension.Multiplier:0.##}.)\n\n" +
                    "All courage and collected phobias will be reset.";
        }

        if (root == null)
            return;

        root.SetActive(true);
        root.transform.SetAsLastSibling();
    }

    void Hide()
    {
        if (root != null)
            root.SetActive(false);
    }

    // popup goes away, the hud button stays until they actually ascend
    void OnKeepPlaying()
    {
        Hide();
        if (hud == null)
            hud = FindAnyObjectByType<ClickerHud>();
        if (hud != null)
            hud.OfferAscend();
    }

    void OnAscendPressed()
    {
        if (ascension != null)
            ascension.Ascend();
        Hide();
    }
}
