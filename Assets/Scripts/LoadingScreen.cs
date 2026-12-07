using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// first screen, fill the bar then open Title
public class LoadingScreen : MonoBehaviour
{
    public const string TitleSceneName = "Title";
    public const string AnimationSlotName = "RyanAnimation";

    [SerializeField] Image progressFill;
    [SerializeField] Text statusText;
    [Tooltip("Ryan's loading anim goes here")]
    [SerializeField] RectTransform ryanAnimation;
    [SerializeField] string titleSceneName = TitleSceneName;
    [SerializeField] float minimumSeconds = 1.5f;

    void Awake()
    {
        if (progressFill != null)
        {
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        }

        if (ryanAnimation == null)
            Debug.LogWarning("LoadingScreen: no RyanAnimation slot.", this);

        if (statusText != null)
            statusText.text = "Loading";
        SetProgress(0f);
    }

    void Start()
    {
        StartCoroutine(LoadTitle());
    }

    IEnumerator LoadTitle()
    {
        if (string.IsNullOrEmpty(titleSceneName))
            titleSceneName = TitleSceneName;

        if (!Application.CanStreamedLevelBeLoaded(titleSceneName))
        {
            Debug.LogError($"LoadingScreen: '{titleSceneName}' isn't in the build.", this);
            if (statusText != null)
                statusText.text = "Title scene missing";
            yield break;
        }

        var op = SceneManager.LoadSceneAsync(titleSceneName);
        if (op == null)
        {
            Debug.LogError($"LoadingScreen could not load '{titleSceneName}'.", this);
            yield break;
        }

        op.allowSceneActivation = false;
        var elapsed = 0f;
        while (op.progress < 0.9f && elapsed < 8f)
        {
            elapsed += Time.unscaledDeltaTime;
            SetProgress(DisplayedProgress(elapsed, op.progress));
            yield return null;
        }

        while (elapsed < minimumSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            SetProgress(Mathf.Clamp01(elapsed / minimumSeconds));
            yield return null;
        }

        SetProgress(1f);
        op.allowSceneActivation = true;
    }

    float DisplayedProgress(float elapsed, float loadProgress)
    {
        var timeT = minimumSeconds <= 0f ? 1f : Mathf.Clamp01(elapsed / minimumSeconds);
        var loadT = Mathf.Clamp01(loadProgress / 0.9f);
        return Mathf.Min(timeT, loadT);
    }

    void SetProgress(float value)
    {
        if (progressFill != null)
            progressFill.fillAmount = Mathf.Clamp01(value);
    }
}
