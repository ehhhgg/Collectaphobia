using UnityEditor;
using UnityEngine;

public static class PhobiaSaveMenu
{
    [MenuItem("Phobia/Clear Save Data")]
    public static void ClearSaveData()
    {
        if (!EditorUtility.DisplayDialog(
                "Clear Save Data",
                "This wipes Courage, collection, auto-clickers, missions, and ascension level.",
                "Clear",
                "Cancel"))
            return;

        SaveSystem.DeleteSavedData();
        AscensionSystem.DeleteSavedCount();

        if (Application.isPlaying)
        {
            SaveSystem save = Object.FindAnyObjectByType<SaveSystem>();
            if (save != null)
                save.ResetProgress();

            AscensionSystem ascension = Object.FindAnyObjectByType<AscensionSystem>();
            if (ascension != null)
                ascension.ClearProgress();
        }

        Debug.Log("Phobia save data cleared.");
    }
}
