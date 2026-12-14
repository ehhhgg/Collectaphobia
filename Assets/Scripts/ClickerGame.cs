using System;
using UnityEngine;

public class ClickerGame : MonoBehaviour
{
    [SerializeField] ClickerWorld world;
    [SerializeField] ClickerHud hud;
    [SerializeField] ClickerCatalog catalog;
    [SerializeField] LeverSound leverSound;

    [NonSerialized] public readonly GameState State = new();
    public ClickerCatalog Catalog => catalog;
    public int PendingCount => world != null ? world.PendingCount : 0;

    float _autoBank;
    string _missionReadyToastId;
    AscensionSystem _ascension;

    public event System.Action StateChanged;

    void Awake()
    {
        State.ClicksUntilRelic = RollRelicThreshold();
        _ascension = FindAnyObjectByType<AscensionSystem>();
        if (world != null)
            world.CapsuleOpened += CollectCapsule;
    }

    void OnDestroy()
    {
        if (world != null)
            world.CapsuleOpened -= CollectCapsule;
    }

    void Start()
    {
        RefreshAscension();
        Notify();
    }

    void Update()
    {
        TickMissions();

        float cps = State.ClicksPerSecond(catalog);
        if (cps <= 0f)
            return;

        _autoBank += cps * Time.deltaTime;
        while (_autoBank >= 1f)
        {
            _autoBank -= 1f;
            RegisterClick();
        }
    }

    public void ManualClick()
    {
        if (hud != null && hud.IsRevealOpen)
            return;

        if (world != null && world.TryOpenBall(out PhobiaDefinition def) && def != null)
        {
            CollectCapsule(def);
            return;
        }

        if (leverSound != null)
            leverSound.RegisterClick();

        RegisterClick();
        hud.SpawnClickPopup();
    }

    public double GrantOfflineCourage(double seconds)
    {
        if (seconds <= 0d)
            return 0d;

        float cps = State.ClicksPerSecond(catalog);
        if (cps <= 0f)
            return 0d;

        double exact = cps * seconds;
        double gained = Math.Floor(exact);
        double paid = ScaleCourage(gained);
        State.Courage += paid;
        _autoBank += (float)(exact - gained);
        return paid;
    }

    public void AfterSaveRestored()
    {
        RefreshAscension();
        Notify();
        SecretPickup.RefreshAll(this);
    }

    public void ResetProgress(bool keepTutorial = false)
    {
        _autoBank = 0f;
        _missionReadyToastId = null;
        State.Clear();
        // true keeps the tutorial finished
        if (keepTutorial)
            State.TutorialComplete = true;
        State.ClicksUntilRelic = RollRelicThreshold();
        if (world != null)
            world.ClearDrops();

        RefreshAscension();
        Notify();
        SecretPickup.RefreshAll(this);
    }

    public void RefreshAscension()
    {
        if (_ascension == null)
            _ascension = FindAnyObjectByType<AscensionSystem>();
        if (world != null)
            world.AutoOpen = _ascension != null && _ascension.HasAutoOpener;
    }

    public bool AutoOpensCapsules => world != null && world.AutoOpen;

    void CollectCapsule(PhobiaDefinition def)
    {
        bool firstTime = !State.IsPhobiaDiscovered(def.id);
        State.AddPhobia(def.id, def.rarity);
        if (firstTime)
            hud.ShowFirstUnlock(def);
        else
            hud.ShowRelicToast(def);
        Notify();
    }

    public bool TryCollectSecret(string phobiaId)
    {
        if (catalog == null || string.IsNullOrEmpty(phobiaId))
            return false;

        PhobiaDefinition def = catalog.PhobiaById(phobiaId);
        if (def == null || !def.IsSecret)
            return false;
        if (State.PhobiaCount(def.id) > 0)
            return false;

        State.AddPhobia(def.id, def.rarity);
        if (hud != null)
            hud.ShowFirstUnlock(def);
        Notify();
        SecretPickup.RefreshAll(this);
        return true;
    }

    public int GrantNonSecretPhobias()
    {
        if (catalog == null || catalog.phobias == null)
            return 0;

        int granted = 0;
        for (int i = 0; i < catalog.phobias.Length; i++)
        {
            PhobiaDefinition def = catalog.phobias[i];
            if (def == null || string.IsNullOrEmpty(def.id) || def.IsSecret)
                continue;

            State.AddPhobia(def.id, def.rarity);
            granted++;
        }

        if (granted > 0)
            Notify();

        return granted;
    }

    public bool TryBuy(string autoId)
    {
        AutoClickerDefinition def = catalog.AutoById(autoId);
        if (def == null)
            return false;

        int cost = GameState.CostFor(def, State.AutoCount(def.id));
        if (State.Courage < cost)
            return false;

        State.Courage -= cost;
        State.AddAuto(def.id);
        Notify();
        return true;
    }

    public bool TryStartGather(string phobiaId, string jobId = null)
    {
        if (catalog == null || string.IsNullOrEmpty(phobiaId))
            return false;

        PhobiaDefinition def = catalog.PhobiaById(phobiaId);
        if (def == null || def.IsSecret || State.PhobiaCount(phobiaId) <= 0)
            return false;
        JobDefinition job = MissionRules.JobById(jobId);
        if (State.IsPhobiaOnMission(phobiaId))
            return false;
        if (State.MissionForJob(job.id) != null)
            return false;
        if (State.Missions.Count >= MissionRules.MaxConcurrent)
            return false;
        State.Missions.Add(new MissionRecord
        {
            missionId = job.id,
            phobiaId = phobiaId,
            startedUtcTicks = DateTime.UtcNow.Ticks,
            durationSeconds = (float)job.duration.TotalSeconds,
            collectedAtStart = State.PhobiaCount(phobiaId),
            rarity = (int)def.rarity
        });
        Notify();
        return true;
    }

