using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Coordinates soap foam, dry dust, beat-matched water splash, and perfect rinse VFX
/// inside the DishWashingUI overlay.
/// </summary>
public sealed class DishWashingVfxController : MonoBehaviour
{
    [Header("Particle Systems")]
    [SerializeField] private UIParticleSystem soapFoamVfx;
    [SerializeField] private UIParticleSystem dryDustVfx;
    [SerializeField] private UIParticleSystem beatSplashVfx;
    [SerializeField] private UIParticleSystem perfectRinseVfx;

    [Header("Beat Feedback UI")]
    [SerializeField] private Image beatRingFeedback;
    [SerializeField] private TMP_Text beatPopupLabel;

    [Header("Audio")]
    [SerializeField] private AudioClip[] beatSplashClips;
    [SerializeField] private AudioClip perfectRinseClip;
    [SerializeField] private AudioClip scrubFoamLoopClip;
    [SerializeField] private AudioClip soapPourClip;

    private Coroutine beatRingRoutine;
    private Coroutine beatPopupRoutine;
    private float nextScrubSfxAt;

    public void PlayScrub(Vector2 localPos, bool hasSoap, bool onBeat, float beatAccuracy)
    {
        if (!hasSoap)
        {
            if (dryDustVfx != null) dryDustVfx.EmitAt(localPos, 2);
            return;
        }

        if (soapFoamVfx != null)
            soapFoamVfx.EmitAt(localPos, Random.Range(2, 4));

        if (scrubFoamLoopClip != null && AudioManager.Instance != null && Time.unscaledTime >= nextScrubSfxAt)
        {
            nextScrubSfxAt = Time.unscaledTime + 0.35f;
            AudioManager.Instance.PlaySfx(scrubFoamLoopClip, 0.25f, 0.94f, 1.06f);
        }

        if (!onBeat) return;

        if (beatSplashVfx != null)
            beatSplashVfx.EmitAt(localPos, 10 + Mathf.RoundToInt(Mathf.Clamp01(beatAccuracy) * 8f));

        if (beatRingFeedback != null)
        {
            if (beatRingRoutine != null) StopCoroutine(beatRingRoutine);
            beatRingRoutine = StartCoroutine(PlayBeatRing(localPos));
        }

        if (beatPopupLabel != null)
        {
            if (beatPopupRoutine != null) StopCoroutine(beatPopupRoutine);
            beatPopupRoutine = StartCoroutine(PlayBeatPopup(localPos));
        }

        if (beatSplashClips != null && beatSplashClips.Length > 0 && AudioManager.Instance != null)
        {
            AudioClip clip = beatSplashClips[Random.Range(0, beatSplashClips.Length)];
            AudioManager.Instance.PlaySfx(clip, 0.55f, 0.95f, 1.08f);
        }
    }

    public void PlaySoapPour()
    {
        AudioManager.Instance?.PlaySfx(soapPourClip, 0.65f);
    }

    public void PlayPerfectRinse()
    {
        if (perfectRinseVfx != null)
            perfectRinseVfx.EmitAt(Vector2.zero, 22);

        if (perfectRinseClip != null && AudioManager.Instance != null)
            AudioManager.Instance.PlaySfx(perfectRinseClip, 0.65f);
    }

    public void ResetAll()
    {
        if (soapFoamVfx != null) soapFoamVfx.Clear();
        if (dryDustVfx != null) dryDustVfx.Clear();
        if (beatSplashVfx != null) beatSplashVfx.Clear();
        if (perfectRinseVfx != null) perfectRinseVfx.Clear();

        if (beatRingRoutine != null)
        {
            StopCoroutine(beatRingRoutine);
            beatRingRoutine = null;
        }
        if (beatPopupRoutine != null)
        {
            StopCoroutine(beatPopupRoutine);
            beatPopupRoutine = null;
        }

        if (beatRingFeedback != null) beatRingFeedback.gameObject.SetActive(false);
        if (beatPopupLabel != null) beatPopupLabel.gameObject.SetActive(false);
    }

    private IEnumerator PlayBeatRing(Vector2 localPos)
    {
        RectTransform rect = beatRingFeedback.rectTransform;
        rect.anchoredPosition = localPos;
        beatRingFeedback.gameObject.SetActive(true);

        const float duration = 0.22f;
        float elapsed = 0f;
        Color baseColor = beatRingFeedback.color;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float s = Mathf.Lerp(0.6f, 1.45f, t);
            rect.localScale = new Vector3(s, s, 1f);
            baseColor.a = Mathf.Lerp(0.9f, 0f, t);
            beatRingFeedback.color = baseColor;
            yield return null;
        }

        beatRingFeedback.gameObject.SetActive(false);
        beatRingRoutine = null;
    }

    private IEnumerator PlayBeatPopup(Vector2 localPos)
    {
        RectTransform rect = beatPopupLabel.rectTransform;
        Vector2 startPos = localPos + new Vector2(0f, 18f);
        rect.anchoredPosition = startPos;
        beatPopupLabel.text = "ĐÚNG NHỊP!";
        beatPopupLabel.color = new Color32(46, 196, 182, 255);
        beatPopupLabel.gameObject.SetActive(true);

        const float duration = 0.45f;
        float elapsed = 0f;
        Color c = beatPopupLabel.color;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            rect.anchoredPosition = startPos + new Vector2(0f, 18f * t);
            c.a = Mathf.Lerp(1f, 0f, t);
            beatPopupLabel.color = c;
            yield return null;
        }

        beatPopupLabel.gameObject.SetActive(false);
        beatPopupRoutine = null;
    }
}
