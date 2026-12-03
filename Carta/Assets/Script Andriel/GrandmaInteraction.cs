using UnityEngine;
using System.Collections;

public class GrandmaInteraction : MonoBehaviour
{
    public Transform player;
    public float distanciaInteracao = 3f;
    private bool conversando;
    private bool conversaTerminada;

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
        bool liberada = Scene1Manager.Instance != null && Scene1Manager.Instance.PodeFalarComAvo();
        bool perto = player != null && Vector3.Distance(player.position, transform.position) <= distanciaInteracao;
        bool mostrar = perto && liberada && !conversando && !conversaTerminada && Time.timeScale > 0f &&
                       !GameHUD.IsShopOpen && !GameHUD.IsDialogueOpen;
        if (mostrar)
        {
            GameHUD.SetPrompt(this, "E  -  Conversar com a vov\u00F3", 20);
            if (Input.GetKeyDown(KeyCode.E) && GameHUD.IsPrimaryPrompt(this)) StartCoroutine(IniciarConversa());
        }
        else GameHUD.ClearPrompt(this);
    }

    private IEnumerator IniciarConversa()
    {
        conversando = true;
        yield return StartCoroutine(Scene1Manager.Instance.ConversaComAvo());
        conversaTerminada = true;
        conversando = false;
        GameHUD.ClearPrompt(this);
    }

    private void OnDisable() { GameHUD.ClearPrompt(this); }
}
