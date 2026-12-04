
using UnityEngine;

public class FootstepSound : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float stepInterval = 0.42f;

    public AudioSource audioSource;
    public AudioClip footstepSound;

    private Player player;
    private float stepTimer;

    private void Awake()
    {
        player = GetComponentInParent<Player>();
        if (GetComponentInParent<PlayerFootstepVfx>() != null)
            enabled = false; // The distance-based emitter plays the shared footstep palette.
        stepTimer = stepInterval;
    }

    private void Update()
    {
        if (player == null || !player.IsMoving)
        {
            stepTimer = stepInterval;
            if (audioSource != null) audioSource.Stop();
            return;
        }

        stepTimer -= Time.deltaTime;
        if (stepTimer <= 0f)
        {
            PlayFootstep();
            stepTimer = stepInterval;
        }
    }

    public void PlayFootstep()
    {
        if (audioSource != null && footstepSound != null)
        {
            audioSource.clip = footstepSound;
            audioSource.Play();
        }
    }
}
