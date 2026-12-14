using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CollectionScreen : MonoBehaviour, IPhobiaRowHost
{
    [SerializeField] ClickerGame game;
    [Header("Scene UI")]
    [SerializeField] GameObject overlay;
    [SerializeField] Button openButton;
    [SerializeField] Button closeButton;
    [SerializeField] Button workButton;
    [SerializeField] Button mergeButton;
    [SerializeField] Image mergeImage;
    [SerializeField] WorkScreen workScreen;
    [SerializeField] GameObject mergeConfirm;
    [SerializeField] Text mergeConfirmMessage;
    [SerializeField] Button mergeConfirmButton;
    [SerializeField] Button mergeCancelButton;
    [SerializeField] Text progressText;
    [SerializeField] RectTransform content;
    [SerializeField] Text emptyText;

    readonly List<CollectionRow> _rows = new();
    string _selectedId;
    bool _open;

    static readonly Color Accent = new(0.95f, 0.42f, 0.55f);

    void Start()
    {
        BindChrome();
        CacheRows();
        if (game != null)
            game.StateChanged += Refresh;
        Refresh();
    }

    void OnDestroy()
    {
        if (game != null)
            game.StateChanged -= Refresh;
    }

    void Update()
    {
        if (_open)
        {
            RefreshRows();
            RefreshMerge();
        }
    }

    public void Open()
    {
        _open = true;
        if (overlay != null)
        {
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
        }

        Refresh();
    }

    public void Close()
    {
        _open = false;
        if (workScreen != null)
            workScreen.Close();
        HideMergeConfirm();
        if (overlay != null)
            overlay.SetActive(false);
    }

    public void OpenWork()
    {
        if (!_open)
            Open();
        if (workScreen != null)
            workScreen.Open(_selectedId);
    }

    public void Select(string id)
    {
        // can select at 0
        if (game == null || !game.State.IsPhobiaDiscovered(id))
            return;
        _selectedId = id;
        Refresh();
    }

    public void Inspect(string id)
    {
        // inspect banner
        if (game == null || !game.State.IsPhobiaDiscovered(id))
            return;
        PhobiaDefinition def = game.Catalog != null ? game.Catalog.PhobiaById(id) : null;
        ClickerHud hud = GetComponent<ClickerHud>();
        if (hud != null)
            hud.ShowInspect(def);
    }

    void Refresh()
    {
        if (game == null)
            return;

        if (!string.IsNullOrEmpty(_selectedId) && !game.State.IsPhobiaDiscovered(_selectedId))
            _selectedId = null;

        ClickerCatalog catalog = game.Catalog;
        int total = 0;
        int unlocked = 0;
        int secrets = 0;
        if (catalog != null && catalog.phobias != null)
        {
            foreach (PhobiaDefinition def in catalog.phobias)
            {
                if (def == null || string.IsNullOrEmpty(def.id))
                    continue;
                if (def.IsSecret)
                {
                    if (game.State.IsPhobiaDiscovered(def.id))
                        secrets++;
                    continue;
                }

                total++;
                // counts even if copies are 0
                if (game.State.IsPhobiaDiscovered(def.id))
                    unlocked++;
            }
        }

        if (progressText != null)
        {
            progressText.text = secrets > 0
                ? $"{unlocked} / {total} unlocked  +{secrets} secret{(secrets == 1 ? "" : "s")}"
                : $"{unlocked} / {total} unlocked";
        }

        RefreshRows();
        RefreshMerge();

        if (emptyText != null)
            emptyText.gameObject.SetActive(total == 0);
    }

    void RefreshRows()
    {
        foreach (CollectionRow row in _rows)
        {
            if (row != null)
                row.Refresh(game, _selectedId, selectAtZero: true);
        }
    }

    void BindChrome()
    {
        if (openButton != null)
            openButton.onClick.AddListener(Open);
        if (closeButton != null)
            closeButton.onClick.AddListener(Close);
        if (workButton != null)
            workButton.onClick.AddListener(OpenWork);
        if (mergeButton != null)
            mergeButton.onClick.AddListener(ShowMergeConfirm);
        if (mergeConfirmButton != null)
            mergeConfirmButton.onClick.AddListener(ConfirmMerge);
        if (mergeCancelButton != null)
            mergeCancelButton.onClick.AddListener(HideMergeConfirm);
        HideMergeConfirm();

        if (overlay == null)
            Debug.LogError("CollectionScreen has no overlay in the scene.", this);
    }

    public void ShowMergeConfirm()
    {
        if (game == null || !game.CanMerge(_selectedId, out string reason))
        {
            if (game != null)
                game.TryMerge(_selectedId);
            return;
        }

        PhobiaDefinition def = game.Catalog.PhobiaById(_selectedId);
        MergeRules.TryNextRarity(def.rarity, out Rarity next);
        if (mergeConfirmMessage != null)
            mergeConfirmMessage.text = $"Merge {MergeRules.Cost} {def.Label} into a random {RarityStyle.Label(next)}?";
        if (mergeConfirm != null)
        {
            mergeConfirm.SetActive(true);
            mergeConfirm.transform.SetAsLastSibling();
        }
    }

    public void ConfirmMerge()
    {
        HideMergeConfirm();
        if (game != null)
            game.TryMerge(_selectedId);
    }

    public void HideMergeConfirm()
    {
        if (mergeConfirm != null)
            mergeConfirm.SetActive(false);
    }

    void RefreshMerge()
    {
        bool can = game != null && game.CanMerge(_selectedId, out _);
        if (mergeButton != null)
            mergeButton.interactable = can;
        if (mergeImage != null)
            mergeImage.color = can ? Accent : new Color(0.3f, 0.28f, 0.34f, 1f);
    }

    void CacheRows()
    {
        _rows.Clear();
        if (content == null)
            return;
        content.GetComponentsInChildren(true, _rows);
    }
}
