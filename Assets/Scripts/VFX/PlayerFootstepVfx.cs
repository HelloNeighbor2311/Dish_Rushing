using UnityEngine;

/// <summary>
/// Emits distance-paced footstep dust puffs (and low-stamina sweat drops) from the Player's feet.
/// </summary>
[RequireComponent(typeof(Player), typeof(Rigidbody2D))]
public sealed class PlayerFootstepVfx : MonoBehaviour
{
    [SerializeField] private ParticleSystem dustParticles;
    [SerializeField] private ParticleSystem sweatParticles;
    [SerializeField] private CircleCollider2D feetCollider;
    [SerializeField, Min(0.2f)] private float stepDistance = 0.78f;
    [SerializeField, Min(0.05f)] private float minSpeedThreshold = 0.2f;
    [SerializeField, Min(0f)] private float lateralFootOffset = 0.08f;

    private static readonly Color NormalDustA = new Color32(232, 223, 206, 140);
    private static readonly Color NormalDustB = new Color32(212, 199, 176, 115);
    private static readonly Color HeavyDust = new Color32(203, 185, 155, 166);

    private Player player;
    private PlayerInteractor interactor;
    private Rigidbody2D rb;
    private Vector2 lastPosition;
    private float distanceAccumulated;
    private int stepSign = 1;
    private int stepCounter;
    private bool initialized;

    private void Awake()
    {
        player = GetComponent<Player>();
        interactor = GetComponent<PlayerInteractor>();
        rb = GetComponent<Rigidbody2D>();
        if (feetCollider == null) feetCollider = GetComponent<CircleCollider2D>();
    }

    private void OnEnable()
    {
        lastPosition = rb != null ? rb.position : (Vector2)transform.position;
        distanceAccumulated = 0f;
        initialized = true;
    }

    private void FixedUpdate()
    {
        Vector2 currentPos = rb != null ? rb.position : (Vector2)transform.position;
        if (!initialized)
        {
            lastPosition = currentPos;
            initialized = true;
            return;
        }

        if (Time.timeScale <= 0f || DishWashingMode.IsOpen)
        {
            lastPosition = currentPos;
            return;
        }

        Vector2 delta = currentPos - lastPosition;
        lastPosition = currentPos;
        float speed = rb != null ? rb.linearVelocity.magnitude : delta.magnitude / Mathf.Max(0.0001f, Time.fixedDeltaTime);
        if (speed <= minSpeedThreshold || delta.sqrMagnitude < 0.000001f) return;

        distanceAccumulated += delta.magnitude;
        if (distanceAccumulated < stepDistance) return;

        distanceAccumulated -= stepDistance;
        EmitFootstep(delta.normalized);
    }

    private void EmitFootstep(Vector2 moveDir)
    {
        stepSign *= -1;
        stepCounter++;
        int bowls = interactor != null ? interactor.CarriedBowls : 0;
        bool heavy = bowls >= 5;

        if (dustParticles != null)
        {
            Vector2 feetWorldPos = feetCollider != null
                ? (Vector2)transform.TransformPoint(feetCollider.offset)
                : (Vector2)transform.position + new Vector2(0f, -0.82f);
            Vector2 perp = new Vector2(-moveDir.y, moveDir.x);
            Vector2 emitPos = feetWorldPos + perp * (stepSign * lateralFootOffset);

            var main = dustParticles.main;
            int count = heavy ? 3 : 2;
            float sizeMul = heavy ? 1.25f : 1.0f;
            for (int i = 0; i < count; i++)
            {
                Color c = heavy ? HeavyDust : (i % 2 == 0 ? NormalDustA : NormalDustB);
                var emitParams = new ParticleSystem.EmitParams
                {
                    position = new Vector3(emitPos.x, emitPos.y, 0f),
                    startSize = Random.Range(0.09f, 0.16f) * sizeMul,
                    startColor = c,
                    applyShapeToPosition = true
                };
                dustParticles.Emit(emitParams, 1);
            }
        }

        if (sweatParticles != null && player != null && player.IsStaminaLow && stepCounter % 2 == 0)
        {
            sweatParticles.Emit(1);
        }

        AudioManager.Instance?.PlayFootstep(heavy ? 1.15f : 1f);
    }
}
