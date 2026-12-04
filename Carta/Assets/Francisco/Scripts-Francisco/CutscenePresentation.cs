using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.UI;

public sealed class CutscenePresentation : MonoBehaviour
{
    [SerializeField] private Canvas legacyCanvas;
    [SerializeField] private Transform cinematicCamera;
    [SerializeField] private SceneTransition sceneTransition;
    [SerializeField] private AudioClip efeitoSonoroFalas;

    private struct DialogueBeat
    {
        public readonly float start;
        public readonly float end;
        public readonly string speaker;
        public readonly string text;

        public DialogueBeat(float start, float end, string speaker, string text)
        {
            this.start = start;
            this.end = end;
            this.speaker = speaker;
            this.text = text;
        }
    }

    private static readonly DialogueBeat[] Beats =
    {
        new DialogueBeat(0.38f, 2.12f, "Rádio", "Central, aqui é a patrulha. Encontrei um carro capotado na estrada. Preciso de apoio."),
        new DialogueBeat(2.42f, 5.92f, "Neto", "Vó! O tapete caiu. Você se machucou?"),
        new DialogueBeat(6.72f, 9.35f, "Rádio", "Entendido. A equipe já está a caminho. Fique perto do carro.")
    };

    private PlayableDirector director;
    private CanvasGroup cinematicGroup;
    private CanvasGroup captionGroup;
    private TextMeshProUGUI speakerLabel;
    private TextMeshProUGUI subtitle;
    private Image impactFlash;
    private Image fadeImage;
    private AudioSource audioDialogo;
    private Vector3 cameraRestPosition;
    private int activeBeat = -1;

    private void Awake()
    {
        director = GetComponent<PlayableDirector>();

        if (efeitoSonoroFalas != null)
        {
            GameObject audioObject = new GameObject("Dialogue sound");
            audioObject.transform.SetParent(transform, false);
            audioDialogo = audioObject.AddComponent<AudioSource>();
            audioDialogo.playOnAwake = false;
            audioDialogo.spatialBlend = 0f;
            audioDialogo.dopplerLevel = 0f;
            audioDialogo.volume = 0.8f;
        }

        if (legacyCanvas != null)
            legacyCanvas.enabled = false;

        BuildCinematicInterface();

        if (sceneTransition != null && fadeImage != null)
            sceneTransition.fadeImage = fadeImage;
    }

    private void Start()
    {
        if (cinematicCamera != null)
            cameraRestPosition = cinematicCamera.localPosition;

        if (director == null)
            Debug.LogError("CutscenePresentation needs a PlayableDirector on the same object.");
    }

    private void LateUpdate()
    {
        float time = director != null ? (float)director.time : Time.timeSinceLevelLoad;
        UpdateLetterbox(time);
        UpdateDialogue(time);
        UpdateImpact(time);
    }

