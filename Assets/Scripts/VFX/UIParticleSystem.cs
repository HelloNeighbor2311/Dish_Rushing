using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Renders a Unity <see cref="ParticleSystem"/> directly inside a ScreenSpaceOverlay Canvas
/// without extra cameras or RenderTextures, keeping zero per-frame allocations.
/// </summary>
[RequireComponent(typeof(CanvasRenderer), typeof(ParticleSystem))]
public sealed class UIParticleSystem : MaskableGraphic
{
    [SerializeField] private ParticleSystem targetParticleSystem;
    [SerializeField] private Texture particleTexture;
    [SerializeField] private bool useUnscaledTime = true;

    private ParticleSystem.Particle[] particles;

    public override Texture mainTexture => particleTexture != null ? particleTexture : s_WhiteTexture;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
        DisableWorldRenderer();
        EnsureBuffer();
    }

#if UNITY_EDITOR
    protected override void Reset()
    {
        base.Reset();
        raycastTarget = false;
        DisableWorldRenderer();
    }
#endif

    public void ConfigureTexture(Texture tex)
    {
        particleTexture = tex;
        SetMaterialDirty();
    }

    private void DisableWorldRenderer()
    {
        if (targetParticleSystem == null) targetParticleSystem = GetComponent<ParticleSystem>();
        if (TryGetComponent<ParticleSystemRenderer>(out var psRenderer))
            psRenderer.enabled = false;
    }

    private void EnsureBuffer()
    {
        if (targetParticleSystem == null) targetParticleSystem = GetComponent<ParticleSystem>();
        int capacity = targetParticleSystem != null ? Mathf.Max(1, targetParticleSystem.main.maxParticles) : 64;
        if (particles == null || particles.Length < capacity)
            particles = new ParticleSystem.Particle[capacity];
    }

    public void EmitAt(Vector2 anchoredPos, int count)
    {
        if (targetParticleSystem == null || count <= 0) return;
        // Keep rectTransform.anchoredPosition at (0,0); pass local cursor coordinate via EmitParams.
        var emitParams = new ParticleSystem.EmitParams
        {
            position = new Vector3(anchoredPos.x, anchoredPos.y, 0f),
            applyShapeToPosition = true
        };
        targetParticleSystem.Emit(emitParams, count);
    }

    public void Clear()
    {
        if (targetParticleSystem != null)
            targetParticleSystem.Clear(true);
        SetVerticesDirty();
    }

    private void Update()
    {
        if (targetParticleSystem == null) return;
        if (useUnscaledTime)
            targetParticleSystem.Simulate(Time.unscaledDeltaTime, false, false, false);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (targetParticleSystem == null) return;
        EnsureBuffer();

        int count = targetParticleSystem.GetParticles(particles);
        for (int i = 0; i < count; i++)
        {
            ParticleSystem.Particle p = particles[i];
            Vector2 center = new Vector2(p.position.x, p.position.y);
            float half = p.GetCurrentSize(targetParticleSystem) * 0.5f;
            if (half <= 0.001f) continue;

            float rad = p.rotation * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);

            Color32 vertColor = p.GetCurrentColor(targetParticleSystem) * color;
            int baseIdx = vh.currentVertCount;

            AddRotatedCorner(vh, center, -half, -half, cos, sin, vertColor, new Vector2(0f, 0f));
            AddRotatedCorner(vh, center, -half, half, cos, sin, vertColor, new Vector2(0f, 1f));
            AddRotatedCorner(vh, center, half, half, cos, sin, vertColor, new Vector2(1f, 1f));
            AddRotatedCorner(vh, center, half, -half, cos, sin, vertColor, new Vector2(1f, 0f));

            vh.AddTriangle(baseIdx, baseIdx + 1, baseIdx + 2);
            vh.AddTriangle(baseIdx + 2, baseIdx + 3, baseIdx);
        }
    }

    private static void AddRotatedCorner(VertexHelper vh, Vector2 center, float ox, float oy,
        float cos, float sin, Color32 vertColor, Vector2 uv)
    {
        float rx = ox * cos - oy * sin;
        float ry = ox * sin + oy * cos;
        vh.AddVert(new Vector3(center.x + rx, center.y + ry, 0f), vertColor, uv);
    }
}
