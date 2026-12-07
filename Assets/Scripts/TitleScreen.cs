using UnityEngine;
using UnityEngine.SceneManagement;

public class TitleScreen : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "SampleScene";

    // Play button loads SampleScene.
    public void ContinueToClicker()
    {
        if (string.IsNullOrEmpty(gameSceneName))
            gameSceneName = "SampleScene";

        if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            Debug.LogError($"TitleScreen could not open '{gameSceneName}'. Add it to the build.", this);
            return;
        }

        SceneManager.LoadScene(gameSceneName);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}