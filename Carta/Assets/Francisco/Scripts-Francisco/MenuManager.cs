using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuManager : MonoBehaviour
{
    [SerializeField] private string GameScene;
    [SerializeField] private GameObject fade;
    [SerializeField] private float tempoFade = 1f;
    private Image fadeImage;
    private Animation legacyFadeAnimation;
    private bool transitionStarted;

    private void Awake()
    {
        if (fade == null)
            return;

        fadeImage = fade.GetComponent<Image>();
        legacyFadeAnimation = fade.GetComponent<Animation>();
        if (legacyFadeAnimation != null)
        {
            legacyFadeAnimation.Stop();
            legacyFadeAnimation.enabled = false;
        }

        Canvas canvas = fade.GetComponentInParent<Canvas>(true);
        if (canvas != null)
            fade.transform.SetParent(canvas.transform, false);

        RectTransform fadeRect = fade.GetComponent<RectTransform>();
        if (fadeRect != null)
        {
            fadeRect.anchorMin = Vector2.zero;
            fadeRect.anchorMax = Vector2.one;
            fadeRect.pivot = new Vector2(0.5f, 0.5f);
            fadeRect.offsetMin = Vector2.zero;
            fadeRect.offsetMax = Vector2.zero;
            fadeRect.anchoredPosition = Vector2.zero;
            fadeRect.localRotation = Quaternion.identity;
            fadeRect.localScale = Vector3.one;
        }

        if (fadeImage != null)
        {
            Color color = Color.black;
            color.a = 0f;
            fadeImage.color = color;
            fadeImage.raycastTarget = false;
        }
        fade.SetActive(false);
    }

    public void PlayGame()
    {
        if (transitionStarted)
            return;

        transitionStarted = true;
        InventoryManager.StartNewGame(0);
        StartCoroutine(CarregarCena());
    }

    private IEnumerator CarregarCena()
    {
        if (fade == null || fadeImage == null)
        {
            SceneManager.LoadScene(GameScene);
            yield break;
        }

        fade.SetActive(true);
        fade.transform.SetAsLastSibling();
        fadeImage.raycastTarget = true;
        float duracao = Mathf.Max(0.05f, tempoFade);
        float tempo = 0f;
        while (tempo < duracao)
        {
            tempo += Time.unscaledDeltaTime;
            Color color = Color.black;
            color.a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tempo / duracao));
            fadeImage.color = color;
            yield return null;
        }

        fadeImage.color = Color.black;
        SceneManager.LoadScene(GameScene);
    }

    public void ExitGame()
    {
        Application.Quit();
    }
}
