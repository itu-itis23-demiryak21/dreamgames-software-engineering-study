using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ChaliceCollectionEffects : MonoBehaviour
{
    [SerializeField] private RectTransform goalsTarget;
    [SerializeField] private Sprite chaliceSprite;

    [SerializeField, Min(0.1f)] private float flightDuration = 0.6f;
    [SerializeField, Min(0f)] private float launchInterval = 0.04f;

    private RectTransform canvasRect;
    private readonly List<GameObject> activeChalices = new List<GameObject>();

    private void Awake()
    {
        Canvas canvas = GetComponentInParent<Canvas>();

        if (canvas != null)
        {
            canvasRect = canvas.rootCanvas.GetComponent<RectTransform>();
        }
    }

    public void PlayCollection(
        Vector3 worldPosition,
        int amount,
        float cellSize)
    {
        if (canvasRect == null ||
            goalsTarget == null ||
            chaliceSprite == null ||
            amount <= 0)
        {
            return;
        }

        Vector3 start = canvasRect.InverseTransformPoint(worldPosition);

        for (int i = 0; i < amount; i++)
        {
            StartCoroutine(AnimateChalice(
                start,
                cellSize,
                i * launchInterval));
        }
    }

    private IEnumerator AnimateChalice(
        Vector3 start,
        float cellSize,
        float delay)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        if (canvasRect == null || goalsTarget == null)
        {
            yield break;
        }

        GameObject chalice = new GameObject(
            "FlyingChalice",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        activeChalices.Add(chalice);
        chalice.layer = canvasRect.gameObject.layer;

        RectTransform rect = chalice.GetComponent<RectTransform>();
        rect.SetParent(canvasRect, false);
        rect.anchorMin = Vector2.one * 0.5f;
        rect.anchorMax = Vector2.one * 0.5f;
        rect.pivot = Vector2.one * 0.5f;
        rect.sizeDelta = Vector2.one * cellSize * 0.65f;
        rect.localPosition = start;
        rect.SetAsLastSibling();

        Image image = chalice.GetComponent<Image>();
        image.sprite = chaliceSprite;
        image.preserveAspect = true;
        image.raycastTarget = false;

        Vector3 targetWorld =
            goalsTarget.TransformPoint(goalsTarget.rect.center);

        Vector3 target =
            canvasRect.InverseTransformPoint(targetWorld);

        Vector3 control = (start + target) * 0.5f;
        control.x += Random.Range(-120f, 120f);
        control.y += 100f;

        float lifetime = Mathf.Max(0.1f, flightDuration);
        float elapsed = 0f;

        while (elapsed < lifetime)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / lifetime);
            float t = progress * progress;
            float inverse = 1f - t;

            rect.localPosition =
                inverse * inverse * start +
                2f * inverse * t * control +
                t * t * target;

            rect.localScale = Vector3.one *
                Mathf.Lerp(1f, 0.4f, progress);

            float alpha = 1f -
                Mathf.InverseLerp(0.8f, 1f, progress);

            image.color = new Color(1f, 1f, 1f, alpha);

            yield return null;
        }

        activeChalices.Remove(chalice);
        Destroy(chalice);
    }
    private void OnDisable()
    {
        StopAllCoroutines();
        foreach (GameObject chalice in activeChalices)
            if (chalice != null) Destroy(chalice);
        activeChalices.Clear();
    }
}
