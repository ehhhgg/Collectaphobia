using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PhobiaReveal : MonoBehaviour
{
    [Header("Scene UI")]
    [SerializeField] GameObject overlay;
    [SerializeField] Text bannerText;
    [SerializeField] Text nameText;
    [SerializeField] Text rarityText;
    [SerializeField] Text artistText;
    [SerializeField] Text descriptionText;
    [SerializeField] RawImage modelView;
    [SerializeField] RawImage artView;
    [SerializeField] Button closeButton;
    [Header("Reveal Stage")]
    [SerializeField] Transform pivot;
    [SerializeField] Camera revealCamera;

    static readonly Color Accent = new(0.95f, 0.42f, 0.55f);

    readonly Queue<PhobiaDefinition> _queue = new();
    GameObject _model;
    bool _open;

    public bool IsOpen => _open;

    void Awake()
    {
        if (closeButton != null)
            closeButton.onClick.AddListener(Close);
        if (overlay != null)
            overlay.SetActive(false);
        else
            Debug.LogError("PhobiaReveal has no overlay in the scene.", this);

        if (pivot == null)
            Debug.LogError("PhobiaReveal has no RevealStage pivot in the scene.", this);

        BindModelView();
    }

    void Update()
    {
        if (pivot != null && _open)
            pivot.Rotate(0f, 48f * Time.deltaTime, 0f, Space.Self);
    }

    void OnDestroy()
    {
        TearDownModel();
    }

    public void Show(PhobiaDefinition def, bool firstUnlock = true)
    {
        if (def == null)
            return;

        BindModelView();

        if (_open && firstUnlock)
        {
            _queue.Enqueue(def);
            return;
        }

        Display(def, firstUnlock ? UnlockBanner(def) : "INSPECT");
    }

    public void ShowMerge(PhobiaDefinition def, bool firstUnlock)
    {
        if (def == null)
            return;

        BindModelView();
        Display(def, firstUnlock ? UnlockBanner(def) : "MERGE RESULT");
    }

    public void Close()
    {
        TearDownModel();
        if (_queue.Count > 0)
        {
            Display(_queue.Dequeue(), "NEW PHOBIA");
            return;
        }

        _open = false;
        if (overlay != null)
            overlay.SetActive(false);
    }

    static string UnlockBanner(PhobiaDefinition def)
    {
        return def != null && def.IsSecret ? "SECRET PHOBIA" : "NEW PHOBIA";
    }

    void Display(PhobiaDefinition def, string banner)
    {
        if (overlay == null)
            return;

        _open = true;
        overlay.SetActive(true);
        overlay.transform.SetAsLastSibling();

        if (bannerText != null)
        {
            bannerText.text = banner;
            bannerText.color = Accent;
        }

        if (nameText != null)
        {
            nameText.text = def.Label;
            nameText.color = Color.white;
        }

        if (rarityText != null)
        {
            rarityText.text = RarityStyle.Label(def.rarity);
            rarityText.color = RarityStyle.Color(def.rarity);
        }

        if (artistText != null)
        {
            bool hasArtist = !string.IsNullOrWhiteSpace(def.artist);
            artistText.gameObject.SetActive(hasArtist);
            artistText.text = hasArtist ? $"Art by {def.artist.Trim()}" : "";
        }

        if (descriptionText != null)
        {
            bool hasDescription = !string.IsNullOrWhiteSpace(def.description);
            descriptionText.gameObject.SetActive(hasDescription);
            descriptionText.text = hasDescription ? def.description.Trim() : "";
        }

        if (artView != null)
        {
            bool hasArt = def.art != null;
            artView.gameObject.SetActive(hasArt);
            artView.texture = def.art;
        }

        SpawnModel(def);
    }

    void SpawnModel(PhobiaDefinition def)
    {
        TearDownModel();
        if (def.prefab == null || pivot == null)
            return;

        _model = Instantiate(def.prefab, pivot);
        _model.name = def.Label;
        foreach (Collider col in _model.GetComponentsInChildren<Collider>())
            col.enabled = false;

        FitToView(_model);
    }

    void TearDownModel()
    {
        if (_model == null)
            return;
        Destroy(_model);
        _model = null;
        if (pivot != null)
            pivot.localRotation = Quaternion.identity;
    }

    static void FitToView(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return;

        Bounds bounds = Encapsulate(renderers);
        float extent = Mathf.Max(bounds.size.x, bounds.size.y, 0.01f);
        go.transform.localScale *= 1.1f / extent;

        bounds = Encapsulate(go.GetComponentsInChildren<Renderer>());
        Transform parent = go.transform.parent;
        if (parent == null)
            return;
        go.transform.position += parent.position - bounds.center;
    }

    static Bounds Encapsulate(Renderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    void BindModelView()
    {
        if (modelView == null || revealCamera == null || revealCamera.targetTexture == null)
            return;
        modelView.texture = revealCamera.targetTexture;
    }
}
