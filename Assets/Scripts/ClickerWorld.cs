using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class ClickerWorld : MonoBehaviour
{
    const float TargetAspect = 9f / 16f;
    const float ShelfBallScale = 0.32f;
    const int MaxOpenedOnShelf = 5;
    const int ShelfColumns = 5;
    const int MaxSealedOnShelf = ShelfColumns;
    const int MaxBankFlights = 10;

    [SerializeField] Camera playCamera;
    [SerializeField] Transform dropOrigin;
    [SerializeField] Transform shelf;
    [SerializeField] ClickerCatalog catalog;
    [SerializeField] PhobiaBall ballPrefab;
    [SerializeField] MachineAnimatiorScript machineAnimatior;
    [SerializeField] RectTransform bankTarget;
    [SerializeField] PopSound popSound;

    readonly List<GameObject> _shelfItems = new();
    readonly List<PhobiaBall> _sealedBalls = new();
    readonly Queue<PhobiaDefinition> _bank = new();
    readonly List<GameObject> _bankVisuals = new();
    Transform[] _shelfKeep;
    int _nextSlot;

    public bool AutoOpen { get; set; }
    public event System.Action<PhobiaDefinition> CapsuleOpened;

    public int PendingCount
    {
        get
        {
            int count = _bank.Count;
            for (int i = 0; i < _sealedBalls.Count; i++)
            {
                if (_sealedBalls[i] != null)
                    count++;
            }

            return count;
        }
    }

    int SealedCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < _sealedBalls.Count; i++)
            {
                if (_sealedBalls[i] != null)
                    count++;
            }

            return count;
        }
    }

    void Awake()
    {
        // plank's already in the scene
        if (shelf == null)
            return;

        _shelfKeep = new Transform[shelf.childCount];
        for (int i = 0; i < shelf.childCount; i++)
            _shelfKeep[i] = shelf.GetChild(i);
    }

    void Update()
    {
        FitViewport();
    }

    public void ClearDrops()
    {
        StopAllCoroutines();

        // also kill ones that are opening
        PhobiaBall[] balls = GetComponentsInChildren<PhobiaBall>(true);
        for (int i = 0; i < balls.Length; i++)
        {
            if (balls[i] != null)
                Destroy(balls[i].gameObject);
        }

        if (shelf != null)
        {
            for (int i = shelf.childCount - 1; i >= 0; i--)
            {
                Transform child = shelf.GetChild(i);
                if (IsShelfFixture(child))
                    continue;
                Destroy(child.gameObject);
            }
        }

        _shelfItems.Clear();
        _sealedBalls.Clear();
        _bank.Clear();
        _bankVisuals.Clear();
        _nextSlot = 0;
    }

    bool IsShelfFixture(Transform child)
    {
        if (_shelfKeep == null)
            return false;

        for (int i = 0; i < _shelfKeep.Length; i++)
        {
            if (_shelfKeep[i] == child)
                return true;
        }

        return false;
    }

    public void StorePhobia(PhobiaDefinition def)
    {
        if (ballPrefab == null || def == null)
            return;

        if (machineAnimatior != null)
            machineAnimatior.PlayAnim();

        if (popSound != null)
            popSound.RegisterBall();

        if (SealedCount >= MaxSealedOnShelf)
        {
            _bank.Enqueue(def);
            if (_bankVisuals.Count < MaxBankFlights)
                StartCoroutine(BankFlight(def));
        }
        else
        {
            StartCoroutine(BallFlight(def));
        }
    }

    public bool TryOpenBall(out PhobiaDefinition def)
    {
        def = null;
        if (playCamera == null || Pointer.current == null)
            return false;

        Ray ray = playCamera.ScreenPointToRay(Pointer.current.position.ReadValue());
        PhobiaBall hit = null;
        float best = float.MaxValue;
        foreach (PhobiaBall ball in _sealedBalls)
        {
            if (ball == null || !ball.CanOpen)
                continue;
            if (!ball.TryHit(ray, out float distance) || distance >= best)
                continue;
            hit = ball;
            best = distance;
        }

        if (hit == null)
            return false;

        def = DefinitionFor(hit);
        StartCoroutine(OpenBall(hit, def));
        return true;
    }

    void OpenSealed(PhobiaBall ball)
    {
        PhobiaDefinition def = DefinitionFor(ball);
        StartCoroutine(OpenBall(ball, def));
        if (def != null)
            CapsuleOpened?.Invoke(def);
    }

    PhobiaDefinition DefinitionFor(PhobiaBall ball)
    {
        PhobiaDefinition def = catalog != null ? catalog.PhobiaById(ball.ContainedId) : null;
        if (def == null && catalog != null)
            def = catalog.RandomPhobiaOf(ball.ContainedRarity);
        return def;
    }

    IEnumerator BallFlight(PhobiaDefinition def)
    {
        Vector3 start = dropOrigin != null ? dropOrigin.position : transform.position;
        Vector3 slot = NextShelfSlot();
        PhobiaBall ball = Instantiate(ballPrefab, start, Quaternion.identity, transform);
        ball.name = "PhobiaBall";
        ball.Setup(def);
        _shelfItems.Add(ball.gameObject);
        _sealedBalls.Add(ball);

        Vector3 from = ball.transform.position;
        Vector3 startScale = Vector3.one * 0.7f;
        Vector3 landScale = Vector3.one * ShelfBallScale;
        ball.transform.localScale = startScale;

        float t = 0f;
        while (t < 1f && ball != null)
        {
            t += Time.deltaTime / 0.45f;
            float u = Mathf.SmoothStep(0f, 1f, t);
            Vector3 mid = Vector3.Lerp(from, slot, u);
            mid.y += Mathf.Sin(u * Mathf.PI) * 0.8f;
            ball.transform.position = mid;
            ball.transform.localScale = Vector3.Lerp(startScale, landScale, u);
            ball.transform.Rotate(0f, 220f * Time.deltaTime, 0f);
            yield return null;
        }

        if (ball == null)
            yield break;

        ball.transform.SetParent(shelf, true);
        ball.transform.position = slot;
        ball.transform.localScale = landScale;
        ball.MarkLanded();
        if (AutoOpen)
            OpenSealed(ball);
    }

    IEnumerator BankFlight(PhobiaDefinition def)
    {
        Vector3 start = dropOrigin != null ? dropOrigin.position : transform.position;
        PhobiaBall ball = Instantiate(ballPrefab, start, Quaternion.identity, transform);
        ball.name = "BankedBall";
        ball.Setup(def);
        foreach (Collider col in ball.GetComponentsInChildren<Collider>())
            col.enabled = false;

        _bankVisuals.Add(ball.gameObject);

        Vector3 from = ball.transform.position;
        Vector3 startScale = Vector3.one * 0.55f;
        ball.transform.localScale = startScale;

        float t = 0f;
        while (t < 1f && ball != null)
        {
            t += Time.deltaTime / 0.5f;
            float u = Mathf.SmoothStep(0f, 1f, t);
            Vector3 mid = Vector3.Lerp(from, BankTargetPoint(), u);
            mid.y += Mathf.Sin(u * Mathf.PI) * 0.22f;
            ball.transform.position = mid;
            ball.transform.localScale = Vector3.Lerp(startScale, Vector3.one * 0.08f, u * u);
            ball.transform.Rotate(0f, 320f * Time.deltaTime, 0f);
            yield return null;
        }

        if (ball != null)
        {
            _bankVisuals.Remove(ball.gameObject);
            Destroy(ball.gameObject);
        }
        else
        {
            _bankVisuals.RemoveAll(go => go == null);
        }
    }

    Vector3 BankTargetPoint()
    {
        Vector3 depth = dropOrigin != null ? dropOrigin.position : transform.position;
        if (playCamera == null)
            return depth + Vector3.up * 1.4f;

        Vector3 screen;
        if (bankTarget != null)
        {
            Vector3[] corners = new Vector3[4];
            bankTarget.GetWorldCorners(corners);
            screen = playCamera.WorldToScreenPoint((corners[0] + corners[2]) * 0.5f);
        }
        else
        {
            Rect view = playCamera.pixelRect;
            screen = new Vector3(view.x + view.width * 0.72f, view.y + view.height * 0.84f, 0f);
        }

        Ray ray = playCamera.ScreenPointToRay(screen);
        Plane plane = new Plane(-playCamera.transform.forward, depth);
        if (plane.Raycast(ray, out float enter))
            return ray.GetPoint(enter);

        return depth + Vector3.up * 1.4f;
    }

    IEnumerator OpenBall(PhobiaBall ball, PhobiaDefinition def)
    {
        Vector3 slot = ball.transform.position;
        _sealedBalls.Remove(ball);
        _shelfItems.Remove(ball.gameObject);
        TryFlushBank();

        GameObject relic = null;
        Vector3 fullScale = Vector3.one;
        Vector3 sit = slot;
        if (def != null && def.prefab != null)
        {
            relic = Instantiate(def.prefab, slot, def.prefab.transform.rotation, shelf);
            relic.name = def.Label;
            sit = SitOnShelf(relic, slot);
            fullScale = relic.transform.localScale;
            relic.transform.localScale = Vector3.zero;
            relic.transform.position = sit;
            _shelfItems.Add(relic);
        }

        float t = 0f;
        Vector3 startScale = ball.transform.localScale;
        while (t < 0.28f)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / 0.28f);
            if (ball != null)
                ball.transform.localScale = Vector3.Lerp(startScale, Vector3.zero, Mathf.Clamp01(u * 2.2f));
            if (relic != null)
            {
                float pop = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.2f) / 0.8f));
                relic.transform.localScale = fullScale * pop;
                relic.transform.position = sit + Vector3.up * (Mathf.Sin(pop * Mathf.PI) * 0.35f);
            }

            yield return null;
        }

        if (ball != null)
            Destroy(ball.gameObject);

        if (relic != null)
        {
            relic.transform.position = sit;
            relic.transform.localScale = fullScale;
        }

        TrimOpenedPhobias();
    }

    Vector3 NextShelfSlot()
    {
        int col = _nextSlot % ShelfColumns;
        _nextSlot++;
        return shelf.TransformPoint(new Vector3((col - 2) * 0.52f, 0.22f, 0f));
    }

    Vector3 SitOnShelf(GameObject go, Vector3 xz)
    {
        go.transform.position = xz;
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return xz;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        float surface = ShelfSurfaceY();
        go.transform.position += Vector3.up * (surface - bounds.min.y);
        return go.transform.position;
    }

    float ShelfSurfaceY()
    {
        if (shelf == null)
            return 0f;

        Renderer plank = shelf.GetComponentInChildren<Renderer>();
        if (plank != null)
            return plank.bounds.max.y;

        return shelf.position.y;
    }

    void TrimOpenedPhobias()
    {
        int opened = 0;
        for (int i = 0; i < _shelfItems.Count; i++)
        {
            if (IsOpenedPhobia(_shelfItems[i]))
                opened++;
        }

        int iOldest = 0;
        while (opened > MaxOpenedOnShelf)
        {
            while (iOldest < _shelfItems.Count && !IsOpenedPhobia(_shelfItems[iOldest]))
                iOldest++;
            if (iOldest >= _shelfItems.Count)
                break;

            GameObject oldest = _shelfItems[iOldest];
            _shelfItems.RemoveAt(iOldest);
            opened--;
            if (oldest != null)
                StartCoroutine(DespawnShelfItem(oldest));
        }
    }

    static bool IsOpenedPhobia(GameObject item)
    {
        return item != null && item.GetComponent<PhobiaBall>() == null;
    }

    IEnumerator DespawnShelfItem(GameObject go)
    {
        Vector3 start = go.transform.localScale;
        float t = 0f;
        while (t < 0.2f && go != null)
        {
            t += Time.deltaTime;
            go.transform.localScale = Vector3.Lerp(start, Vector3.zero, t / 0.2f);
            yield return null;
        }

        if (go != null)
            Destroy(go);
    }

    void TryFlushBank()
    {
        while (_bank.Count > 0 && SealedCount < MaxSealedOnShelf)
            StartCoroutine(BallFlight(_bank.Dequeue()));
    }

    void FitViewport()
    {
        if (playCamera == null)
            return;

        float window = (float)Screen.width / Mathf.Max(1, Screen.height);
        Rect rect;
        if (window > TargetAspect)
        {
            float width = TargetAspect / window;
            rect = new Rect((1f - width) * 0.5f, 0f, width, 1f);
        }
        else
        {
            float height = window / TargetAspect;
            rect = new Rect(0f, (1f - height) * 0.5f, 1f, height);
        }

        playCamera.rect = rect;
    }
}
