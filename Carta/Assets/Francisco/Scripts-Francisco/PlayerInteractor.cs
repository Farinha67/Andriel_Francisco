using UnityEngine;

public class PlayerInteractor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera cameraJogador;
    [SerializeField] private InventoryManager inventario;
    [SerializeField] private GameObject painelLoja;
    [Header("Collection")]
    [SerializeField] private float alcance = 10f;
    [SerializeField] private LayerMask camadasColetaveis = ~0;
    private WorldItem itemMirado;

    private void Awake()
    {
        if (cameraJogador == null) cameraJogador = GetComponentInChildren<Camera>(true);
        if (inventario == null) inventario = FindFirstObjectByType<InventoryManager>();
    }

    private void Update()
    {
        if (Time.timeScale == 0f || GameHUD.IsShopOpen || GameHUD.IsDialogueOpen ||
            (painelLoja != null && painelLoja.activeInHierarchy))
        {
            AtualizarItemMirado(null);
            return;
        }
        WorldItem alvo = EncontrarItemMirado();
        AtualizarItemMirado(alvo);
        if (alvo != null && Input.GetKeyDown(KeyCode.E) && GameHUD.IsPrimaryPrompt(this)) TentarColetar(alvo);
    }

    private WorldItem EncontrarItemMirado()
    {
        if (cameraJogador == null) return null;
        Ray raio = cameraJogador.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (!Physics.Raycast(raio, out RaycastHit hit, alcance, camadasColetaveis, QueryTriggerInteraction.Ignore)) return null;
        WorldItem item = hit.collider.GetComponentInParent<WorldItem>();
        return item != null && item.CompareTag("Item") && item.Dados != null ? item : null;
    }

    private void AtualizarItemMirado(WorldItem item)
    {
        if (itemMirado == item) return;
        if (itemMirado != null) GameHUD.ClearPrompt(this);
        itemMirado = item;
        if (itemMirado != null) GameHUD.SetPrompt(this, "E  -  Pegar ma\u00E7\u00E3", 10);
    }

    private void TentarColetar(WorldItem item)
    {
        if (inventario == null) inventario = FindFirstObjectByType<InventoryManager>();
        if (inventario == null)
        {
            GameHUD.ShowToast("Voc\u00EA precisa da sacola para guardar as ma\u00E7\u00E3s.");
            return;
        }
        if (item == null || item.Dados == null) return;
        string nome = item.Dados.nomeItem;
        inventario.AdicionarItem(item.Dados);
        GameHUD.ShowToast(nome + " guardada na sacola.");
        GameHUD.ClearPrompt(this);
        itemMirado = null;
        Destroy(item.gameObject);
    }

    private void OnDisable() { GameHUD.ClearPrompt(this); }
}
