using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Builds one consistent, screen-space HUD that survives scene changes.
/// Gameplay scripts send tasks, prompts, dialogue and shop data here.
/// </summary>
public sealed class GameHUD : MonoBehaviour
{
    private sealed class PromptEntry
    {
        public UnityEngine.Object Source;
        public string Text;
        public int Priority;
        public int UpdatedFrame;
    }

    private static GameHUD instance;

    private static readonly Color Forest = new Color(0.055f, 0.105f, 0.09f, 0.96f);
    private static readonly Color ForestLight = new Color(0.10f, 0.16f, 0.13f, 0.98f);
    private static readonly Color Gold = new Color(0.84f, 0.68f, 0.39f, 1f);
    private static readonly Color Cream = new Color(0.96f, 0.93f, 0.84f, 1f);
    private static readonly Color Muted = new Color(0.72f, 0.73f, 0.66f, 1f);

    private readonly Dictionary<int, PromptEntry> prompts = new Dictionary<int, PromptEntry>();

    private Canvas canvas;
    private GameObject walletPanel;
    private GameObject tasksPanel;
    private GameObject taskBody;
    private GameObject promptPanel;
    private GameObject dialoguePanel;
    private GameObject shopPanel;
    private GameObject fadePanel;

    private RectTransform tasksRect;
    private TextMeshProUGUI walletValue;
    private TextMeshProUGUI taskText;
    private TextMeshProUGUI taskDetails;
    private TextMeshProUGUI promptText;
    private TextMeshProUGUI speakerText;
    private TextMeshProUGUI dialogueText;
    private TextMeshProUGUI shopSummary;
    private TextMeshProUGUI shopPrice;
    private TextMeshProUGUI shopSellLabel;
    private Button shopSellButton;
    private Image fadeImage;
    private AudioSource dialogueAudio;
    private AudioClip dialogueSound;

    private InventoryManager shopInventory;
    private string primaryTask = "Explore a cena e siga os objetivos.";
    private string secondaryTask = "";
    private string collectionSummary = "";
    private string toastMessage = "";
    private int lastBalance = int.MinValue;
    private float toastUntil;
    private bool tasksExpanded = true;
    private bool paused;
    private bool gameplayScene = true;
    private bool showCollectionSummary;

    public static bool IsShopOpen
    {
        get { return instance != null && instance.shopPanel != null && instance.shopPanel.activeSelf; }
    }

    public static bool IsDialogueOpen
    {
        get { return instance != null && instance.dialoguePanel != null && instance.dialoguePanel.activeSelf; }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        EnsureCreated();
    }

    public static void EnsureCreated()
    {
        if (instance != null)
            return;

        instance = FindFirstObjectByType<GameHUD>();
        if (instance != null)
            return;

        GameObject root = new GameObject("Game HUD");
        instance = root.AddComponent<GameHUD>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        BuildInterface();
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
        ApplySceneVisibility(SceneManager.GetActiveScene());
        RefreshWallet(true);
    }

