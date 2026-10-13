using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BoardEffects : MonoBehaviour
{
    [SerializeField] private Sprite[] cubeParticleSprites = new Sprite[4];
    [SerializeField] private Sprite[] stoneParticleSprites = new Sprite[3];
    [SerializeField] private Sprite[] vaseParticleSprites = new Sprite[3];

    [SerializeField] private Sprite tntRingSprite;
    [SerializeField] private Sprite tntFlashSprite;

    [SerializeField] private Sprite rocketSmokeSprite;
    [SerializeField] private Sprite rocketStarSprite;

    [SerializeField] private Sprite[] chaliceDoorParticleSprites = new Sprite[10];
    [SerializeField] private Sprite[] chaliceBaseParticleSprites = new Sprite[5];

    [SerializeField, Min(1)] private int particleCount = 6;
    [SerializeField, Min(0.1f)] private float duration = 0.45f;

    public void PlayCubeBurst(
        Vector2 position,
        int colorIndex,
        float cellSize)
    {
        if (cubeParticleSprites == null ||
            colorIndex < 0 ||
            colorIndex >= cubeParticleSprites.Length)
        {
            return;
        }

        Sprite sprite = cubeParticleSprites[colorIndex];

        if (sprite == null)
        {
            return;
        }

        for (int i = 0; i < particleCount; i++)
        {
            StartCoroutine(AnimateParticle(
                sprite, position, cellSize, 0.18f, 0.3f));
        }
    }

    public void PlayStoneBurst(Vector2 position, float cellSize)
    {
        PlayFragmentBurst(stoneParticleSprites, position, cellSize);
    }

    public void PlayVaseBurst(Vector2 position, float cellSize)
    {
        PlayFragmentBurst(vaseParticleSprites, position, cellSize);
    }

    public void PlayChaliceDoorBurst(Vector2 position, float cellSize)
    {
        PlayFragmentBurst(
            chaliceDoorParticleSprites,
            position,
            cellSize * 1.5f);
    }

    public void PlayChaliceBaseBurst(Vector2 position, float cellSize)
    {
        PlayFragmentBurst(
            chaliceBaseParticleSprites,
            position,
            cellSize * 1.5f);
    }

    public void PlayTntBlast(
        Vector2 position,
        float cellSize,
        int radius = 2)
    {
        float blastSize = cellSize * (radius * 2 + 1);

        if (tntRingSprite != null)
        {
            StartCoroutine(AnimateBlast(
                tntRingSprite,
                "TntRing",
                position,
                cellSize * 0.5f,
                blastSize,
                0.35f,
                new Color(1f, 0.75f, 0.3f, 1f)));
        }

        if (tntFlashSprite != null)
        {
            StartCoroutine(AnimateBlast(
                tntFlashSprite,
                "TntFlash",
                position,
                cellSize * 0.4f,
                blastSize * 0.65f,
                0.2f,
                new Color(1f, 0.95f, 0.7f, 1f)));
        }
    }

    public void StartRocketTrail(
        RectTransform rocket,
        Vector2 direction,
        float cellSize)
    {
        if (rocket == null)
        {
            return;
        }

        StartCoroutine(FollowRocket(
            rocket, direction.normalized, cellSize));
    }

    private IEnumerator FollowRocket(
        RectTransform rocket,
        Vector2 direction,
        float cellSize)
    {
        float smokeTimer = 0f;
        float starTimer = 0f;

        while (rocket != null && rocket.gameObject.activeInHierarchy)
        {
            Vector2 position =
                rocket.anchoredPosition - direction * cellSize * 0.25f;

            if (smokeTimer <= 0f)
            {
                if (rocketSmokeSprite != null)
                {
                    StartCoroutine(AnimateTrailParticle(
                        rocketSmokeSprite,
                        "RocketSmoke",
                        position,
                        direction,
                        cellSize,
                        false,
                        rocket.GetSiblingIndex()));
                }

                smokeTimer = 0.04f;
            }

            if (starTimer <= 0f)
            {
                if (rocketStarSprite != null)
                {
                    StartCoroutine(AnimateTrailParticle(
                        rocketStarSprite,
                        "RocketStar",
                        position,
                        direction,
                        cellSize,
                        true,
                        rocket.GetSiblingIndex()));
                }

                starTimer = 0.08f;
            }

            yield return null;

            smokeTimer -= Time.deltaTime;
            starTimer -= Time.deltaTime;
        }
    }

    private IEnumerator AnimateTrailParticle(
        Sprite sprite,
        string objectName,
        Vector2 position,
        Vector2 direction,
        float cellSize,
        bool isStar,
        int siblingIndex)
    {
        float startSize = cellSize *
            (isStar ? Random.Range(0.12f, 0.2f) : 0.3f);

        float lifetime = isStar ? 0.25f : 0.35f;

        position += Random.insideUnitCircle * cellSize * 0.08f;

        Image image = CreateEffectImage(
            sprite, objectName, position, startSize);

        RectTransform rect = image.rectTransform;

        // Draw the trail behind the rocket.
        rect.SetSiblingIndex(siblingIndex);

        float rotation = Random.Range(0f, 360f);
        float elapsed = 0f;

        while (elapsed < lifetime)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / lifetime);

            rect.anchoredPosition =
                position - direction * cellSize * 0.3f * progress;

            rect.localRotation = Quaternion.Euler(
                0f, 0f, rotation + progress * 90f);

            float scale = isStar
                ? Mathf.Lerp(1f, 0.2f, progress)
                : Mathf.Lerp(1f, 2f, progress);

            rect.localScale = Vector3.one * scale;

            image.color = isStar
                ? new Color(1f, 0.85f, 0.35f, 1f - progress)
                : new Color(1f, 1f, 1f, (1f - progress) * 0.6f);

            yield return null;
        }

        activeEffects.Remove(image.gameObject);
        Destroy(image.gameObject);
    }

    private void PlayFragmentBurst(
        Sprite[] sprites,
        Vector2 position,
        float cellSize)
    {
        if (sprites == null || sprites.Length == 0)
        {
            return;
        }

        // Emit every fragment type at least once.
        int count = Mathf.Max(particleCount, sprites.Length);

        for (int i = 0; i < count; i++)
        {
            Sprite sprite = sprites[i % sprites.Length];

            if (sprite == null)
            {
                continue;
            }

            StartCoroutine(AnimateParticle(
                sprite, position, cellSize, 0.25f, 0.4f));
        }
    }

    private readonly List<GameObject> activeEffects = new List<GameObject>();

    private Image CreateEffectImage(
        Sprite sprite,
        string objectName,
        Vector2 position,
        float size)
    {
        GameObject effect = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        activeEffects.Add(effect);
        effect.layer = gameObject.layer;

        RectTransform rect = effect.GetComponent<RectTransform>();
        rect.SetParent(transform, false);
        rect.anchorMin = Vector2.one * 0.5f;
        rect.anchorMax = Vector2.one * 0.5f;
        rect.pivot = Vector2.one * 0.5f;
        rect.anchoredPosition = position;
        rect.sizeDelta = Vector2.one * size;
        rect.SetAsLastSibling();

        Image image = effect.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;

        return image;
    }

    private IEnumerator AnimateBlast(
        Sprite sprite,
        string objectName,
        Vector2 position,
        float startSize,
        float endSize,
        float lifetime,
        Color color)
    {
        Image image = CreateEffectImage(
            sprite, objectName, position, startSize);

        RectTransform rect = image.rectTransform;
        float elapsed = 0f;

        while (elapsed < lifetime)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / lifetime);
            float expansion = 1f - Mathf.Pow(1f - progress, 3f);

            rect.sizeDelta = Vector2.one *
                Mathf.Lerp(startSize, endSize, expansion);

            color.a = 1f - progress;
            image.color = color;

            yield return null;
        }

        activeEffects.Remove(image.gameObject);
        Destroy(image.gameObject);
    }

    private IEnumerator AnimateParticle(
        Sprite sprite,
        Vector2 origin,
        float cellSize,
        float minimumSize,
        float maximumSize)
    {
        Image image = CreateEffectImage(
            sprite,
            "BurstParticle",
            origin,
            cellSize * Random.Range(minimumSize, maximumSize));

        RectTransform rect = image.rectTransform;

        float angle = Random.Range(0f, Mathf.PI * 2f);
        float speed = cellSize * Random.Range(1.5f, 3f);

        Vector2 velocity = new Vector2(
            Mathf.Cos(angle),
            Mathf.Sin(angle)) * speed;

        float gravity = cellSize * 8f;
        float initialRotation = Random.Range(0f, 360f);
        float rotationSpeed = Random.Range(-400f, 400f);
        float lifetime = Mathf.Max(0.1f, duration);
        float elapsed = 0f;

        while (elapsed < lifetime)
        {
            elapsed += Time.deltaTime;

            float time = Mathf.Min(elapsed, lifetime);
            float progress = time / lifetime;

            rect.anchoredPosition =
                origin +
                velocity * time +
                Vector2.down * (0.5f * gravity * time * time);

            rect.localRotation = Quaternion.Euler(
                0f,
                0f,
                initialRotation + rotationSpeed * time);

            rect.localScale =
                Vector3.one * Mathf.Lerp(1f, 0.35f, progress);

            float alpha = 1f -
                Mathf.InverseLerp(0.35f, 1f, progress);

            image.color = new Color(1f, 1f, 1f, alpha);

            yield return null;
        }

        activeEffects.Remove(image.gameObject);
        Destroy(image.gameObject);
    }
    private void OnDisable()
    {
        StopAllCoroutines();
        foreach (GameObject effect in activeEffects)
            if (effect != null) Destroy(effect);
        activeEffects.Clear();
    }
}
