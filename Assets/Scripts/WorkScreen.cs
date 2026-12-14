using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class WorkScreen : MonoBehaviour, IPhobiaRowHost
{
    [SerializeField] ClickerGame game;
    [Header("Scene UI")]
    [SerializeField] GameObject overlay;
    [SerializeField] Button closeButton;
    [SerializeField] Text statusText;
    [SerializeField] RectTransform content;
    [SerializeField] Text emptyText;
    [SerializeField] WorkJobOption[] jobs;

    readonly List<CollectionRow> _rows = new();
    string _selectedId;
    bool _open;

    static readonly Color Accent = new(0.95f, 0.42f, 0.55f);

    public bool IsOpen => _open;

    void Awake()
    {
        if (closeButton != null)
            closeButton.onClick.AddListener(Close);
    }

    void Start()
    {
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
            RefreshJobs();
    }

    public void Open(string selectedId = null)
    {
        _open = true;
        if (!string.IsNullOrEmpty(selectedId) && game != null && game.State.PhobiaCount(selectedId) > 0)
            _selectedId = selectedId;
        if (overlay != null)
        {
            overlay.SetActive(true);
            overlay.transform.SetAsLastSibling();
        }

        CacheRows();
        Refresh();
    }

    public void Close()
    {
        _open = false;
        if (overlay != null)
            overlay.SetActive(false);
    }

    public void Select(string id)
    {
        if (game == null || game.State.PhobiaCount(id) <= 0)
            return;
        _selectedId = id;
        Refresh();
    }

    public void Inspect(string id)
    {
        if (game == null || game.State.PhobiaCount(id) <= 0)
            return;
        PhobiaDefinition def = game.Catalog != null ? game.Catalog.PhobiaById(id) : null;
        ClickerHud hud = GetComponentInParent<ClickerHud>();
        if (hud != null)
            hud.ShowInspect(def);
    }

    public void OnJobPressed(string jobId)
    {
        if (game == null)
            return;

        MissionRecord jobMission = game.State.MissionForJob(jobId);
        if (jobMission != null && jobMission.IsComplete)
        {
            game.TryClaimMission(jobMission.phobiaId);
            return;
        }

        game.TryStartGather(_selectedId, jobId);
    }

    void Refresh()
    {
        if (game == null)
            return;

        ClickerCatalog catalog = game.Catalog;
        foreach (CollectionRow row in _rows)
        {
            if (row != null)
                row.Refresh(game, _selectedId, hideSecrets: true);
        }

        if (emptyText != null)
        {
            int total = catalog != null && catalog.phobias != null ? catalog.phobias.Length : 0;
            emptyText.gameObject.SetActive(total == 0);
        }

        RefreshJobs();
    }

    void RefreshJobs()
    {
        if (game == null)
            return;

        PhobiaDefinition def = game.Catalog != null ? game.Catalog.PhobiaById(_selectedId) : null;
        bool owned = def != null && game.State.PhobiaCount(_selectedId) > 0;
        if (!owned)
            _selectedId = null;

        MissionRecord selectedMission = game.State.MissionFor(_selectedId);
        ClickerCatalog catalog = game.Catalog;

        if (statusText != null)
        {
            if (def == null || !owned)
                statusText.text = "Select an unlocked phobia, then pick a job.";
            else if (selectedMission != null && selectedMission.IsComplete)
            {
                double payout = game.ScaleCourage(MissionRules.Reward((Rarity)selectedMission.rarity, selectedMission.collectedAtStart, selectedMission.missionId));
                statusText.text = $"{def.Label} is back.\nClaim +{Mathf.FloorToInt((float)payout)} Courage";
            }
            else if (selectedMission != null)
                statusText.text = $"{def.Label} is on {MissionRules.JobById(selectedMission.missionId).displayName}.\n{MissionRules.FormatRemaining(selectedMission.Remaining)} left";
            else
                statusText.text = $"{def.Label}  ·  {RarityStyle.Label(def.rarity)} ×{game.State.PhobiaCount(def.id)}\nPick a free job below.";
        }

        if (jobs == null)
            return;

        foreach (WorkJobOption option in jobs)
        {
            if (option == null)
                continue;

            JobDefinition job = MissionRules.JobById(option.jobId);
            MissionRecord jobMission = game.State.MissionForJob(job.id);
            PhobiaDefinition worker = jobMission != null && catalog != null ? catalog.PhobiaById(jobMission.phobiaId) : null;
            bool complete = jobMission != null && jobMission.IsComplete;
            bool canSend = owned && selectedMission == null && jobMission == null;
            double reward = owned
                ? game.PreviewGatherReward(_selectedId, job.id)
                : MissionRules.Reward(Rarity.Common, 1, job.id);

            if (option.titleText != null)
                option.titleText.text = job.displayName;
            if (option.durationText != null)
            {
                if (jobMission != null)
                    option.durationText.text = complete ? "DONE" : MissionRules.FormatRemaining(jobMission.Remaining);
                else
                    option.durationText.text = job.DurationLabel;
            }

            if (option.rewardText != null)
            {
                if (worker != null)
                    option.rewardText.text = worker.Label;
                else
                    option.rewardText.text = owned ? $"+{Mathf.FloorToInt((float)reward)}" : $"+{Mathf.FloorToInt((float)reward)} base";
            }

            if (option.sendLabel != null)
                option.sendLabel.text = complete ? "CLAIM" : "SEND";
            if (option.sendButton != null)
                option.sendButton.interactable = complete || canSend;
            if (option.sendImage != null)
                option.sendImage.color = complete || canSend ? Accent : new Color(0.3f, 0.28f, 0.34f, 1f);
            if (option.background != null)
            {
                option.background.color = jobMission != null
                    ? new Color(Accent.r, Accent.g, Accent.b, 0.28f)
                    : new Color(0.12f, 0.1f, 0.16f, 1f);
            }
        }
    }

    void CacheRows()
    {
        _rows.Clear();
        if (content == null)
            return;
        content.GetComponentsInChildren(true, _rows);
    }
}
