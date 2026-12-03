using TMPro;
using UnityEngine;

public class InteractionFeedback : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera cameraJogador;
    [SerializeField] private TMP_Text crosshair;
    [SerializeField] private GameObject promptNPC;
    [SerializeField] private TMP_Text textoPrompt;
    [Header("Ranges")]
    [SerializeField] private float alcanceItem = 10f;
    [SerializeField] private float alcanceNPC = 3f;
    [Header("Crosshair colors")]
    [SerializeField] private Color corNormal = Color.white;
    [SerializeField] private Color corItem = new Color(0.55f, 0.9f, 0.62f, 1f);
    [SerializeField] private Color corNPC = new Color(0.95f, 0.78f, 0.43f, 1f);
    [SerializeField] private LayerMask camadasDetectaveis = ~0;

    private void Start()
    {
        if (cameraJogador == null) cameraJogador = GetComponentInChildren<Camera>(true);
        if (promptNPC != null) promptNPC.SetActive(false);
        if (textoPrompt != null) textoPrompt.text = "";
        AtualizarMira(corNormal);
    }

    private void Update()
    {
        if (cameraJogador == null || Time.timeScale == 0f || GameHUD.IsShopOpen || GameHUD.IsDialogueOpen)
        {
            AtualizarMira(corNormal);
            return;
        }
        Ray ray = cameraJogador.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        bool acertou = Physics.Raycast(ray, out RaycastHit hit, Mathf.Max(alcanceItem, alcanceNPC), camadasDetectaveis, QueryTriggerInteraction.Ignore);
        if (acertou && (hit.collider.CompareTag("NPC") || hit.collider.transform.root.CompareTag("NPC")) && hit.distance <= alcanceNPC)
            AtualizarMira(corNPC);
        else if (acertou && hit.collider.GetComponentInParent<WorldItem>() != null && hit.distance <= alcanceItem)
            AtualizarMira(corItem);
        else AtualizarMira(corNormal);
    }

    private void AtualizarMira(Color color)
    {
        if (crosshair != null) crosshair.color = color;
        if (promptNPC != null && promptNPC.activeSelf) promptNPC.SetActive(false);
        if (textoPrompt != null) textoPrompt.text = "";
    }
}