using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ClickerHud : MonoBehaviour
{
    [Serializable]
    public class RarityCountLabel
    {
        public Rarity rarity;
        public Text label;
    }

    [SerializeField] ClickerGame game;
    [SerializeField] RectTransform canvasRect;
    [SerializeField] Text courageText;
    [SerializeField] Text cpsText;
    [SerializeField] Text relicEtaText;
    [SerializeField] Text toastText;
    [SerializeField] Text hintText;
    [SerializeField] Image relicFill;
    [SerializeField] Button clickCatcher;
    [SerializeField] Text clickPopupTemplate;
    [SerializeField] AutoClickerShopRow[] shopRows;
    [SerializeField] RarityCountLabel[] rarityCounts;
    [SerializeField] PhobiaReveal reveal;
    [SerializeField] Button exitButton;
    [SerializeField] ShimmerSound shimmerSound;
    [SerializeField] Button ascendButton;
    [SerializeField] AscensionScreen ascensionScreen;

    static readonly Color Accent = new(0.95f, 0.42f, 0.55f);

    Coroutine _toastRoutine;
    bool _hintHidden;
    bool _hintSuppressed;
    bool _ascendOffered;
    AscensionSystem _ascension;

    bool OnAscensionRun()
    {
        if (_ascension == null)
            _ascension = FindAnyObjectByType<AscensionSystem>();
        return _ascension != null && _ascension.Count > 0;
    }

    public void SuppressHint(bool suppress)
    {
        _hintSuppressed = suppress;
        if (hintText == null)
            return;
        if (suppress)
        {
            hintText.gameObject.SetActive(false);
            return;
        }

        RefreshBallHint();
    }

    void Start()
    {
        if (clickCatcher != null)
            clickCatcher.onClick.AddListener(game.ManualClick);

        if (shopRows != null)
        {
            foreach (AutoClickerShopRow row in shopRows)
            {
                if (row == null || row.buyButton == null)
                    continue;
                string id = row.autoId;
                row.buyButton.onClick.AddListener(() => game.TryBuy(id));
            }
        }

        if (clickPopupTemplate != null)
            clickPopupTemplate.gameObject.SetActive(false);

        if (exitButton != null)
            exitButton.onClick.AddListener(QuitGame);

        if (ascendButton != null)
            ascendButton.onClick.AddListener(OpenAscendScreen);

        game.StateChanged += Refresh;
        Refresh();
    }

    public void OfferAscend()
    {
        _ascendOffered = true;
        ApplyAscendButton();
    }

    void OpenAscendScreen()
    {
        if (!CollectionComplete())
        {
            _ascendOffered = false;
            ApplyAscendButton();
            return;
        }

        if (ascensionScreen == null)
            ascensionScreen = FindAnyObjectByType<AscensionScreen>();
        if (ascensionScreen != null)
            ascensionScreen.Show();
    }

    void ApplyAscendButton()
    {
        if (ascendButton == null)
            return;

        if (!CollectionComplete())
            _ascendOffered = false;

        ascendButton.gameObject.SetActive(_ascendOffered);
    }

    bool CollectionComplete()
    {
        if (_ascension == null)
            _ascension = FindAnyObjectByType<AscensionSystem>();
        return _ascension != null && _ascension.IsComplete();
    }

    public void SpawnClickPopup()
    {
        if (clickPopupTemplate == null || canvasRect == null)
            return;

        Text popup = Instantiate(clickPopupTemplate, canvasRect);
        popup.gameObject.SetActive(true);
        popup.color = Accent;

        if (UnityEngine.InputSystem.Pointer.current != null)
        {
            Vector2 screen = UnityEngine.InputSystem.Pointer.current.position.ReadValue();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRect,
                screen,
                popup.canvas.worldCamera,
                out Vector2 local);
            popup.rectTransform.anchoredPosition = local + Vector2.up * 40f;
        }

        StartCoroutine(FloatAndFade(popup));
    }

    public bool IsRevealOpen => reveal != null && reveal.IsOpen;

    public void ShowFirstUnlock(PhobiaDefinition def)
    {
        // no big reveal on an ascension run
        if (OnAscensionRun())
        {
            ShowRelicToast(def);
            return;
        }

        HideHint();
        if (def != null && shimmerSound != null)
            shimmerSound.PlayShimmer();
        if (reveal != null)
            reveal.Show(def, true);
        RefreshInventory();
    }

    public void ShowInspect(PhobiaDefinition def)
    {
        if (def == null || reveal == null)
            return;
        reveal.Show(def, false);
    }

    public void ShowRelicToast(PhobiaDefinition def)
    {
        HideHint();
        if (def == null)
            return;
        ShowToast($"{def.Label}  ·  {RarityStyle.Label(def.rarity)}", RarityStyle.Color(def.rarity));
        RefreshInventory();
    }

    public void ShowMergeResult(PhobiaDefinition def, bool firstTime)
    {
        HideHint();
        if (def == null)
            return;
        if (firstTime && shimmerSound != null && !OnAscensionRun())
            shimmerSound.PlayShimmer();
        if (reveal != null && !OnAscensionRun())
            reveal.ShowMerge(def, firstTime);
        ShowToast($"Merged into {def.Label}  ·  {RarityStyle.Label(def.rarity)}", RarityStyle.Color(def.rarity), 2.6f);
        RefreshInventory();
    }

    public void ShowOfflineGain(double amount, TimeSpan elapsed)
    {
        if (amount < 1d)
            return;
        ShowToast($"Away {FormatDuration(elapsed)}  ·  +{Format(amount)} Courage", Accent, 2.6f);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void ShowToast(string message, Color color, float hold = 1.8f)
    {
        if (toastText == null)
            return;
        if (_toastRoutine != null)
            StopCoroutine(_toastRoutine);
        _toastRoutine = StartCoroutine(ToastRoutine(message, color, hold));
    }

    void Refresh()
    {
        ApplyAscendButton();

        if (courageText == null || game == null)
            return;

        HideHint();
        courageText.text = $"Courage  {Format(game.State.Courage)}";
        cpsText.text = $"{game.State.ClicksPerSecond(game.Catalog):0.0} / sec";
        relicEtaText.text = game.PendingCount > 0
            ? $"Ball  {game.PendingCount}"
            : $"Relic in {game.State.ClicksUntilRelic}";
        if (relicFill != null)
            relicFill.fillAmount = Mathf.Clamp01(1f - game.State.ClicksUntilRelic / 15f);
        RefreshBallHint();

        if (shopRows != null && game.Catalog != null)
        {
            foreach (AutoClickerShopRow row in shopRows)
            {
                if (row == null)
                    continue;
                AutoClickerDefinition def = game.Catalog.AutoById(row.autoId);
                if (def == null)
                    continue;

                int owned = game.State.AutoCount(def.id);
                int cost = GameState.CostFor(def, owned);
                if (row.costLabel != null)
                    row.costLabel.text = owned > 0 ? $"{Format(cost)}\n×{owned}" : Format(cost);
                if (row.buyButton != null)
                    row.buyButton.interactable = game.State.Courage >= cost;
            }
        }

        RefreshInventory();
    }

    void RefreshInventory()
    {
        if (rarityCounts == null)
            return;

        foreach (RarityCountLabel binding in rarityCounts)
        {
            if (binding == null || binding.label == null)
                continue;
            int count = game.State.RelicCount(binding.rarity);
            binding.label.text = $"{ShortLabel(binding.rarity)} {count}";
            Color color = RarityStyle.Color(binding.rarity);
            binding.label.color = count > 0 ? color : new Color(color.r, color.g, color.b, 0.35f);
        }
    }

    void RefreshBallHint()
    {
        if (hintText == null)
            return;

        if (_hintSuppressed)
        {
            hintText.gameObject.SetActive(false);
            return;
        }

        if (game.PendingCount > 0 && !game.AutoOpensCapsules)
        {
            hintText.gameObject.SetActive(true);
            hintText.text = game.PendingCount == 1 ? "click a ball" : $"click a ball  ×{game.PendingCount}";
            hintText.color = new Color(1f, 1f, 1f, 0.7f);
            return;
        }

        if (_hintHidden || game.AutoOpensCapsules)
            hintText.gameObject.SetActive(false);
    }

    void HideHint()
    {
        if (_hintHidden || hintText == null || game.State.TotalClicks <= 0)
            return;
        _hintHidden = true;
        hintText.gameObject.SetActive(false);
    }

    IEnumerator ToastRoutine(string message, Color color, float hold)
    {
        toastText.text = message;
        toastText.color = color;
        yield return new WaitForSeconds(hold);
        float t = 0f;
        while (t < 0.4f)
        {
            t += Time.deltaTime;
            toastText.color = Color.Lerp(color, Color.clear, t / 0.4f);
            yield return null;
        }

        toastText.color = Color.clear;
        _toastRoutine = null;
    }

    IEnumerator FloatAndFade(Text label)
    {
        float t = 0f;
        Vector2 start = label.rectTransform.anchoredPosition;
        Color color = label.color;
        while (t < 0.6f)
        {
            t += Time.deltaTime;
            float u = t / 0.6f;
            label.rectTransform.anchoredPosition = start + Vector2.up * (80f * u);
            color.a = 1f - u;
            label.color = color;
            yield return null;
        }

        Destroy(label.gameObject);
    }

    static string Format(double value)
    {
        if (value < 1000d)
            return Mathf.FloorToInt((float)value).ToString();
        if (value < 1_000_000d)
            return $"{value / 1000d:0.0}K";
        return $"{value / 1_000_000d:0.00}M";
    }

    static string FormatDuration(TimeSpan elapsed)
    {
        if (elapsed.TotalHours >= 1d)
            return $"{(int)elapsed.TotalHours}h {elapsed.Minutes}m";
        if (elapsed.TotalMinutes >= 1d)
            return $"{(int)elapsed.TotalMinutes}m {elapsed.Seconds}s";
        return $"{Mathf.Max(1, elapsed.Seconds)}s";
    }

    static string ShortLabel(Rarity rarity) => rarity switch
    {
        Rarity.Common => "C",
        Rarity.Uncommon => "U",
        Rarity.Rare => "R",
        Rarity.Epic => "E",
        Rarity.Legendary => "L",
        _ => "?"
    };

}