    private void UpdateLetterbox(float time)
    {
        if (cinematicGroup != null)
            cinematicGroup.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / 0.45f));
    }

    private void UpdateDialogue(float time)
    {
        int beatIndex = -1;
        for (int i = 0; i < Beats.Length; i++)
        {
            if (time >= Beats[i].start && time < Beats[i].end)
            {
                beatIndex = i;
                break;
            }
        }

        if (beatIndex != activeBeat)
        {
            activeBeat = beatIndex;
            if (activeBeat >= 0)
            {
                speakerLabel.text = Beats[activeBeat].speaker;
                subtitle.text = Beats[activeBeat].text;
                subtitle.ForceMeshUpdate();
                subtitle.maxVisibleCharacters = 0;
                if (audioDialogo != null)
                    audioDialogo.PlayOneShot(efeitoSonoroFalas, 0.8f);
            }
            else
            {
                speakerLabel.text = string.Empty;
                subtitle.text = string.Empty;
            }
        }

        if (beatIndex < 0)
        {
            captionGroup.alpha = 0f;
            return;
        }

        DialogueBeat beat = Beats[beatIndex];
        float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((time - beat.start) / 0.18f));
        float fadeOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((beat.end - time) / 0.24f));
        captionGroup.alpha = Mathf.Min(fadeIn, fadeOut);

        int totalCharacters = subtitle.textInfo.characterCount;
        int visibleCharacters = Mathf.FloorToInt(Mathf.Max(0f, time - beat.start) * 34f);
        subtitle.maxVisibleCharacters = Mathf.Clamp(visibleCharacters, 0, totalCharacters);
    }

    private void UpdateImpact(float time)
    {
        const float impactTime = 2.2167f;
        const float duration = 0.55f;
        float elapsed = time - impactTime;
        float normalized = elapsed / duration;

        if (impactFlash != null)
        {
            float flash = elapsed >= 0f && elapsed < 0.18f
                ? (1f - elapsed / 0.18f) * 0.18f
                : 0f;
            impactFlash.color = new Color(1f, 0.91f, 0.72f, flash);
        }

        if (cinematicCamera == null)
            return;

        if (elapsed >= 0f && elapsed < duration)
        {
            float strength = Mathf.Exp(-normalized * 5.5f) * 0.045f;
            Vector3 shake = new Vector3(
                Mathf.Sin(time * 83f),
                Mathf.Cos(time * 97f) * 0.7f,
                0f) * strength;
            cinematicCamera.localPosition = cameraRestPosition + shake;
        }
        else
        {
            cinematicCamera.localPosition = cameraRestPosition;
        }
    }

    private void BuildCinematicInterface()
    {
        GameObject canvasObject = new GameObject(
            "Cutscene Cinematic Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform root = canvasObject.GetComponent<RectTransform>();

        impactFlash = CreateImage(root, "Impact Flash", Color.clear);
        Stretch(impactFlash.rectTransform);

        GameObject cinematicElements = new GameObject("Cinematic Elements", typeof(RectTransform), typeof(CanvasGroup));
        cinematicElements.transform.SetParent(root, false);
        RectTransform elementsRect = cinematicElements.GetComponent<RectTransform>();
        Stretch(elementsRect);
        cinematicGroup = cinematicElements.GetComponent<CanvasGroup>();
        cinematicGroup.alpha = 0f;
        cinematicGroup.interactable = false;
        cinematicGroup.blocksRaycasts = false;

        Color letterbox = new Color(0.018f, 0.023f, 0.028f, 0.97f);
        CreateBar(cinematicElements.transform, "Top Letterbox", letterbox, true, 58f);
        CreateBar(cinematicElements.transform, "Bottom Letterbox", letterbox, false, 58f);

        Image card = CreateImage(cinematicElements.transform, "Subtitle Card", new Color(0.055f, 0.105f, 0.09f, 0.96f));
        RectTransform cardRect = card.rectTransform;
        cardRect.anchorMin = new Vector2(0.5f, 0f);
        cardRect.anchorMax = new Vector2(0.5f, 0f);
        cardRect.pivot = new Vector2(0.5f, 0f);
        cardRect.anchoredPosition = new Vector2(0f, 78f);
        cardRect.sizeDelta = new Vector2(1040f, 136f);
        card.raycastTarget = false;

        captionGroup = card.gameObject.AddComponent<CanvasGroup>();
        captionGroup.alpha = 0f;
        captionGroup.interactable = false;
        captionGroup.blocksRaycasts = false;

        Image accent = CreateImage(card.transform, "Warm Accent", new Color(0.88f, 0.67f, 0.34f, 1f));
        RectTransform accentRect = accent.rectTransform;
        accentRect.anchorMin = new Vector2(0f, 0f);
        accentRect.anchorMax = new Vector2(0f, 1f);
        accentRect.pivot = new Vector2(0f, 0.5f);
        accentRect.anchoredPosition = Vector2.zero;
        accentRect.sizeDelta = new Vector2(4f, 0f);
        accent.raycastTarget = false;

        speakerLabel = CreateText(
            card.transform,
            "Speaker",
            15f,
            new Color(0.91f, 0.72f, 0.43f, 1f),
            FontStyles.Bold,
            TextAlignmentOptions.TopLeft);
        RectTransform speakerRect = speakerLabel.rectTransform;
        speakerRect.anchorMin = new Vector2(0f, 1f);
        speakerRect.anchorMax = new Vector2(1f, 1f);
        speakerRect.pivot = new Vector2(0f, 1f);
        speakerRect.anchoredPosition = new Vector2(26f, -16f);
        speakerRect.sizeDelta = new Vector2(-52f, 24f);

        subtitle = CreateText(
            card.transform,
            "Subtitle",
            26f,
            new Color(0.96f, 0.96f, 0.92f, 1f),
            FontStyles.Normal,
            TextAlignmentOptions.TopLeft);
        RectTransform subtitleRect = subtitle.rectTransform;
        subtitleRect.anchorMin = Vector2.zero;
        subtitleRect.anchorMax = Vector2.one;
        subtitleRect.offsetMin = new Vector2(26f, 16f);
        subtitleRect.offsetMax = new Vector2(-26f, -43f);
        subtitle.textWrappingMode = TextWrappingModes.Normal;
        subtitle.overflowMode = TextOverflowModes.Ellipsis;
        subtitle.maxVisibleCharacters = 0;

        fadeImage = CreateImage(root, "Scene Fade", new Color(0f, 0f, 0f, 0f));
        Stretch(fadeImage.rectTransform);
    }

    private void CreateBar(Transform parent, string name, Color color, bool top, float height)
    {
        Image bar = CreateImage(parent, name, color);
        RectTransform rect = bar.rectTransform;
        rect.anchorMin = top ? new Vector2(0f, 1f) : Vector2.zero;
        rect.anchorMax = top ? Vector2.one : new Vector2(1f, 0f);
        rect.pivot = top ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, height);
        bar.raycastTarget = false;
    }

    private TextMeshProUGUI CreateText(
        Transform parent,
        string objectName,
        float fontSize,
        Color color,
        FontStyles style,
        TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));

        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = string.Empty;
        text.fontSize = fontSize;
        text.color = color;
        text.fontStyle = style;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private Image CreateImage(Transform parent, string objectName, Color color)
    {
        GameObject imageObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void OnDisable()
    {
        if (cinematicCamera != null)
            cinematicCamera.localPosition = cameraRestPosition;
    }
}
