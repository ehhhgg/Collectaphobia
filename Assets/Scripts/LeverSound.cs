using UnityEngine;

public class LeverSound : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip leverClip;

    public void Play()
    {
        if (audioSource == null || leverClip == null)
            return;

        audioSource.PlayOneShot(leverClip, GameAudio.SfxOutput);
    }
}
