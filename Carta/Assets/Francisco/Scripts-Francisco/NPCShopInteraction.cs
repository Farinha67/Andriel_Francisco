using UnityEngine;

public class NPCShopInteraction : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera cameraJogador;
    [SerializeField] private GameObject painelLoja;
    [SerializeField] private InventoryManager inventario;
    [SerializeField] private PlayerMovement movimentoJogador;
    [SerializeField] private MouseLook olharJogador;
    [Header("Interaction")]
    [SerializeField] private float alcance = 3f;
    [SerializeField] private KeyCode teclaInteracao = KeyCode.E;
    [SerializeField] private LayerMask camadasNPC = ~0;

    private bool lojaAberta;
    private bool movimentoEstavaAtivo;
    private bool olharEstavaAtivo;
    private CursorLockMode cursorAnterior;
    private bool cursorEstavaVisivel;
    private Animator animadorLojista;
    private Transform raizLojista;
    private Transform cabecaLojista;
    private Quaternion rotacaoOriginalCabeca;

    private void Awake()
    {
        if (cameraJogador == null) cameraJogador = GetComponentInChildren<Camera>(true);
        if (movimentoJogador == null && cameraJogador != null)
            movimentoJogador = cameraJogador.GetComponentInParent<PlayerMovement>();
        if (olharJogador == null && cameraJogador != null)
        {
            olharJogador = cameraJogador.GetComponent<MouseLook>();
            if (olharJogador == null) olharJogador = cameraJogador.GetComponentInParent<MouseLook>();
        }
        if (olharJogador == null) olharJogador = GetComponentInChildren<MouseLook>(true);
        if (inventario == null) inventario = FindFirstObjectByType<InventoryManager>();
    }

    private void Start()
    {
        if (painelLoja != null) painelLoja.SetActive(false);
    }

    private void Update()
    {
        if (lojaAberta && !GameHUD.IsShopOpen) { EncerrarLoja(); return; }
        if (lojaAberta)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) FecharLoja();
            return;
        }
        if (Time.timeScale == 0f || GameHUD.IsDialogueOpen || cameraJogador == null)
        {
            GameHUD.ClearPrompt(this);
            return;
        }

        Animator alvo = EncontrarLojistaMirado();
        if (alvo != null)
        {
            animadorLojista = alvo;
            raizLojista = alvo.transform;
            GameHUD.SetPrompt(this, "E  -  Conversar com o lojista", 12);
            if (Input.GetKeyDown(teclaInteracao) && GameHUD.IsPrimaryPrompt(this)) AbrirLoja();
        }
        else GameHUD.ClearPrompt(this);
    }

    private Animator EncontrarLojistaMirado()
    {
        Ray raio = cameraJogador.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (!Physics.Raycast(raio, out RaycastHit hit, alcance, camadasNPC, QueryTriggerInteraction.Ignore)) return null;
        Transform alvo = hit.collider.transform;
        if (!alvo.CompareTag("NPC") && !alvo.root.CompareTag("NPC")) return null;
        return hit.collider.GetComponentInParent<Animator>();
    }

    public void AbrirLoja()
    {
        if (inventario == null) inventario = FindFirstObjectByType<InventoryManager>();
        if (inventario == null) { GameHUD.ShowToast("A loja n\u00E3o encontrou a sacola do jogador."); return; }
        lojaAberta = true;
        GameHUD.ClearPrompt(this);
        if (painelLoja != null) painelLoja.SetActive(false);
        cursorAnterior = Cursor.lockState;
        cursorEstavaVisivel = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (movimentoJogador != null) { movimentoEstavaAtivo = movimentoJogador.enabled; movimentoJogador.enabled = false; }
        if (olharJogador != null) { olharEstavaAtivo = olharJogador.enabled; olharJogador.enabled = false; }
        if (animadorLojista != null && animadorLojista.isHuman)
        {
            cabecaLojista = animadorLojista.GetBoneTransform(HumanBodyBones.Head);
            if (cabecaLojista != null) rotacaoOriginalCabeca = cabecaLojista.localRotation;
        }
        GameHUD.OpenShop(inventario);
    }

    public void FecharLoja()
    {
        GameHUD.CloseShop();
        EncerrarLoja();
    }

    private void EncerrarLoja()
    {
        if (!lojaAberta) return;
        lojaAberta = false;
        if (cabecaLojista != null) cabecaLojista.localRotation = rotacaoOriginalCabeca;
        cabecaLojista = null;
        if (movimentoJogador != null) movimentoJogador.enabled = movimentoEstavaAtivo;
        if (olharJogador != null) olharJogador.enabled = olharEstavaAtivo;
        Cursor.lockState = cursorAnterior;
        Cursor.visible = cursorEstavaVisivel;
    }

    private void LateUpdate()
    {
        if (!lojaAberta) return;
        if (raizLojista != null && cameraJogador != null)
        {
            Vector3 direcao = cameraJogador.transform.position - raizLojista.position;
            direcao.y = 0f;
            if (direcao.sqrMagnitude > 0.01f)
                raizLojista.rotation = Quaternion.Slerp(raizLojista.rotation, Quaternion.LookRotation(direcao), Time.unscaledDeltaTime * 2f);
        }
        if (cabecaLojista != null)
        {
            float aceno = Mathf.Sin(Time.unscaledTime * 2f) * 1.4f;
            cabecaLojista.localRotation = rotacaoOriginalCabeca * Quaternion.Euler(aceno, 0f, 0f);
        }
    }

    private void OnDisable()
    {
        GameHUD.ClearPrompt(this);
        if (lojaAberta) { GameHUD.CloseShop(); EncerrarLoja(); }
    }
}
