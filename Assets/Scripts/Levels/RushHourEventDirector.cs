using UnityEngine;

/// <summary>
/// Triggers 5 scheduled TableRushWave surges during Rush-hour (at 20s, 48s, 76s, 104s, 132s),
/// granting +2 coins per delivered bowl for 15s and clamping the bonus back to 0 when the shift ends.
/// </summary>
public sealed class RushHourEventDirector : MonoBehaviour
{
    private static readonly float[] DefaultWaveStartSeconds = { 20f, 48f, 76f, 104f, 132f };

    [SerializeField] private float[] waveStartSeconds = { 20f, 48f, 76f, 104f, 132f };
    [SerializeField, Min(1f)] private float waveDuration = 15f;
    [SerializeField, Min(1)] private int bonusPerBowl = 2;
    [SerializeField, Min(0)] private int burstStacks = 2;
    [SerializeField, Min(1)] private int minBurstBowlCount = 3;
    [SerializeField] private AudioClip rushBellClip;

    [Header("Scene References")]
    [SerializeField] private CountDownTime shiftTimer;
    [SerializeField] private BowlSpawn bowlSpawn;
    [SerializeField] private OwnerNpc ownerNpc;
    [SerializeField] private RushHourAmbienceController ambienceController;

    private int nextWaveIndex;
    private float waveEndsAt = -1f;
    private bool waveActive;
    private bool shiftEnded;

    private void OnEnable()
    {
        if (waveStartSeconds == null || waveStartSeconds.Length == 0)
            waveStartSeconds = DefaultWaveStartSeconds;

        if (shiftTimer == null) shiftTimer = FindFirstObjectByType<CountDownTime>();
        if (bowlSpawn == null) bowlSpawn = FindFirstObjectByType<BowlSpawn>();
        if (ownerNpc == null) ownerNpc = FindFirstObjectByType<OwnerNpc>();
        if (ambienceController == null) ambienceController = FindFirstObjectByType<RushHourAmbienceController>();

        if (shiftTimer != null)
        {
            shiftTimer.Finished -= OnShiftEnded;
            shiftTimer.Finished += OnShiftEnded;
        }
    }

    private void OnDisable()
    {
        if (shiftTimer != null)
            shiftTimer.Finished -= OnShiftEnded;
        EndWave();
    }

    private void OnDestroy()
    {
        if (shiftTimer != null)
            shiftTimer.Finished -= OnShiftEnded;
        EndWave();
    }

    private void Update()
    {
        if (shiftEnded || GameManager.Instance == null) return;
        if (GameManager.Instance.ShiftEnded || (shiftTimer != null && shiftTimer.TimeRemaining <= 0f))
        {
            OnShiftEnded();
            return;
        }
        if (Time.timeScale <= 0f || shiftTimer == null) return;

        float elapsed = Mathf.Max(0f, shiftTimer.totalTime - shiftTimer.TimeRemaining);

        if (waveActive && elapsed >= waveEndsAt)
            EndWave();

        if (!waveActive && nextWaveIndex < waveStartSeconds.Length && elapsed >= waveStartSeconds[nextWaveIndex])
        {
            nextWaveIndex++;
            StartWave(elapsed);
        }
    }

    private void StartWave(float elapsed)
    {
        waveActive = true;
        waveEndsAt = elapsed + waveDuration;

        if (rushBellClip != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(rushBellClip, 0.7f);

        ambienceController?.SetWaveActive(true);
        ambienceController?.TriggerWaveCall();
        ownerNpc?.Say("Đợt khách mới ùa vào! Rửa lẹ thưởng thêm!");
        bowlSpawn?.SpawnBurst(burstStacks, minBurstBowlCount);
        GameManager.Instance?.SetBonusPerBowl(bonusPerBowl);
    }

    private void EndWave()
    {
        if (!waveActive && (GameManager.Instance == null || GameManager.Instance.BonusPerBowl == 0)) return;
        waveActive = false;
        waveEndsAt = -1f;
        ambienceController?.SetWaveActive(false);
        GameManager.Instance?.SetBonusPerBowl(0);
    }

    private void OnShiftEnded()
    {
        shiftEnded = true;
        EndWave();
    }
}
