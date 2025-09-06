using System.Collections;
using UnityEngine;

public class StimulusFader : MonoBehaviour
{
    [Header("Quads")]
    public Renderer brightQuadRenderer;    // your left-eye quad
    public Renderer darkQuadRenderer;      // your right-eye quad

    [Header("Fade-Out Settings")]
    [Tooltip("Seconds to fade out")]
    public float fadeOutDuration = 0.5f;

    [Tooltip("Starting strength (e.g. 0.3)")]
    public float startStrength = 0.3f;

    Material brightMat, darkMat;

    void Awake()
    {
        // Instantiate so we don’t clobber shared materials
        brightMat = Instantiate(brightQuadRenderer.sharedMaterial);
        darkMat = Instantiate(darkQuadRenderer.sharedMaterial);
        brightQuadRenderer.material = brightMat;
        darkQuadRenderer.material = darkMat;

        // Immediately set full strength
        brightMat.SetFloat("_Strength", startStrength);
        darkMat.SetFloat("_Strength", startStrength);
    }

    /// <summary>
    /// Call this when gaze-contingent logic fires.
    /// </summary>
    public void FadeOutStimulus()
    {
        StopAllCoroutines();
        StartCoroutine(FadeOutCoroutine());
    }
    public void ResetStimulus()
    {
        // stop any existing fades
        StopAllCoroutines();

        // bring quads back
        brightQuadRenderer.gameObject.SetActive(true);
        darkQuadRenderer.gameObject.SetActive(true);

        // reset strength
        brightMat.SetFloat("_Strength", startStrength);
        darkMat.SetFloat("_Strength", startStrength);
    }
    IEnumerator FadeOutCoroutine()
    {
        float initial = brightMat.GetFloat("_Strength");
        float elapsed = 0f;

        while (elapsed < fadeOutDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeOutDuration);
            float s = Mathf.Lerp(initial, 0f, t);
            brightMat.SetFloat("_Strength", s);
            darkMat.SetFloat("_Strength", s);
            yield return null;
        }

        // ensure exactly zero
        brightMat.SetFloat("_Strength", 0f);
        darkMat.SetFloat("_Strength", 0f);

        // then hide
        brightQuadRenderer.gameObject.SetActive(false);
        darkQuadRenderer.gameObject.SetActive(false);
    }
}
