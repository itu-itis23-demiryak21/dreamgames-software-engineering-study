using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class WinEffects : MonoBehaviour
{
    [Header("Stars")]
    [SerializeField] private Sprite starSprite;
    [SerializeField, Min(1)] private int particleCount = 24;

    [Header("Sparkles")]
    [SerializeField] private Sprite sparkleSprite;
    [SerializeField, Range(1f, 3f)] private float sparkleSizeMultiplier = 1.8f;

    private Coroutine celebrationRoutine;
    private readonly List<GameObject> particles = new List<GameObject>();

    public void PlayCelebration(RectTransform centerStar)
    {
        StopCelebration();
        if (centerStar == null || starSprite == null)
            return;
        celebrationRoutine = StartCoroutine(AnimateCelebration(centerStar));
    }

    public void StopCelebration()
    {
        if (celebrationRoutine != null)
        {
            StopCoroutine(celebrationRoutine);
            celebrationRoutine = null;
        }
        foreach (GameObject particle in particles)
        {
            if (particle != null)
                Destroy(particle);
        }
        particles.Clear();
    }

    private Image CreateImage(string objectName, RectTransform parent,
        Sprite sprite, float size)
    {
        GameObject particle = new GameObject(objectName,
            typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        particle.layer = parent.gameObject.layer;
        RectTransform rect = particle.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.one * 0.5f;
        rect.anchorMax = Vector2.one * 0.5f;
        rect.pivot = Vector2.one * 0.5f;
        rect.sizeDelta = Vector2.one * size;
        Image image = particle.GetComponent<Image>();
        image.sprite = sprite;
        image.color = Color.white;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    private IEnumerator AnimateCelebration(RectTransform centerStar)
    {
        RectTransform parent = centerStar.parent as RectTransform;
        if (parent == null)
            yield break;

        int count = Mathf.Max(1, particleCount);
        RectTransform[] roots = new RectTransform[count];
        Image[] stars = new Image[count];
        Image[] sparkles = new Image[count];
        float[] angles = new float[count];
        float[] radii = new float[count];
        float[] phases = new float[count];
        float radius = Mathf.Max(centerStar.rect.width,
            centerStar.rect.height) * 0.5f;

        for (int i = 0; i < count; i++)
        {
            GameObject particle = new GameObject("CelebrationParticle",
                typeof(RectTransform));
            particle.layer = parent.gameObject.layer;
            particles.Add(particle);
            RectTransform root = particle.GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = centerStar.anchorMin;
            root.anchorMax = centerStar.anchorMax;
            root.pivot = Vector2.one * 0.5f;
            root.sizeDelta = Vector2.zero;
            // Keep every particle behind the large star and above the backdrop.
            root.SetSiblingIndex(centerStar.GetSiblingIndex());
            roots[i] = root;
            float size = Random.Range(18f, 40f);
            if (sparkleSprite != null)
                sparkles[i] = CreateImage("Sparkle", root, sparkleSprite,
                    size * sparkleSizeMultiplier);
            stars[i] = CreateImage("Star", root, starSprite, size);
            angles[i] = i * Mathf.PI * 2f / count + Random.Range(-0.15f, 0.15f);
            radii[i] = radius * Random.Range(0.95f, 1.45f);
            phases[i] = Random.Range(0f, Mathf.PI * 2f);
        }

        float elapsed = 0f;
        while (centerStar != null && parent.gameObject.activeInHierarchy)
        {
            elapsed += Time.unscaledDeltaTime;
            Vector2 center = centerStar.anchoredPosition;
            for (int i = 0; i < count; i++)
            {
                float angle = angles[i] + elapsed * 0.08f;
                float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * 4f + phases[i]);
                float distance = radii[i] + Mathf.Sin(elapsed * 2f + phases[i]) * 12f;
                roots[i].anchoredPosition = center +
                    new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                stars[i].rectTransform.localScale = Vector3.one *
                    Mathf.Lerp(0.6f, 1.15f, pulse);
                stars[i].rectTransform.localRotation = Quaternion.Euler(
                    0f, 0f, phases[i] * Mathf.Rad2Deg + elapsed * 20f);
                stars[i].color = new Color(1f, 1f, 1f,
                    Mathf.Lerp(0.3f, 1f, pulse));
                if (sparkles[i] != null)
                {
                    sparkles[i].rectTransform.localScale = Vector3.one *
                        Mathf.Lerp(0.6f, 1.2f, pulse);
                    sparkles[i].color = new Color(1f, 0.95f, 0.75f,
                        pulse * 0.8f);
                }
            }
            yield return null;
        }
    }

    private void OnDisable()
    {
        StopCelebration();
    }
}
