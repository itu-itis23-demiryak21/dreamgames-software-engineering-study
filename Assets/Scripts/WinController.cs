using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class WinController : MonoBehaviour
{
    [SerializeField] private GameObject winPanel;
    [SerializeField] private RectTransform celebrationStar;
    [SerializeField] private TMP_Text perfectText;
    [SerializeField] private TMP_Text continueText;

    private WinEffects winEffects;
    private Button continueButton;
    private bool isShowing;
    private bool isLeaving;
    private bool canContinue;
    private Vector3 starScale;

    private void Awake()
    {
        winEffects = GetComponent<WinEffects>();

        if (celebrationStar != null)
            starScale = celebrationStar.localScale;

        if (winPanel == null)
            return;

        Image backdrop = winPanel.GetComponent<Image>();
        if (backdrop != null)
        {
            // Preserve the color and opacity configured on WinPanel in Inspector.
            backdrop.raycastTarget = true;
        }

        continueButton = winPanel.GetComponent<Button>();
        if (continueButton == null)
            continueButton = winPanel.AddComponent<Button>();

        continueButton.targetGraphic = backdrop;
        continueButton.transition = Selectable.Transition.None;
        continueButton.onClick.AddListener(ContinueToMenu);
        continueButton.interactable = false;
        winPanel.SetActive(false);
    }

    public void ShowWin()
    {
        if (isShowing || winPanel == null || celebrationStar == null)
            return;

        isShowing = true;
        winPanel.SetActive(true);
        winPanel.transform.SetAsLastSibling();

        if (perfectText != null)
            perfectText.text = "Perfect!";
        if (continueText != null)
        {
            continueText.text = "Tap To Continue";
            continueText.gameObject.SetActive(false);
        }

        if (winEffects != null)
            winEffects.PlayCelebration(celebrationStar);

        StartCoroutine(AnimateWin());
    }

    private IEnumerator AnimateWin()
    {
        const float duration = 0.5f;
        float elapsed = 0f;
        celebrationStar.localScale = starScale * 0.2f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float scale = progress < 0.7f
                ? Mathf.Lerp(0.2f, 1.1f,
                    Mathf.SmoothStep(0f, 1f, progress / 0.7f))
                : Mathf.Lerp(1.1f, 1f,
                    Mathf.SmoothStep(0f, 1f, (progress - 0.7f) / 0.3f));
            celebrationStar.localScale = starScale * scale;
            yield return null;
        }

        celebrationStar.localScale = starScale;
        if (continueText != null)
            continueText.gameObject.SetActive(true);
        canContinue = true;
        if (continueButton != null)
            continueButton.interactable = true;
    }

    public void ContinueToMenu()
    {
        if (!isShowing || !canContinue || isLeaving)
            return;

        isLeaving = true;
        if (continueButton != null)
            continueButton.interactable = false;
        if (winEffects != null)
            winEffects.StopCelebration();
        SceneManager.LoadScene("MainScene");
    }

    private void OnDestroy()
    {
        if (continueButton != null)
            continueButton.onClick.RemoveListener(ContinueToMenu);
    }
}
