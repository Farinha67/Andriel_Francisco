using UnityEngine;

public class PlayerVehicleInteraction : MonoBehaviour
{
    [Header("References")]
    public Camera playerCamera;
    public GameObject playerVisual;
    [Header("Interaction")]
    public float distanciaInteracao = 4f;
    public KeyCode teclaInteracao = KeyCode.F;
    [Header("Player movement")]
    public MonoBehaviour playerMovement;
    [Header("Legacy UI")]
    public GameObject interactionF;

    private AudioListener playerAudioListener;
    private CharacterController characterController;
    private MouseLook mouseLook;
    private CarController carroAtual;
    private Renderer[] visualRenderers;
    private bool[] rendererStates;
    private bool visualIsRoot;
    private bool movementWasEnabled;
    private bool cameraWasEnabled;
    private bool audioWasEnabled;
    private bool controllerWasEnabled;
    private bool mouseLookWasEnabled;

    private void Start()
    {
        if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>(true);
        if (playerMovement == null) playerMovement = GetComponent<PlayerMovement>();
        mouseLook = GetComponentInChildren<MouseLook>(true);
        characterController = GetComponent<CharacterController>();
        if (playerCamera != null) playerAudioListener = playerCamera.GetComponent<AudioListener>();
        if (playerVisual != null)
        {
            visualIsRoot = playerVisual == gameObject || playerVisual == transform.root.gameObject;
            visualRenderers = playerVisual.GetComponentsInChildren<Renderer>(true);
            rendererStates = new bool[visualRenderers.Length];
            for (int i = 0; i < visualRenderers.Length; i++) rendererStates[i] = visualRenderers[i].enabled;
        }
        if (interactionF != null) interactionF.SetActive(false);
    }

    private void Update()
    {
        if (Time.timeScale == 0f || GameHUD.IsShopOpen || GameHUD.IsDialogueOpen)
        {
            GameHUD.ClearPrompt(this);
            return;
        }
        VerificarInteracao();
        if (Input.GetKeyDown(teclaInteracao) && GameHUD.IsPrimaryPrompt(this))
        {
            if (carroAtual != null) SairDoCarro();
            else ProcurarCarro();
        }
    }

    private void VerificarInteracao()
    {
        if (interactionF != null && interactionF.activeSelf) interactionF.SetActive(false);
        if (carroAtual != null)
        {
            GameHUD.SetPrompt(this, teclaInteracao + "  -  Sair do carro", 10);
            return;
        }
        CarController carro = EncontrarCarroMirado();
        if (carro != null && !carro.EstaDirigindo) GameHUD.SetPrompt(this, teclaInteracao + "  -  Entrar no carro", 10);
        else GameHUD.ClearPrompt(this);
    }

    private CarController EncontrarCarroMirado()
    {
        if (playerCamera == null) return null;
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, distanciaInteracao, ~0, QueryTriggerInteraction.Ignore)) return null;
        return hit.collider.GetComponentInParent<CarController>();
    }

    private void ProcurarCarro()
    {
        CarController carro = EncontrarCarroMirado();
        if (carro != null && !carro.EstaDirigindo) EntrarNoCarro(carro);
    }

    private void EntrarNoCarro(CarController carro)
    {
        carroAtual = carro;
        GameHUD.ClearPrompt(this);
        if (playerMovement != null) { movementWasEnabled = playerMovement.enabled; playerMovement.enabled = false; }
        if (mouseLook != null) { mouseLookWasEnabled = mouseLook.enabled; mouseLook.enabled = false; }
        if (playerCamera != null) { cameraWasEnabled = playerCamera.enabled; playerCamera.enabled = false; }
        if (playerAudioListener != null) { audioWasEnabled = playerAudioListener.enabled; playerAudioListener.enabled = false; }
        if (characterController != null) { controllerWasEnabled = characterController.enabled; characterController.enabled = false; }
        if (playerVisual != null)
        {
            if (!visualIsRoot) playerVisual.SetActive(false);
            else SetVisualVisible(false);
        }
        carro.AtivarModoDirigir();
    }

    public void SairDoCarro()
    {
        if (carroAtual == null || carroAtual.exitPoint == null) return;
        Transform exit = carroAtual.exitPoint;
        transform.SetPositionAndRotation(exit.position, exit.rotation);
        if (playerVisual != null)
        {
            if (!visualIsRoot) playerVisual.SetActive(true);
            else SetVisualVisible(true);
        }
        if (characterController != null) characterController.enabled = controllerWasEnabled;
        if (playerMovement != null) playerMovement.enabled = movementWasEnabled;
        if (mouseLook != null) mouseLook.enabled = mouseLookWasEnabled;
        if (playerCamera != null) playerCamera.enabled = cameraWasEnabled;
        if (playerAudioListener != null) playerAudioListener.enabled = audioWasEnabled;
        carroAtual.DesativarModoDirigir();
        carroAtual = null;
    }

    private void SetVisualVisible(bool visible)
    {
        if (visualRenderers == null) return;
        for (int i = 0; i < visualRenderers.Length; i++)
            if (visualRenderers[i] != null) visualRenderers[i].enabled = visible && rendererStates[i];
    }

    private void OnDisable() { GameHUD.ClearPrompt(this); }
}
