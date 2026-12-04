using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class InterrogatorioFinal : MonoBehaviour
{
    private enum Screen { DefenseChoice, Question, AnswerFeedback, Ending }

    [Serializable]
    private struct Question
    {
        public string text;
        public string[] choices;
        public int correctIndex;
        public string explanation;
    }

    [SerializeField] private GameObject policialPrefab;
    [SerializeField] private RuntimeAnimatorController walkController;

    private readonly Question[] questions =
    {
        new Question
        {
            text = "O que sua avó falou sobre o tapete?",
            choices = new[]
            {
                "Que ia em cima do carro, enrolada no tapete.",
                "Que ia no banco de trás.",
                "Que encontraria a família depois."
            },
            correctIndex = 0,
            explanation = "Certo. Você já tinha contado isso antes da viagem."
        },
        new Question
        {
            text = "O que você fez quando o carro parou?",
            choices = new[]
            {
                "Continuei dirigindo.",
                "Fui procurar minha avó e ver se ela estava bem.",
                "Fui embora sem esperar ninguém."
            },
            correctIndex = 1,
            explanation = "Você parou para procurar sua avó."
        },
        new Question
        {
            text = "Por que você ficou no local?",
            choices = new[]
            {
                "Fiquei para ajudar minha avó e esperar o socorro.",
                "Estava esperando um amigo.",
                "Nem percebi que o tapete tinha caído."
            },
            correctIndex = 0,
            explanation = "Você ficou no local e esperou pelo socorro."
        }
    };

    private Camera playerCamera;
    private Transform roomRoot;
    private Transform officerRoot;
    private Light deskLight;
    private GameObject jailBars;
    private TextMeshProUGUI caseTitle;
    private TextMeshProUGUI speakerText;
    private TextMeshProUGUI bodyText;
    private TextMeshProUGUI balanceText;
    private TextMeshProUGUI trustText;
    private TextMeshProUGUI reputationText;
    private Image trustFill;
    private Image reputationFill;
    private Transform optionsRoot;
    private Screen currentScreen;
    private int questionIndex;
    private bool madeMistake;
    private bool hiredLawyer;
    private int reputation = 100;
    private float officerTrust = 52f;
    private int balance;

    private void Awake()
    {
        playerCamera = GetComponent<Camera>();
        if (playerCamera == null) playerCamera = Camera.main;
        GameEconomy.EnsureInitialized(0);
        balance = GameEconomy.Balance;
        GameHUD.SetFade(0f);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        PositionAsSeated();
        EnsureEventSystem();
        BuildRoom();
        BuildInterface();
        ShowDefenseChoice();
    }

    private void Update()
    {
        if (currentScreen != Screen.Ending)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) ChooseOption(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) ChooseOption(1);
            else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) ChooseOption(2);
        }
        RefreshMeters();
    }

    private void PositionAsSeated()
    {
        if (playerCamera == null)
        {
            Debug.LogError("InterrogatorioFinal: a cena precisa de uma camera principal.");
            return;
        }
        Transform cameraTransform = playerCamera.transform;
        cameraTransform.position = new Vector3(0f, 1.42f, -2.35f);
        cameraTransform.rotation = Quaternion.Euler(7f, 0f, 0f);
        playerCamera.fieldOfView = 54f;
        playerCamera.nearClipPlane = 0.08f;
        playerCamera.farClipPlane = 120f;
    }

    private void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;
        GameObject eventSystemObject = new GameObject("Interrogation Event System");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private void BuildRoom()
    {
        roomRoot = new GameObject("Sala de interrogatorio").transform;
        Material wall = MakeMaterial(new Color(0.16f, 0.19f, 0.21f));
        Material wallTrim = MakeMaterial(new Color(0.25f, 0.28f, 0.29f));
        Material floor = MakeMaterial(new Color(0.09f, 0.12f, 0.14f));
        Material deskWood = MakeMaterial(new Color(0.22f, 0.14f, 0.09f));
        Material deskEdge = MakeMaterial(new Color(0.40f, 0.27f, 0.15f));
        Material glass = MakeMaterial(new Color(0.06f, 0.10f, 0.12f));
        Material metal = MakeMaterial(new Color(0.28f, 0.32f, 0.33f), 0.65f);
        Material uniform = MakeMaterial(new Color(0.055f, 0.11f, 0.16f));
        Material folder = MakeMaterial(new Color(0.41f, 0.16f, 0.12f));
        Material skin = MakeMaterial(new Color(0.62f, 0.43f, 0.32f));
        Material warm = MakeMaterial(new Color(0.94f, 0.67f, 0.36f), 0f, true);

        CreateShape(PrimitiveType.Cube, "Floor", new Vector3(0f, -0.08f, 2f), new Vector3(11f, 0.18f, 15f), floor, roomRoot);
        CreateShape(PrimitiveType.Cube, "Back wall", new Vector3(0f, 1.85f, 7f), new Vector3(10f, 3.9f, 0.2f), wall, roomRoot);
        CreateShape(PrimitiveType.Cube, "Left wall", new Vector3(-5f, 1.85f, 2.3f), new Vector3(0.2f, 3.9f, 9.6f), wall, roomRoot);
        CreateShape(PrimitiveType.Cube, "Right wall", new Vector3(5f, 1.85f, 2.3f), new Vector3(0.2f, 3.9f, 9.6f), wall, roomRoot);
        CreateShape(PrimitiveType.Cube, "Ceiling", new Vector3(0f, 3.85f, 2f), new Vector3(10f, 0.2f, 10f), wall, roomRoot);
        CreateShape(PrimitiveType.Cube, "Back wall lower trim", new Vector3(0f, 0.22f, 6.84f), new Vector3(10f, 0.12f, 0.1f), wallTrim, roomRoot);
        CreateShape(PrimitiveType.Cube, "Two-way mirror", new Vector3(0f, 2.33f, 6.86f), new Vector3(4.7f, 1.48f, 0.045f), glass, roomRoot);
        CreateShape(PrimitiveType.Cube, "Mirror top frame", new Vector3(0f, 3.09f, 6.80f), new Vector3(4.86f, 0.065f, 0.09f), metal, roomRoot);
        CreateShape(PrimitiveType.Cube, "Mirror bottom frame", new Vector3(0f, 1.57f, 6.80f), new Vector3(4.86f, 0.065f, 0.09f), metal, roomRoot);
        CreateShape(PrimitiveType.Cube, "Mirror left frame", new Vector3(-2.4f, 2.33f, 6.80f), new Vector3(0.065f, 1.58f, 0.09f), metal, roomRoot);
        CreateShape(PrimitiveType.Cube, "Mirror right frame", new Vector3(2.4f, 2.33f, 6.80f), new Vector3(0.065f, 1.58f, 0.09f), metal, roomRoot);

        CreateShape(PrimitiveType.Cube, "Desk top", new Vector3(0f, 0.81f, 0.63f), new Vector3(3.35f, 0.16f, 1.55f), deskWood, roomRoot);
        CreateShape(PrimitiveType.Cube, "Desk front edge", new Vector3(0f, 0.77f, -0.145f), new Vector3(3.4f, 0.08f, 0.09f), deskEdge, roomRoot);
        CreateShape(PrimitiveType.Cube, "Desk pedestal left", new Vector3(-1.15f, 0.38f, 0.78f), new Vector3(0.46f, 0.70f, 0.72f), deskWood, roomRoot);
        CreateShape(PrimitiveType.Cube, "Desk pedestal right", new Vector3(1.15f, 0.38f, 0.78f), new Vector3(0.46f, 0.70f, 0.72f), deskWood, roomRoot);
        CreateShape(PrimitiveType.Cube, "Evidence folder", new Vector3(-0.62f, 0.91f, 0.74f), new Vector3(0.72f, 0.035f, 0.52f), folder, roomRoot);
        CreateShape(PrimitiveType.Cube, "Evidence paper", new Vector3(-0.62f, 0.934f, 0.74f), new Vector3(0.58f, 0.012f, 0.39f), wallTrim, roomRoot);

        CreateShape(PrimitiveType.Cylinder, "Lamp base", new Vector3(1.14f, 0.94f, 0.99f), new Vector3(0.24f, 0.05f, 0.24f), metal, roomRoot);
        CreateShape(PrimitiveType.Cylinder, "Lamp stem", new Vector3(1.14f, 1.17f, 0.99f), new Vector3(0.04f, 0.24f, 0.04f), metal, roomRoot);
        CreateShape(PrimitiveType.Sphere, "Lamp glow", new Vector3(1.14f, 1.44f, 0.99f), new Vector3(0.19f, 0.12f, 0.19f), warm, roomRoot);
        deskLight = new GameObject("Warm desk lamp").AddComponent<Light>();
        deskLight.transform.SetParent(roomRoot, false);
        deskLight.transform.position = new Vector3(1.14f, 1.39f, 0.99f);
        deskLight.type = LightType.Point;
        deskLight.color = new Color(1f, 0.70f, 0.43f);
        deskLight.intensity = 2.2f;
        deskLight.range = 5.5f;
        deskLight.shadows = LightShadows.None;

        CreateShape(PrimitiveType.Cube, "Officer chair seat", new Vector3(0f, 0.60f, 4.05f), new Vector3(0.92f, 0.16f, 0.80f), uniform, roomRoot);
        CreateShape(PrimitiveType.Cube, "Officer chair back", new Vector3(0f, 1.08f, 4.42f), new Vector3(0.88f, 0.98f, 0.16f), uniform, roomRoot);
        CreateShape(PrimitiveType.Cube, "Chair pedestal", new Vector3(0f, 0.28f, 4.12f), new Vector3(0.10f, 0.58f, 0.10f), metal, roomRoot);
        CreateShape(PrimitiveType.Cube, "Chair foot", new Vector3(0f, 0.04f, 4.12f), new Vector3(0.85f, 0.08f, 0.52f), metal, roomRoot);

        GameObject policialInstanciado = policialPrefab != null
            ? UnityEngine.Object.Instantiate((UnityEngine.Object)policialPrefab, new Vector3(0f, 0f, 3.15f), Quaternion.Euler(0f, 180f, 0f), roomRoot) as GameObject
            : null;
        if (policialInstanciado != null)
        {
            officerRoot = policialInstanciado.transform;
            officerRoot.name = "Policial";
            officerRoot.localScale = Vector3.one;
            Animator animator = officerRoot.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (walkController != null) animator.runtimeAnimatorController = walkController;
                foreach (AnimatorControllerParameter parameter in animator.parameters)
                    if (parameter.type == AnimatorControllerParameterType.Bool && parameter.name == "Andando")
                        animator.SetBool(parameter.name, false);
            }
        }
        else
        {
            officerRoot = CreateFallbackOfficer(uniform, skin, deskEdge);
        }

        CreateShape(PrimitiveType.Capsule, "Player left forearm", new Vector3(-0.47f, 0.93f, 0.16f), new Vector3(0.16f, 0.27f, 0.13f), skin, roomRoot, new Vector3(90f, 0f, 0f));
        CreateShape(PrimitiveType.Capsule, "Player right forearm", new Vector3(0.47f, 0.93f, 0.16f), new Vector3(0.16f, 0.27f, 0.13f), skin, roomRoot, new Vector3(90f, 0f, 0f));
        CreateShape(PrimitiveType.Sphere, "Player left hand", new Vector3(-0.43f, 0.94f, 0.42f), new Vector3(0.24f, 0.11f, 0.22f), skin, roomRoot);
        CreateShape(PrimitiveType.Sphere, "Player right hand", new Vector3(0.43f, 0.94f, 0.42f), new Vector3(0.24f, 0.11f, 0.22f), skin, roomRoot);
        CreateShape(PrimitiveType.Cube, "Door", new Vector3(4.84f, 1.34f, 3.8f), new Vector3(0.08f, 2.65f, 1.25f), wallTrim, roomRoot);
        CreateShape(PrimitiveType.Sphere, "Door handle", new Vector3(4.76f, 1.29f, 3.45f), new Vector3(0.09f, 0.09f, 0.09f), metal, roomRoot);

        Light overhead = new GameObject("Overhead soft light").AddComponent<Light>();
        overhead.transform.SetParent(roomRoot, false);
        overhead.transform.position = new Vector3(0f, 3.25f, 2.0f);
        overhead.type = LightType.Spot;
        overhead.spotAngle = 72f;
        overhead.innerSpotAngle = 48f;
        overhead.color = new Color(0.73f, 0.81f, 0.86f);
        overhead.intensity = 2.1f;
        overhead.range = 8f;
        overhead.shadows = LightShadows.Soft;
        overhead.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.18f, 0.20f, 0.22f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.12f, 0.15f, 0.17f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 10f;
        RenderSettings.fogEndDistance = 25f;
    }

    private Transform CreateFallbackOfficer(Material uniform, Material skin, Material badge)
    {
        GameObject fallback = new GameObject("Policial");
        fallback.transform.SetParent(roomRoot, false);
        fallback.transform.position = new Vector3(0f, 0f, 3.15f);
        CreateShape(PrimitiveType.Capsule, "Uniform torso", new Vector3(0f, 1.37f, 3.15f), new Vector3(0.63f, 0.78f, 0.40f), uniform, roomRoot);
        CreateShape(PrimitiveType.Sphere, "Officer head", new Vector3(0f, 2.08f, 3.15f), new Vector3(0.39f, 0.46f, 0.36f), skin, roomRoot);
        CreateShape(PrimitiveType.Cube, "Officer badge", new Vector3(-0.20f, 1.56f, 2.93f), new Vector3(0.11f, 0.15f, 0.025f), badge, roomRoot);
        return fallback.transform;
    }

    private Material MakeMaterial(Color color, float metallic = 0f, bool emissive = false)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader);
        material.color = color;
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (emissive && material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 1.6f);
        }
        return material;
    }

    private GameObject CreateShape(PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material, Transform parent, Vector3? euler = null)
    {
        GameObject shape = GameObject.CreatePrimitive(type);
        shape.name = name;
        shape.transform.SetParent(parent, false);
        shape.transform.position = position;
        shape.transform.rotation = euler.HasValue ? Quaternion.Euler(euler.Value) : Quaternion.identity;
        shape.transform.localScale = scale;
        Renderer renderer = shape.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
        Collider collider = shape.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        return shape;
    }

    private void BuildInterface()
    {
        GameObject canvasObject = new GameObject("Interrogation UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        RectTransform root = canvasObject.GetComponent<RectTransform>();

        Image shade = CreateImage(root, "Cinematic Shade", new Color(0.015f, 0.025f, 0.032f, 0.19f));
        Stretch(shade.rectTransform);
        shade.raycastTarget = false;

        GameObject titlePanel = CreatePanel(root, "Case Header", new Color(0.035f, 0.055f, 0.064f, 0.9f), new Vector2(0f, 1f), new Vector2(0.46f, 1f), new Vector2(0f, 1f), new Vector2(0f, 94f), new Vector2(34f, -24f));
        CreateAccent(titlePanel.transform, new Color(0.85f, 0.64f, 0.35f), true);
        caseTitle = CreateText(titlePanel.transform, "Case Title", "DELEGACIA  /  SALA 02", 20f, new Color(0.94f, 0.86f, 0.68f), FontStyles.Bold, TextAlignmentOptions.Left);
        StretchWithPadding(caseTitle.rectTransform, new Vector2(28f, 0f), new Vector2(-20f, 0f));

        GameObject statsPanel = CreatePanel(root, "Trust and Reputation", new Color(0.035f, 0.055f, 0.064f, 0.9f), new Vector2(0.47f, 1f), new Vector2(0.83f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 94f), new Vector2(0f, -24f));
        RectTransform statsRect = statsPanel.GetComponent<RectTransform>();
        statsRect.sizeDelta = new Vector2(-20f, statsRect.sizeDelta.y);
        trustText = CreateText(statsPanel.transform, "Trust Label", "CONFIANÇA DO OFICIAL  52%", 16f, new Color(0.82f, 0.88f, 0.88f), FontStyles.Bold, TextAlignmentOptions.Left);
        trustText.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        trustText.rectTransform.anchorMax = Vector2.one;
        trustText.rectTransform.offsetMin = new Vector2(22f, 18f);
        trustText.rectTransform.offsetMax = new Vector2(-18f, -8f);
        trustFill = CreateMeter(statsPanel.transform, "Trust Meter", 0.5f, 9f, new Color(0.28f, 0.66f, 0.62f));
        reputationText = CreateText(statsPanel.transform, "Reputation Label", "REPUTAÇÃO  100%", 16f, new Color(0.82f, 0.88f, 0.88f), FontStyles.Bold, TextAlignmentOptions.Left);
        reputationText.rectTransform.anchorMin = Vector2.zero;
        reputationText.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        reputationText.rectTransform.offsetMin = new Vector2(22f, 16f);
        reputationText.rectTransform.offsetMax = new Vector2(-18f, -4f);
        reputationFill = CreateMeter(statsPanel.transform, "Reputation Meter", 0f, 8f, new Color(0.83f, 0.61f, 0.32f));

        GameObject wallet = CreatePanel(root, "Saved Money", new Color(0.035f, 0.055f, 0.064f, 0.9f), Vector2.one, Vector2.one, Vector2.one, new Vector2(250f, 94f), new Vector2(-34f, -24f));
        CreateAccent(wallet.transform, new Color(0.28f, 0.66f, 0.62f), false);
        balanceText = CreateText(wallet.transform, "Balance", "SALDO  R$ 0", 20f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
        StretchWithPadding(balanceText.rectTransform, new Vector2(12f, 0f), new Vector2(-12f, 0f));

        GameObject dialoguePanel = CreatePanel(root, "Interview Card", new Color(0.025f, 0.039f, 0.048f, 0.96f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(1220f, 426f), new Vector2(0f, 38f));
        CreateAccent(dialoguePanel.transform, new Color(0.85f, 0.64f, 0.35f), true);
        speakerText = CreateText(dialoguePanel.transform, "Speaker", "OFICIAL", 16f, new Color(0.91f, 0.71f, 0.43f), FontStyles.Bold, TextAlignmentOptions.Left);
        speakerText.rectTransform.anchorMin = new Vector2(0f, 1f);
        speakerText.rectTransform.anchorMax = Vector2.one;
        speakerText.rectTransform.pivot = new Vector2(0f, 1f);
        speakerText.rectTransform.anchoredPosition = new Vector2(30f, -19f);
        speakerText.rectTransform.sizeDelta = new Vector2(-58f, 26f);

        bodyText = CreateText(dialoguePanel.transform, "Question Text", "", 24f, new Color(0.94f, 0.95f, 0.92f), FontStyles.Normal, TextAlignmentOptions.TopLeft);
        bodyText.rectTransform.anchorMin = new Vector2(0f, 1f);
        bodyText.rectTransform.anchorMax = Vector2.one;
        bodyText.rectTransform.pivot = new Vector2(0f, 1f);
        bodyText.rectTransform.anchoredPosition = new Vector2(30f, -52f);
        bodyText.rectTransform.sizeDelta = new Vector2(-58f, 83f);
        bodyText.enableAutoSizing = true;
        bodyText.fontSizeMin = 19f;
        bodyText.fontSizeMax = 24f;
        bodyText.textWrappingMode = TextWrappingModes.Normal;

        optionsRoot = new GameObject("Answer Choices", typeof(RectTransform)).transform;
        optionsRoot.SetParent(dialoguePanel.transform, false);
        RectTransform optionRect = optionsRoot.GetComponent<RectTransform>();
        optionRect.anchorMin = Vector2.zero;
        optionRect.anchorMax = Vector2.one;
        optionRect.offsetMin = new Vector2(30f, 18f);
        optionRect.offsetMax = new Vector2(-30f, -151f);

        TextMeshProUGUI hint = CreateText(dialoguePanel.transform, "Input Hint", "ESCOLHA COM O MOUSE OU USE 1, 2 OU 3", 12f, new Color(0.62f, 0.69f, 0.71f), FontStyles.Bold, TextAlignmentOptions.Right);
        hint.rectTransform.anchorMin = Vector2.zero;
        hint.rectTransform.anchorMax = new Vector2(1f, 0f);
        hint.rectTransform.pivot = new Vector2(1f, 0f);
        hint.rectTransform.anchoredPosition = new Vector2(-30f, 7f);
        hint.rectTransform.sizeDelta = new Vector2(-60f, 20f);
        RefreshMeters();
    }

    private Image CreateMeter(Transform parent, string name, float anchorY, float offsetY, Color fillColor)
    {
        GameObject back = CreatePanel(parent, name + " Back", new Color(0.13f, 0.17f, 0.18f, 1f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform backRect = back.GetComponent<RectTransform>();
        backRect.anchorMin = new Vector2(0f, anchorY);
        backRect.anchorMax = new Vector2(1f, anchorY);
        backRect.pivot = new Vector2(0.5f, 0.5f);
        backRect.sizeDelta = new Vector2(0f, 7f);
        backRect.anchoredPosition = new Vector2(0f, offsetY);
        GameObject fillObject = CreatePanel(back.transform, name + " Fill", fillColor, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
        Image fill = fillObject.GetComponent<Image>();
        fill.raycastTarget = false;
        return fill;
    }

    private void ShowDefenseChoice()
    {
        currentScreen = Screen.DefenseChoice;
        caseTitle.text = "SALA DE INTERROGATÓRIO  ·  CASO 01";
        speakerText.text = "OFICIAL";
        bodyText.text = "Você pode responder sozinho ou contratar uma advogada por R$ 100.";
        string lawyerLabel = balance >= 100 ? "Contratar a advogada  ·  R$ 100" : "Contratar a advogada  ·  sem saldo";
        ShowChoices("Aceitar a detenção", lawyerLabel);
        RefreshMeters();
    }

    private void ShowQuestion()
    {
        currentScreen = Screen.Question;
        Question question = questions[questionIndex];
        caseTitle.text = "DELEGACIA  /  DEPOIMENTO  " + (questionIndex + 1).ToString("00") + " DE " + questions.Length.ToString("00");
        speakerText.text = hiredLawyer ? "ADVOGADA" : "OFICIAL";
        bodyText.text = question.text;
        ShowChoices(question.choices);
    }

    private void ShowChoices(params string[] choices)
    {
        ClearChoices();
        float buttonHeight = choices.Length == 3 ? 68f : 78f;
        float gap = choices.Length == 3 ? 8f : 10f;
        for (int i = 0; i < choices.Length; i++)
        {
            int option = i;
            GameObject buttonObject = CreatePanel(optionsRoot, "Choice " + (i + 1), new Color(0.075f, 0.105f, 0.116f, 1f), new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, buttonHeight), new Vector2(0f, -i * (buttonHeight + gap)));
            Image image = buttonObject.GetComponent<Image>();
            image.raycastTarget = true;
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.075f, 0.105f, 0.116f, 1f);
            colors.highlightedColor = new Color(0.16f, 0.24f, 0.25f, 1f);
            colors.pressedColor = new Color(0.21f, 0.30f, 0.29f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.fadeDuration = 0.14f;
            button.colors = colors;
            button.onClick.AddListener(delegate { ChooseOption(option); });

            TextMeshProUGUI label = CreateText(buttonObject.transform, "Choice Label", choices[i], 18f, new Color(0.92f, 0.94f, 0.91f), FontStyles.Normal, TextAlignmentOptions.Left);
            StretchWithPadding(label.rectTransform, new Vector2(56f, 5f), new Vector2(-18f, -5f));
            TextMeshProUGUI number = CreateText(buttonObject.transform, "Choice Number", (i + 1).ToString("00"), 14f, new Color(0.91f, 0.71f, 0.43f), FontStyles.Bold, TextAlignmentOptions.Center);
            number.rectTransform.anchorMin = Vector2.zero;
            number.rectTransform.anchorMax = new Vector2(0f, 1f);
            number.rectTransform.pivot = new Vector2(0f, 0.5f);
            number.rectTransform.anchoredPosition = new Vector2(18f, 0f);
            number.rectTransform.sizeDelta = new Vector2(28f, -8f);
        }
    }

    private void ClearChoices()
    {
        for (int i = optionsRoot.childCount - 1; i >= 0; i--)
            Destroy(optionsRoot.GetChild(i).gameObject);
    }

    private void ChooseOption(int option)
    {
        if (currentScreen == Screen.DefenseChoice)
        {
            if (option == 0)
            {
                ShowArrestedEnding(true);
                return;
            }
            if (option != 1) return;
            if (balance < 100 || !GameEconomy.TrySpendMoney(100))
            {
                balance = GameEconomy.Balance;
                caseTitle.text = "SALDO INSUFICIENTE";
                speakerText.text = "ADVOGADA";
                bodyText.text = "A advogada cobra R$ 100. Você tem R$ " + balance.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")) + ".";
                ShowChoices("Voltar às opções");
                currentScreen = Screen.AnswerFeedback;
                questionIndex = -2;
                return;
            }
            hiredLawyer = true;
            balance = GameEconomy.Balance;
            speakerText.text = "ADVOGADA";
            bodyText.text = "Certo. Deixa que eu cuido da defesa. Conte o que aconteceu.";
            ShowChoices("Começar o depoimento");
            currentScreen = Screen.AnswerFeedback;
            questionIndex = -1;
            return;
        }

        if (currentScreen == Screen.AnswerFeedback)
        {
            if (questionIndex == -2)
            {
                ShowDefenseChoice();
                return;
            }
            if (questionIndex == -1)
            {
                questionIndex = 0;
                ShowQuestion();
                return;
            }
            if (questionIndex >= questions.Length - 1)
            {
                if (!madeMistake && officerTrust >= 100f) ShowReleasedEnding();
                else ShowArrestedEnding(false);
                return;
            }
            questionIndex++;
            ShowQuestion();
            return;
        }

        if (currentScreen != Screen.Question || option < 0 || option >= 3) return;
        Question question = questions[questionIndex];
        if (option == question.correctIndex)
        {
            officerTrust = Mathf.Min(100f, officerTrust + 18f);
            speakerText.text = "OFICIAL";
            bodyText.text = question.explanation;
        }
        else
        {
            madeMistake = true;
            officerTrust = Mathf.Max(0f, officerTrust - 32f);
            reputation = Mathf.Max(0, reputation - 35);
            speakerText.text = "OFICIAL";
            bodyText.text = "Essa resposta não bate com o que você contou. O oficial desconfia mais.";
        }
        currentScreen = Screen.AnswerFeedback;
        ShowChoices(questionIndex >= questions.Length - 1 ? "Ver a decisão" : "Próxima pergunta");
        RefreshMeters();
    }

    private void ShowReleasedEnding()
    {
        currentScreen = Screen.Ending;
        caseTitle.text = "DEPOIMENTO CONCLUÍDO";
        speakerText.text = "OFICIAL";
        bodyText.text = "Sua versão bate com o que foi apurado. Você está livre.";
        ClearChoices();
        AddEndingButton("Voltar ao menu");
        if (deskLight != null) deskLight.color = new Color(0.72f, 0.91f, 0.75f);
        RefreshMeters();
    }

    private void ShowArrestedEnding(bool noDefense)
    {
        currentScreen = Screen.Ending;
        caseTitle.text = "DEPOIMENTO CONCLUÍDO";
        speakerText.text = "OFICIAL";
        bodyText.text = noDefense
            ? "Sem advogado, você vai ficar detido enquanto o caso é investigado."
            : "Sua versão não bate com o resto do depoimento. Você ficará detido enquanto investigamos.";
        ClearChoices();
        AddEndingButton("Voltar ao menu");
        BuildJailBars();
        if (deskLight != null) deskLight.color = new Color(1f, 0.40f, 0.31f);
        RefreshMeters();
    }

    private void BuildJailBars()
    {
        if (jailBars != null || playerCamera == null) return;
        jailBars = new GameObject("Grades da cela");
        Vector3 cameraPosition = playerCamera.transform.position;
        float[] xPositions = { -1.65f, -0.83f, 0f, 0.83f, 1.65f };
        Material barsMaterial = MakeMaterial(new Color(0.19f, 0.23f, 0.25f), 0.82f);
        for (int i = 0; i < xPositions.Length; i++)
            CreateShape(PrimitiveType.Cylinder, "Bar " + (i + 1), cameraPosition + new Vector3(xPositions[i], 0.05f, 1.05f), new Vector3(0.055f, 1.7f, 0.055f), barsMaterial, jailBars.transform);
        CreateShape(PrimitiveType.Cube, "Upper crossbar", cameraPosition + new Vector3(0f, 1.55f, 1.05f), new Vector3(3.55f, 0.09f, 0.09f), barsMaterial, jailBars.transform);
        CreateShape(PrimitiveType.Cube, "Lower crossbar", cameraPosition + new Vector3(0f, -1.45f, 1.05f), new Vector3(3.55f, 0.09f, 0.09f), barsMaterial, jailBars.transform);
    }

    private void AddEndingButton(string label)
    {
        GameObject buttonObject = CreatePanel(optionsRoot, "Ending Button", new Color(0.13f, 0.27f, 0.26f, 1f), new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), new Vector2(0f, 72f), Vector2.zero);
        Image image = buttonObject.GetComponent<Image>();
        image.raycastTarget = true;
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(GoToMenu);
        TextMeshProUGUI text = CreateText(buttonObject.transform, "Label", label, 19f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center);
        StretchWithPadding(text.rectTransform, Vector2.zero, Vector2.zero);
        text.raycastTarget = false;
    }

    private void GoToMenu()
    {
        GameHUD.CloseShop();
        SceneManager.LoadScene("Menu");
    }

    private Image CreateImage(Transform parent, string name, Color color)
    {
        GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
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

    private void CreateAccent(Transform parent, Color color, bool left)
    {
        Vector2 min = Vector2.zero;
        Vector2 max = left ? new Vector2(0f, 1f) : Vector2.one;
        Vector2 pivot = left ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
        GameObject accent = CreatePanel(parent, "Accent", color, min, max, pivot, new Vector2(4f, 0f), Vector2.zero);
        accent.GetComponent<Image>().raycastTarget = false;
    }

    private TextMeshProUGUI CreateText(Transform parent, string name, string text, float size, Color color, FontStyles style, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI component = textObject.GetComponent<TextMeshProUGUI>();
        component.text = text;
        component.fontSize = size;
        component.color = color;
        component.fontStyle = style;
        component.alignment = alignment;
        component.textWrappingMode = TextWrappingModes.Normal;
        component.raycastTarget = false;
        return component;
    }

    private void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void StretchWithPadding(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = min;
        rect.offsetMax = max;
    }

    private void RefreshMeters()
    {
        if (trustText == null) return;
        trustText.text = "CONFIANÇA DO OFICIAL  " + Mathf.RoundToInt(officerTrust) + "%";
        reputationText.text = "REPUTAÇÃO  " + reputation + "%";
        trustFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(officerTrust / 100f), 1f);
        reputationFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(reputation / 100f), 1f);
        if (balanceText != null)
            balanceText.text = "SALDO  R$ " + GameEconomy.Balance.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));
    }

    private void OnDestroy()
    {
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        if (roomRoot != null) Destroy(roomRoot.gameObject);
    }
}
