using UnityEngine;

public class CarDropZone : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public PickupItem pickupItem;
    public BoxCounter boxCounter;
    [Header("Settings")]
    public float distanciaInteracao = 4f;
    public int maxCaixas = 5;
    private int caixasColocadas;
    public bool Lotado { get { return caixasColocadas >= maxCaixas; } }

    private void Start()
    {
        if (player == null)
        {
            GameObject obj = GameObject.FindGameObjectWithTag("Player");
            if (obj != null) player = obj.transform;
        }
        if (pickupItem == null && player != null) pickupItem = player.GetComponent<PickupItem>();
    }

    public bool JogadorPerto()
    {
        return player != null && Vector3.Distance(player.position, transform.position) <= distanciaInteracao;
    }

    public void ColocarCaixa(PickupItem jogador)
    {
        if (Lotado || jogador == null || !jogador.TemCaixa() || !JogadorPerto()) return;
        jogador.DepositarCaixa();
        caixasColocadas++;
        if (boxCounter != null) boxCounter.AddBox();
        if (Scene1Manager.Instance != null) Scene1Manager.Instance.CaixaColocada();
        Debug.Log("Caixas colocadas: " + caixasColocadas + "/" + maxCaixas);
    }

}