    public bool TryClaimMission(string phobiaId)
    {
        MissionRecord mission = State.MissionFor(phobiaId);
        if (mission == null || !mission.IsComplete)
            return false;

        double reward = ScaleCourage(MissionRules.Reward((Rarity)mission.rarity, mission.collectedAtStart, mission.missionId));
        State.Courage += reward;
        State.Missions.Remove(mission);
        if (_missionReadyToastId == phobiaId)
            _missionReadyToastId = null;

        PhobiaDefinition def = catalog != null ? catalog.PhobiaById(phobiaId) : null;
        string name = def != null ? def.Label : "Phobia";
        if (hud != null)
            hud.ShowToast($"{name} gathered  +{FormatCourage(reward)} Courage", RarityStyle.Color((Rarity)mission.rarity), 2.4f);
        Notify();
        return true;
    }

    public bool CanMerge(string phobiaId, out string reason)
    {
        reason = "";
        if (catalog == null || string.IsNullOrEmpty(phobiaId))
        {
            reason = "Select an unlocked phobia to merge.";
            return false;
        }

        PhobiaDefinition def = catalog.PhobiaById(phobiaId);
        if (def == null || State.PhobiaCount(phobiaId) <= 0)
        {
            reason = "Select an unlocked phobia to merge.";
            return false;
        }

        if (def.IsSecret)
        {
            reason = "Secret phobias cannot be merged.";
            return false;
        }

        if (!MergeRules.TryNextRarity(def.rarity, out Rarity next))
        {
            reason = "Legendary phobias cannot be merged.";
            return false;
        }

        if (State.IsPhobiaOnMission(phobiaId))
        {
            reason = $"{def.Label} is working. Claim or wait first.";
            return false;
        }

        if (State.PhobiaCount(phobiaId) < MergeRules.Cost)
        {
            reason = $"Need {MergeRules.Cost} copies to merge.";
            return false;
        }

        if (!catalog.HasPhobiaOf(next))
        {
            reason = $"No {RarityStyle.Label(next)} phobias in the catalog.";
            return false;
        }

        return true;
    }

    public bool TryMerge(string phobiaId)
    {
        if (!CanMerge(phobiaId, out string reason))
        {
            if (hud != null && !string.IsNullOrEmpty(reason))
                hud.ShowToast(reason, new Color(0.95f, 0.42f, 0.55f));
            return false;
        }

        PhobiaDefinition source = catalog.PhobiaById(phobiaId);
        if (!MergeRules.TryNextRarity(source.rarity, out Rarity next))
            return false;

        PhobiaDefinition result = catalog.RandomPhobiaOfExact(next);
        if (result == null)
            return false;

        bool firstTime = !State.IsPhobiaDiscovered(result.id);
        if (!State.TrySpendPhobias(phobiaId, source.rarity, MergeRules.Cost))
            return false;

        State.AddPhobia(result.id, result.rarity);
        if (hud != null)
            hud.ShowMergeResult(result, firstTime);

        Notify();
        return true;
    }

    public double PreviewGatherReward(string phobiaId, string jobId = null)
    {
        if (catalog == null)
            return 0d;
        PhobiaDefinition def = catalog.PhobiaById(phobiaId);
        if (def == null)
            return 0d;
        return ScaleCourage(MissionRules.Reward(def.rarity, State.PhobiaCount(phobiaId), jobId));
    }

    void TickMissions()
    {
        MissionRecord ready = State.FirstCompletableMission();
        if (ready == null)
        {
            _missionReadyToastId = null;
            return;
        }

        if (_missionReadyToastId == ready.phobiaId)
            return;

        _missionReadyToastId = ready.phobiaId;
        if (hud != null)
            hud.ShowToast("Job complete  ·  open Work", new Color(0.95f, 0.42f, 0.55f), 2.4f);
        Notify();
    }

    static string FormatCourage(double value)
    {
        if (value < 1000d)
            return Mathf.FloorToInt((float)value).ToString();
        if (value < 1_000_000d)
            return $"{value / 1000d:0.0}K";
        return $"{value / 1_000_000d:0.00}M";
    }

    // bake the multiplier in here
    public double ScaleCourage(double amount)
    {
        if (amount <= 0d)
            return 0d;
        if (_ascension == null)
            _ascension = FindAnyObjectByType<AscensionSystem>();
        if (_ascension == null)
            return amount;
        return amount * _ascension.Multiplier;
    }

    void RegisterClick()
    {
        State.Courage += ScaleCourage(1d);
        State.TotalClicks += 1;
        State.ClicksUntilRelic -= 1;

        if (State.ClicksUntilRelic <= 0)
            DropRelic();

        Notify();
    }

    void DropRelic()
    {
        Rarity rarity = RollRarity();
        State.ClicksUntilRelic = RollRelicThreshold();
        PhobiaDefinition def = catalog != null ? catalog.RandomPhobiaOf(rarity) : null;
        if (def != null)
            world.StorePhobia(def);
    }

    static int RollRelicThreshold()
    {
        return UnityEngine.Random.Range(8, 16);
    }

    static Rarity RollRarity()
    {
        float roll = UnityEngine.Random.value;
        if (roll < 0.02f)
            return Rarity.Legendary;
        if (roll < 0.08f)
            return Rarity.Epic;
        if (roll < 0.20f)
            return Rarity.Rare;
        if (roll < 0.45f)
            return Rarity.Uncommon;
        return Rarity.Common;
    }

    void Notify() => StateChanged?.Invoke();
}