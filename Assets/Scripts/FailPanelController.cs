using UnityEngine;
using UnityEngine.SceneManagement;

public class FailPanelController : MonoBehaviour
{
    private bool isLoading;

    private void Awake()
    {
        gameObject.SetActive(false);
    }

    public void Show()
    {
        isLoading = false;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
    }

    public void TryAgain()
    {
        if (isLoading)
        {
            return;
        }

        isLoading = true;
        SceneManager.LoadScene("LevelScene");
    }

    public void ReturnToMenu()
    {
        if (isLoading)
        {
            return;
        }

        isLoading = true;
        SceneManager.LoadScene("MainScene");
    }
}
