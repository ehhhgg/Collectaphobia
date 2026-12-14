using UnityEngine;

public class PopSound : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip popClip;
    [Tooltip("Play the pop every Nth ball. Set to 1 to pop on every ball.")]
    [SerializeField] private int ballsPerSound = 2;
    [SerializeField] private float cooldown = 0.6f;

    private int ballCount;
    private float nextPlayTime;

    public void RegisterBall()
    {
        if (audioSource == null || popClip == null)
            return;

        ballCount++;
        if (ballCount < ballsPerSound)
            return;

        ballCount = 0;

        if (Time.time < nextPlayTime)
            return;

        nextPlayTime = Time.time + cooldown;
        audioSource.PlayOneShot(popClip, GameAudio.SfxOutput);
    }
}
