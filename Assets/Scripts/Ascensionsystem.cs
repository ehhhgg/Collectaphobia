using System;
using System.Collections.Generic;
using UnityEngine;

// before the save loads (offline courage)
[DefaultExecutionOrder(-50)]
public class AscensionSystem : MonoBehaviour
{
    const string CountKey = "AscensionCount";

    [SerializeField] ClickerGame game;
    [SerializeField] int totalPhobias;               // filled from the non-secret catalog
    [SerializeField] float bonusPerAscension = 0.5f; // +50% after the first

    public int Count { get; private set; }
    public bool HasAutoOpener => Count >= 1;
    // first one's the opener
    public float Multiplier => 1f + Mathf.Max(0, Count - 1) * bonusPerAscension;
    public float NextMultiplier => 1f + Count * bonusPerAscension;
    public long TotalClicks => game.State.TotalClicks;

    /// <summary>Raised when the collection becomes complete (and on launch if already complete).</summary>
    public event Action CollectionCompleted;

    int _lastOwned;

    void Awake()
    {
        if (game == null)
            game = FindAnyObjectByType<ClickerGame>();

        Count = PlayerPrefs.GetInt(CountKey, 0);
        totalPhobias = NonSecretCount(game != null ? game.Catalog : null);
        if (totalPhobias <= 0)
            Debug.LogWarning("AscensionSystem: catalog has no non-secret phobias.", this);
    }

    void Start()
    {
        _lastOwned = OwnedCount();

        game.StateChanged += OnStateChanged;

        if (IsComplete())
            CollectionCompleted?.Invoke();
    }

    void OnDestroy()
    {
        if (game != null)
            game.StateChanged -= OnStateChanged;
    }

    void OnStateChanged()
    {
        int owned = OwnedCount();
        bool justCompleted = owned != _lastOwned && IsComplete();
        _lastOwned = owned;

        if (justCompleted)
            CollectionCompleted?.Invoke();
    }

    int OwnedCount()
    {
        int owned = 0;
        ClickerCatalog catalog = game != null ? game.Catalog : null;
        foreach (KeyValuePair<string, int> pair in game.State.PhobiaCounts)
        {
            if (pair.Value <= 0)
                continue;
            PhobiaDefinition def = catalog != null ? catalog.PhobiaById(pair.Key) : null;
            if (def != null && def.IsSecret)
                continue;
            owned++;
        }

        return owned;
    }

    public bool IsComplete() => totalPhobias > 0 && OwnedCount() >= totalPhobias;

    public void Ascend()
    {
        if (!IsComplete())
            return;

        Count++;
        PlayerPrefs.SetInt(CountKey, Count);

        // Delete the saved game first so a fresh start is what loads next launch.
        SaveSystem.DeleteSavedData();
        game.ResetProgress(true); // true keeps tutorialComplete
        SaveSystem save = game.GetComponent<SaveSystem>();
        if (save != null)
            save.SaveNow(); // otherwise the tutorial plays again
        game.AfterSaveRestored();  // refresh the UI

        _lastOwned = 0;
        PlayerPrefs.Save();
    }

    public static void DeleteSavedCount()
    {
        PlayerPrefs.DeleteKey(CountKey);
        PlayerPrefs.Save();
    }

    // editor menu wipe, not an ascension
    public void ClearProgress()
    {
        Count = 0;
        DeleteSavedCount();
        if (game == null)
            return;

        _lastOwned = OwnedCount();
        game.RefreshAscension();
    }

    // skip secrets
    static int NonSecretCount(ClickerCatalog catalog)
    {
        if (catalog == null || catalog.phobias == null)
            return 0;

        int total = 0;
        foreach (PhobiaDefinition def in catalog.phobias)
        {
            if (def == null || string.IsNullOrEmpty(def.id) || def.IsSecret)
                continue;
            total++;
        }

        return total;
    }
}
