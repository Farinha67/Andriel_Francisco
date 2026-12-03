using UnityEngine;

public class BedInteraction : MonoBehaviour
{
    [Header("Player")]
    public Transform player;
    public float distanciaInteracao = 2.5f;

    private void Start()
    {
        if (player == null)
        {
            GameObject obj = GameObject.FindGameObjectWithTag("Player");
            if (obj != null) player = obj.transform;
        }
    }

    private void Update()
    {
        bool liberado = Scene1Manager.Instance != null && Scene1Manager.Instance.PodeDescansar();
        bool perto = player != null && Vector3.Distance(player.position, transform.position) <= distanciaInteracao;
        bool mostrar = perto && liberado && Time.timeScale > 0f && !GameHUD.IsShopOpen && !GameHUD.IsDialogueOpen;
        if (mostrar)
        {
            GameHUD.SetPrompt(this, "E  -  Dormir e continuar", 20);
            if (Input.GetKeyDown(KeyCode.E) && GameHUD.IsPrimaryPrompt(this)) Scene1Manager.Instance.IniciarSono();
        }
        else GameHUD.ClearPrompt(this);
    }

    private void OnDisable() { GameHUD.ClearPrompt(this); }
}