    private void OnDestroy()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        if (instance == this)
            instance = null;
    }

    private void Update()
    {
        if (!paused && gameplayScene && !IsShopOpen && Input.GetKeyDown(KeyCode.Tab))
            ToggleTasks();
    }

    private void LateUpdate()
    {
        RefreshWallet(false);
        RefreshPrompt();
        RefreshShop();
    }

    private void OnActiveSceneChanged(Scene previous, Scene next)
    {
        prompts.Clear();
        toastUntil = 0f;
        paused = false;
        shopInventory = null;
        if (shopPanel != null)
            shopPanel.SetActive(false);
        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);
        SetFadeInternal(0f);

        primaryTask = "Explore a cena e siga os objetivos.";
        secondaryTask = "";
        showCollectionSummary = next.name == "Principal cena";
        if (next.name == "Principal cena")
        {
            primaryTask = "Leve as caixas até o carro.";
            secondaryTask = "Extra: recolha parafusos e venda na loja.";
        }
        else if (next.name == "DriveGame")
        {
            primaryTask = "Entre no carro e siga viagem.";
            secondaryTask = "F: entrar · W/S: acelerar ou dar ré · A/D: virar · Espaço: frear.";
        }

        if (taskText != null)
            taskText.text = primaryTask;
        AtualizarDetalhesTarefa();

        ApplySceneVisibility(next);
        RefreshWallet(true);
    }

    private void ApplySceneVisibility(Scene scene)
    {
        gameplayScene = scene.name != "Menu" && scene.name != "CutScene" && scene.name != "InterrogatorioFinal";
        showCollectionSummary = scene.name == "Principal cena";
        if (walletPanel != null)
            walletPanel.SetActive(gameplayScene && !paused);
        if (tasksPanel != null)
            tasksPanel.SetActive(gameplayScene && !paused);
        if (promptPanel != null)
            promptPanel.SetActive(false);
        if (!gameplayScene)
        {
            if (dialoguePanel != null) dialoguePanel.SetActive(false);
            if (shopPanel != null) shopPanel.SetActive(false);
        }
        AtualizarDetalhesTarefa();
    }

    private void BuildInterface()
    {
        GameObject canvasObject = new GameObject("Game HUD Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);

        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform root = canvasObject.GetComponent<RectTransform>();

        walletPanel = CreatePanel(root, "Wallet", Forest, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(250f, 78f), new Vector2(-30f, -26f));
        AddAccent(walletPanel.transform, "Accent", Gold, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(5f, 0f), new Vector2(0f, 0f));
        AddText(walletPanel.transform, "WalletTitle", "Carteira", 15f, Gold, FontStyles.Bold, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(0f, -12f), new Vector2(-34f, 24f));
        walletValue = AddText(walletPanel.transform, "WalletValue", "R$ 0", 26f, Cream, FontStyles.Bold, TextAlignmentOptions.BottomLeft, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(20f, 10f), new Vector2(-38f, 34f));

        tasksPanel = CreatePanel(root, "Tasks", Forest, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(430f, 136f), new Vector2(30f, -26f));
        tasksRect = tasksPanel.GetComponent<RectTransform>();
        AddAccent(tasksPanel.transform, "Accent", Gold, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(5f, 0f), new Vector2(0f, 0f));
        AddText(tasksPanel.transform, "TasksTitle", "Tarefas · Tab", 15f, Gold, FontStyles.Bold, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(22f, -12f), new Vector2(-40f, 24f));
        taskBody = new GameObject("TaskBody", typeof(RectTransform));
        taskBody.transform.SetParent(tasksPanel.transform, false);
        RectTransform taskBodyRect = taskBody.GetComponent<RectTransform>();
        taskBodyRect.anchorMin = new Vector2(0f, 0f);
        taskBodyRect.anchorMax = new Vector2(1f, 1f);
        taskBodyRect.offsetMin = new Vector2(22f, 10f);
        taskBodyRect.offsetMax = new Vector2(-18f, -42f);
        taskText = AddText(taskBody.transform, "CurrentTask", primaryTask, 19f, Cream, FontStyles.Bold, TextAlignmentOptions.TopLeft, new Vector2(0f, 0.48f), new Vector2(1f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        taskDetails = AddText(taskBody.transform, "TaskDetails", secondaryTask, 14f, Muted, FontStyles.Normal, TextAlignmentOptions.BottomLeft, new Vector2(0f, 0f), new Vector2(1f, 0.46f), new Vector2(0f, 0f), Vector2.zero, Vector2.zero);

        promptPanel = CreatePanel(root, "InteractionPrompt", ForestLight, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(540f, 54f), new Vector2(0f, 28f));
        AddAccent(promptPanel.transform, "Accent", Gold, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(5f, 0f), new Vector2(0f, 0f));
        promptText = AddText(promptPanel.transform, "PromptText", "", 17f, Cream, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(14f, 0f), new Vector2(-28f, 0f));
        promptPanel.SetActive(false);

        dialoguePanel = CreatePanel(root, "Dialogue", Forest, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(1160f, 174f), new Vector2(0f, 32f));
        AddAccent(dialoguePanel.transform, "Accent", Gold, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(6f, 0f), new Vector2(0f, 0f));
        speakerText = AddText(dialoguePanel.transform, "Speaker", "", 16f, Gold, FontStyles.Bold, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(28f, -18f), new Vector2(-56f, 24f));
        dialogueText = AddText(dialoguePanel.transform, "DialogueText", "", 22f, Cream, FontStyles.Normal, TextAlignmentOptions.TopLeft, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(28f, 10f), new Vector2(-56f, -46f));
        dialogueText.rectTransform.anchorMin = Vector2.zero;
        dialogueText.rectTransform.anchorMax = Vector2.one;
        dialogueText.rectTransform.pivot = new Vector2(0f, 1f);
        dialogueText.rectTransform.offsetMin = new Vector2(28f, 18f);
        dialogueText.rectTransform.offsetMax = new Vector2(-56f, -46f);
        dialoguePanel.SetActive(false);

        BuildShop(root);

        fadePanel = CreatePanel(root, "SceneFade", Color.black, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform fadeRect = fadePanel.GetComponent<RectTransform>();
        fadeRect.offsetMin = Vector2.zero;
        fadeRect.offsetMax = Vector2.zero;
        fadeImage = fadePanel.GetComponent<Image>();
        fadeImage.raycastTarget = false;
        SetFadeInternal(0f);
    }

    private void BuildShop(RectTransform root)
    {
        shopPanel = CreatePanel(root, "ShopOverlay", new Color(0.01f, 0.025f, 0.02f, 0.78f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Image overlay = shopPanel.GetComponent<Image>();
        overlay.raycastTarget = true;

        GameObject card = CreatePanel(shopPanel.transform, "ShopCard", Forest, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(790f, 590f), Vector2.zero);
        AddAccent(card.transform, "TopAccent", Gold, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 5f), Vector2.zero);
        AddText(card.transform, "ShopTitle", "Loja do vilarejo", 28f, Cream, FontStyles.Bold, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(42f, -34f), new Vector2(-84f, 44f));
        AddText(card.transform, "ShopSubtitle", "Venda aqui o que você coletou.", 18f, Muted, FontStyles.Normal, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(42f, -80f), new Vector2(-84f, 30f));

        GameObject listPanel = CreatePanel(card.transform, "ShopContentsPanel", ForestLight, new Vector2(0f, 0.28f), new Vector2(1f, 0.72f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform listRect = listPanel.GetComponent<RectTransform>();
        listRect.offsetMin = new Vector2(36f, 0f);
        listRect.offsetMax = new Vector2(-36f, 0f);
        shopSummary = AddText(listPanel.transform, "ShopContents", "", 21f, Cream, FontStyles.Normal, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(24f, 18f), new Vector2(-48f, -36f));

        shopPrice = AddText(card.transform, "ShopTotal", "Total da venda · R$ 0", 20f, Gold, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(0.05f, 0.19f), new Vector2(0.95f, 0.28f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        shopSellButton = CreateButton(card.transform, "SellButton", "Sem itens para vender", Gold, Forest, new Vector2(0.08f, 0.06f), new Vector2(0.55f, 0.17f), new Vector2(0.5f, 0.5f), new Vector2(-10f, 0f), SellItems);
        shopSellLabel = shopSellButton.GetComponentInChildren<TextMeshProUGUI>();
        CreateButton(card.transform, "CloseButton", "Voltar · Esc", ForestLight, Cream, new Vector2(0.57f, 0.06f), new Vector2(0.92f, 0.17f), new Vector2(0.5f, 0.5f), new Vector2(10f, 0f), CloseShopFromButton);

        shopPanel.SetActive(false);
    }

    private GameObject CreatePanel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size, Vector2 position)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        Image image = panel.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return panel;
    }

    private void AddAccent(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size, Vector2 position)
    {
        GameObject accent = CreatePanel(parent, name, color, anchorMin, anchorMax, pivot, size, position);
        accent.GetComponent<Image>().raycastTarget = false;
    }

    private TextMeshProUGUI AddText(Transform parent, string name, string value, float size, Color color, FontStyles style, TextAlignmentOptions alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 sizeDelta)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = sizeDelta;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.fontStyle = style;
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private Button CreateButton(Transform parent, string name, string label, Color background, Color foreground, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Action onClick)
    {
        GameObject buttonObject = CreatePanel(parent, name, background, anchorMin, anchorMax, pivot, Vector2.zero, position);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        Image image = buttonObject.GetComponent<Image>();
        image.raycastTarget = true;
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = background;
        colors.highlightedColor = Color.Lerp(background, Gold, 0.2f);
        colors.pressedColor = Color.Lerp(background, Color.black, 0.15f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.12f;
        button.colors = colors;
        button.onClick.AddListener(delegate { onClick(); });
        TextMeshProUGUI text = AddText(buttonObject.transform, "Label", label, 18f, foreground, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-18f, -8f));
        text.raycastTarget = false;
        return button;
    }

    private void RefreshWallet(bool force)
    {
        if (walletValue == null)
            return;

        int balance = GameEconomy.Balance;
        if (!force && balance == lastBalance)
            return;

        walletValue.text = "R$ " + balance.ToString("N0", CultureInfo.GetCultureInfo("pt-BR"));
        lastBalance = balance;
    }

    private void RefreshPrompt()
    {
        if (promptPanel == null)
            return;

        if (!gameplayScene || paused || IsShopOpen)
        {
            promptPanel.SetActive(false);
            return;
        }

        if (Time.unscaledTime < toastUntil)
        {
            promptText.text = toastMessage;
            promptPanel.SetActive(true);
            return;
        }

        PromptEntry best = null;
        List<int> stale = null;
        foreach (KeyValuePair<int, PromptEntry> item in prompts)
        {
            if (item.Key == 0 || item.Value == null || string.IsNullOrEmpty(item.Value.Text))
            {
                if (stale == null) stale = new List<int>();
                stale.Add(item.Key);
                continue;
            }

            if (best == null || item.Value.Priority > best.Priority || (item.Value.Priority == best.Priority && item.Value.UpdatedFrame > best.UpdatedFrame))
                best = item.Value;
        }

        if (stale != null)
            for (int i = 0; i < stale.Count; i++) prompts.Remove(stale[i]);

        promptPanel.SetActive(best != null);
        if (best != null)
            promptText.text = best.Text;
    }

    private void RefreshShop()
    {
        if (!IsShopOpen || shopInventory == null)
            return;

        int itemCount = shopInventory.TotalItens;
        int total = shopInventory.CalcularValorTotal();
        shopPrice.text = itemCount > 0
            ? "Total da venda · R$ " + total.ToString("N0", CultureInfo.GetCultureInfo("pt-BR"))
            : "Nenhuma venda disponível";
        shopSummary.text = itemCount > 0
            ? shopInventory.GetResumoInventario()
            : "Sua sacola está vazia.\n\nNão há parafusos para vender.";
        shopSellButton.interactable = itemCount > 0;
        shopSellLabel.text = itemCount > 0
            ? "Vender tudo · R$ " + total.ToString("N0", CultureInfo.GetCultureInfo("pt-BR"))
            : "Sem itens para vender";
    }

    private void SellItems()
    {
        if (shopInventory == null || shopInventory.TotalItens == 0)
        {
            ShowToast("Sua sacola está vazia.", 1.8f);
            return;
        }

        shopInventory.VenderTudo();
        RefreshShop();
    }

    private void CloseShopFromButton()
    {
        if (shopPanel != null)
            shopPanel.SetActive(false);
        shopInventory = null;
    }

    private void ToggleTasks()
    {
        tasksExpanded = !tasksExpanded;
        if (taskBody != null)
            taskBody.SetActive(tasksExpanded);
        if (tasksRect != null)
            tasksRect.sizeDelta = new Vector2(430f, tasksExpanded ? 136f : 52f);
    }

    private void SetFadeInternal(float alpha)
    {
        if (fadePanel == null || fadeImage == null)
            return;

        alpha = Mathf.Clamp01(alpha);
        fadePanel.SetActive(alpha > 0.001f);
        Color color = Color.black;
        color.a = alpha;
        fadeImage.color = color;
    }

    public static void SetTask(string text)
    {
        EnsureCreated();
        instance.primaryTask = string.IsNullOrWhiteSpace(text) ? "Sem tarefas no momento." : text;
        if (instance.taskText != null)
            instance.taskText.text = instance.primaryTask;
    }

    public static void SetTaskDetails(string text)
    {
        EnsureCreated();
        instance.secondaryTask = text ?? "";
        instance.AtualizarDetalhesTarefa();
    }

    public static void SetCollectionStatus(int itemCount, int totalValue)
    {
        EnsureCreated();
        instance.collectionSummary = "Sacola: " + Mathf.Max(0, itemCount) +
            " parafusos  ·  R$ " + Mathf.Max(0, totalValue).ToString("N0", CultureInfo.GetCultureInfo("pt-BR"));
        instance.AtualizarDetalhesTarefa();
    }

    private void AtualizarDetalhesTarefa()
    {
        if (taskDetails == null)
            return;

        string collectionLine = showCollectionSummary ? collectionSummary : "";
        if (string.IsNullOrEmpty(secondaryTask))
            taskDetails.text = collectionLine;
        else if (string.IsNullOrEmpty(collectionLine))
            taskDetails.text = secondaryTask;
        else
            taskDetails.text = secondaryTask + "\n" + collectionLine;
    }

    public static void SetPrompt(UnityEngine.Object source, string text, int priority)
    {
        if (source == null)
            return;

        EnsureCreated();
        int id = source.GetInstanceID();
        if (string.IsNullOrWhiteSpace(text))
        {
            instance.prompts.Remove(id);
            return;
        }

        PromptEntry prompt;
        if (!instance.prompts.TryGetValue(id, out prompt))
        {
            prompt = new PromptEntry();
            instance.prompts.Add(id, prompt);
        }
        prompt.Text = text;
        prompt.Source = source;
        prompt.Priority = priority;
        prompt.UpdatedFrame = Time.frameCount;
    }

    public static bool IsPrimaryPrompt(UnityEngine.Object source)
    {
        if (instance == null || source == null || !instance.gameplayScene || instance.paused ||
            IsShopOpen || IsDialogueOpen || Time.unscaledTime < instance.toastUntil)
            return false;

        PromptEntry best = null;
        foreach (PromptEntry prompt in instance.prompts.Values)
        {
            if (prompt == null || string.IsNullOrEmpty(prompt.Text) || prompt.Source == null)
                continue;
            if (best == null || prompt.Priority > best.Priority ||
                (prompt.Priority == best.Priority && prompt.UpdatedFrame > best.UpdatedFrame))
                best = prompt;
        }
        return best != null && best.Source == source;
    }

    public static void ClearPrompt(UnityEngine.Object source)
    {
        if (instance != null && source != null)
            instance.prompts.Remove(source.GetInstanceID());
    }

    public static void ShowToast(string text, float duration = 2f)
    {
        EnsureCreated();
        instance.toastMessage = text ?? "";
        instance.toastUntil = Time.unscaledTime + Mathf.Max(0.1f, duration);
    }

    public static void ShowDialogue(string message)
    {
        EnsureCreated();
        string speaker = "";
        string body = message ?? "";
        int split = body.IndexOf(':');
        if (split > 0 && split < 26)
        {
            speaker = body.Substring(0, split).Trim();
            body = body.Substring(split + 1).Trim();
        }

        instance.speakerText.text = speaker;
        instance.speakerText.gameObject.SetActive(!string.IsNullOrEmpty(speaker));
        instance.dialogueText.text = body;
        instance.dialoguePanel.SetActive(true);
        if (instance.dialogueSound != null && instance.dialogueAudio != null)
            instance.dialogueAudio.PlayOneShot(instance.dialogueSound, 0.8f);
    }

    public static void SetDialogueSound(AudioClip clip)
    {
        EnsureCreated();
        if (clip == null)
            return;

        instance.dialogueSound = clip;
        if (instance.dialogueAudio == null)
            instance.dialogueAudio = instance.gameObject.AddComponent<AudioSource>();
        instance.dialogueAudio.playOnAwake = false;
        instance.dialogueAudio.loop = false;
        instance.dialogueAudio.spatialBlend = 0f;
        instance.dialogueAudio.dopplerLevel = 0f;
        instance.dialogueAudio.volume = 0.8f;
    }

    public static void HideDialogue()
    {
        if (instance != null && instance.dialoguePanel != null)
            instance.dialoguePanel.SetActive(false);
    }

    public static void SetFade(float alpha)
    {
        EnsureCreated();
        instance.SetFadeInternal(alpha);
    }

    public static void OpenShop(InventoryManager inventory)
    {
        EnsureCreated();
        instance.shopInventory = inventory;
        instance.shopPanel.SetActive(true);
        instance.RefreshShop();
    }

    public static void CloseShop()
    {
        if (instance != null)
            instance.CloseShopFromButton();
    }

    public static void SetPaused(bool value)
    {
        if (instance == null)
            return;

        instance.paused = value;
        if (value)
        {
            instance.prompts.Clear();
            if (instance.walletPanel != null) instance.walletPanel.SetActive(false);
            if (instance.tasksPanel != null) instance.tasksPanel.SetActive(false);
            if (instance.promptPanel != null) instance.promptPanel.SetActive(false);
            if (instance.dialoguePanel != null) instance.dialoguePanel.SetActive(false);
        }
        else
        {
            instance.ApplySceneVisibility(SceneManager.GetActiveScene());
        }
    }
}
