using UnityEngine;
using UnityEngine.UI;

public class ClickerTutorial : MonoBehaviour
{
    [SerializeField] ClickerGame game;
    [SerializeField] ClickerHud hud;
    [SerializeField] SaveSystem save;
    [SerializeField] GameObject[] steps;
    [SerializeField] AutoClickerShopRow[] shopRows;
    [SerializeField] float readableSeconds = 5f;

    int _step;
    bool _playing;
    bool _waitingForCapsule;
    bool _waitingForShop;
    bool _finishRequested;
    long _clicks;
    int _untilRelic;
    int _phobias;
    float _shownAt;

    void Awake()
    {
        if (game == null)
            game = GetComponentInParent<ClickerGame>();
        if (hud == null)
            hud = GetComponentInParent<ClickerHud>();
        if (save == null)
            save = GetComponentInParent<SaveSystem>();
    }

    void Start()
    {
        HideAll();
        if (game == null)
            return;

        game.StateChanged += OnStateChanged;
        HookShop();
        // A fresh save has no progress and the flag is still false. Older saves set the flag on load.
        if (!game.State.TutorialComplete && !game.State.HasProgress())
            Begin();
    }

    void OnDestroy()
    {
        if (game != null)
            game.StateChanged -= OnStateChanged;
    }

    void Update()
    {
        if (!_playing || game == null)
            return;

        if (_waitingForCapsule)
        {
            if (CapsuleSpawned())
                Show(3);
            return;
        }

        if (_waitingForShop)
        {
            if (ShopLit())
                Show(5);
            return;
        }

        if (_step != 5)
            return;

        // Keep the last step on screen while a reveal covers it, then for long enough to read.
        if (hud != null && hud.IsRevealOpen)
        {
            _shownAt = Time.unscaledTime;
            return;
        }

        if (Time.unscaledTime - _shownAt >= readableSeconds)
            _finishRequested = true;
    }

    void LateUpdate()
    {
        if (!_finishRequested)
            return;

        _finishRequested = false;
        if (_playing && _step == 5)
            Finish();
    }

    void OnStateChanged()
    {
        if (game == null || game.State.TutorialComplete)
            return;

        // A wiped save drops the click count. Start over instead of continuing a stale step.
        var wiped = _clicks > 0 && game.State.TotalClicks < _clicks;
        if (!_playing || wiped)
        {
            if (!game.State.HasProgress())
                Begin();
            return;
        }

        if (_waitingForCapsule)
        {
            if (CapsuleSpawned())
                Show(3);
            return;
        }

        if (_waitingForShop)
        {
            if (ShopLit())
                Show(5);
            return;
        }

        switch (_step)
        {
            case 1:
                if (game.State.TotalClicks > _clicks)
                    Show(2);
                break;
            case 2:
                if (game.State.TotalClicks > _clicks && game.State.ClicksUntilRelic != _untilRelic)
                {
                    // The bar moves long before a capsule exists. Keep this prompt hidden until one spawns.
                    if (CapsuleSpawned())
                        Show(3);
                    else
                        WaitForCapsule();
                }
                break;
            case 3:
                if (CountPhobias() > _phobias)
                    Show(4);
                break;
            case 4:
                if (game.State.TotalClicks > _clicks || CountPhobias() > _phobias)
                {
                    if (ShopLit())
                        Show(5);
                    else
                        WaitForShop();
                }
                break;
        }
    }

    void Begin()
    {
        _playing = true;
        _waitingForCapsule = false;
        _waitingForShop = false;
        if (hud != null)
            hud.SuppressHint(true);
        Show(1);
    }

    void Show(int step)
    {
        _waitingForCapsule = false;
        _waitingForShop = false;
        _finishRequested = false;
        _step = step;
        _clicks = game.State.TotalClicks;
        _untilRelic = game.State.ClicksUntilRelic;
        _phobias = CountPhobias();
        _shownAt = Time.unscaledTime;

        if (steps == null)
            return;

        for (var i = 0; i < steps.Length; i++)
        {
            if (steps[i] != null)
                steps[i].SetActive(i == step - 1);
        }
    }

    void WaitForCapsule()
    {
        _waitingForCapsule = true;
        _waitingForShop = false;
        _step = 0;
        HideAll();
    }

    void WaitForShop()
    {
        _waitingForCapsule = false;
        _waitingForShop = true;
        _step = 0;
        HideAll();
    }

    void Finish()
    {
        _playing = false;
        _waitingForCapsule = false;
        _waitingForShop = false;
        _step = 0;
        HideAll();
        if (hud != null)
            hud.SuppressHint(false);

        if (game == null || game.State.TutorialComplete)
            return;

        game.State.TutorialComplete = true;
        if (save != null)
            save.SaveNow();
    }

    void HideAll()
    {
        if (steps == null)
            return;

        for (var i = 0; i < steps.Length; i++)
        {
            if (steps[i] != null)
                steps[i].SetActive(false);
        }
    }

    void HookShop()
    {
        if (shopRows == null)
            return;

        for (var i = 0; i < shopRows.Length; i++)
        {
            var row = shopRows[i];
            if (row == null || row.buyButton == null)
                continue;
            row.buyButton.onClick.AddListener(OnShopPressed);
        }
    }

    void OnShopPressed()
    {
        // The buy runs in this same click. LateUpdate records the step after that.
        if (_playing && _step == 5)
            _finishRequested = true;
    }

    bool CapsuleSpawned()
    {
        return game != null && game.PendingCount > 0;
    }

    bool ShopLit()
    {
        if (shopRows == null || game == null || game.Catalog == null)
            return false;

        for (var i = 0; i < shopRows.Length; i++)
        {
            var row = shopRows[i];
            if (row == null)
                continue;

            var def = game.Catalog.AutoById(row.autoId);
            if (def == null)
                continue;

            var cost = GameState.CostFor(def, game.State.AutoCount(def.id));
            if (game.State.Courage >= cost)
                return true;
        }

        return false;
    }

    int CountPhobias()
    {
        var total = 0;
        foreach (var count in game.State.PhobiaCounts.Values)
            total += count;
        return total;
    }
}
