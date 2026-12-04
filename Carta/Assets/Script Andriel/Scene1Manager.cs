using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class Scene1Manager : MonoBehaviour
{
    public static Scene1Manager Instance;

    [Header("Grandma and rug")]
    public GrandmaToCar grandma;

    [Header("Next scene")]
    public string proximaCena = "DriveGame";
    public float tempoTelaPreta = 5f;

    private int caixas;
    private bool conversaLiberada;
    private bool conversaIniciada;
    private bool descansoLiberado;
    private bool dormindo;

    public bool PodeFalarComAvo() { return conversaLiberada && !conversaIniciada; }
    public bool PodeDescansar() { return descansoLiberado && !dormindo; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        GameHUD.EnsureCreated();
    }

    private void Start()
    {
        if (SceneManager.GetActiveScene().name == "DriveGame")
        {
            PrepararEtapaDeDirecao();
            return;
        }

        GameHUD.SetTask("Leve as caixas até o carro");
        GameHUD.SetTaskDetails("Caixas: 0/5  -  Extra: venda os parafusos coletados.");
    }

    private void PrepararEtapaDeDirecao()
    {
        foreach (BedInteraction cama in FindObjectsByType<BedInteraction>(FindObjectsSortMode.None))
            cama.enabled = false;
        foreach (NPCShopInteraction loja in FindObjectsByType<NPCShopInteraction>(FindObjectsSortMode.None))
            loja.enabled = false;

        GameObject objetoCarro = GameObject.Find("Free Racing Car Gray Variant");
        if (objetoCarro != null)
        {
            Bounds limitesCarro = ObterLimitesVisuais(objetoCarro.transform, new Vector3(4f, 1.8f, 7f));
            GarantirColisorDoCarro(objetoCarro, limitesCarro);

            CarController carroDeViagem = objetoCarro.GetComponent<CarController>();
            if (carroDeViagem == null)
                carroDeViagem = objetoCarro.AddComponent<CarController>();

            Transform pontoSaida = GarantirPontoDeSaida(objetoCarro.transform, limitesCarro);
            Transform pontoMotorista = GarantirPontoMotorista(objetoCarro.transform, limitesCarro);
            carroDeViagem.ConfigurarParaViagem(pontoSaida, pontoMotorista);
            PosicionarJogadorAoLadoDoCarro(objetoCarro.transform, pontoSaida);

            if (grandma != null && grandma.tapete != null)
                ColocarTapeteNoCarro(grandma.tapete, objetoCarro.transform);
        }
        else
        {
            Debug.LogError("DriveGame: o carro Free Racing Car Gray Variant não foi encontrado.");
            GameHUD.SetTask("O carro não está disponível");
            GameHUD.SetTaskDetails("Confira o veículo da DriveGame.");
        }

        if (grandma != null)
            grandma.gameObject.SetActive(false);

        GameHUD.SetTask("Entre no carro e siga viagem.");
        GameHUD.SetTaskDetails("F: entrar · W/S: acelerar ou dar ré · A/D: virar · Espaço: frear.");
    }

    private static Bounds ObterLimitesVisuais(Transform raiz, Vector3 tamanhoPadrao)
    {
        Renderer[] renderers = raiz.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return new Bounds(raiz.position, tamanhoPadrao);

        Bounds limites = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            limites.Encapsulate(renderers[i].bounds);
        return limites;
    }

    private static void GarantirColisorDoCarro(GameObject objetoCarro, Bounds limites)
    {
        if (objetoCarro.GetComponentInChildren<Collider>(true) != null)
            return;

        BoxCollider colisor = objetoCarro.AddComponent<BoxCollider>();
        Vector3 escala = objetoCarro.transform.lossyScale;
        colisor.center = objetoCarro.transform.InverseTransformPoint(limites.center);
        colisor.size = new Vector3(
            limites.size.x / Mathf.Max(0.01f, Mathf.Abs(escala.x)),
            limites.size.y / Mathf.Max(0.01f, Mathf.Abs(escala.y)),
            limites.size.z / Mathf.Max(0.01f, Mathf.Abs(escala.z)));
    }

    private static Transform GarantirPontoMotorista(Transform raizCarro, Bounds limites)
    {
        Transform ponto = raizCarro.Find("DriverSeatPoint");
        if (ponto != null)
            return ponto;

        GameObject objetoPonto = new GameObject("DriverSeatPoint");
        ponto = objetoPonto.transform;
        ponto.SetParent(raizCarro, false);

        Vector3 escala = raizCarro.lossyScale;
        Vector3 tamanhoLocal = new Vector3(
            limites.size.x / Mathf.Max(0.01f, Mathf.Abs(escala.x)),
            limites.size.y / Mathf.Max(0.01f, Mathf.Abs(escala.y)),
            limites.size.z / Mathf.Max(0.01f, Mathf.Abs(escala.z)));
        Vector3 centroLocal = raizCarro.InverseTransformPoint(limites.center);
        float baseLocalY = centroLocal.y - tamanhoLocal.y * 0.5f;
        ponto.localPosition = new Vector3(
            -tamanhoLocal.x * 0.14f,
            baseLocalY + tamanhoLocal.y * 0.82f,
            centroLocal.z - tamanhoLocal.z * 0.02f);
        ponto.localRotation = Quaternion.identity;
        return ponto;
    }

    private static Transform GarantirPontoDeSaida(Transform raizCarro, Bounds limites)
    {
        Transform ponto = raizCarro.Find("PlayerExitPoint");
        if (ponto == null)
        {
            GameObject objetoPonto = new GameObject("PlayerExitPoint");
            ponto = objetoPonto.transform;
            ponto.SetParent(raizCarro, false);
        }

        Vector3 escala = raizCarro.lossyScale;
        float metadeLarguraLocal = limites.size.x / (2f * Mathf.Max(0.01f, Mathf.Abs(escala.x)));
        ponto.localPosition = new Vector3(-(metadeLarguraLocal + 0.45f), 0f, 0f);
        ponto.localRotation = Quaternion.identity;
        return ponto;
    }

    private static void PosicionarJogadorAoLadoDoCarro(Transform carro, Transform pontoSaida)
    {
        GameObject jogador = GameObject.FindGameObjectWithTag("Player");
        if (jogador == null)
            jogador = GameObject.Find("Player");
        if (jogador == null)
        {
            Debug.LogError("DriveGame: o jogador não foi encontrado.");
            return;
        }

        CharacterController controlador = jogador.GetComponent<CharacterController>();
        if (controlador != null)
            controlador.enabled = false;

        Vector3 direcaoCarro = carro.position - pontoSaida.position;
        direcaoCarro.y = 0f;
        Quaternion rotacao = direcaoCarro.sqrMagnitude > 0.01f
            ? Quaternion.LookRotation(direcaoCarro.normalized)
            : carro.rotation;
        jogador.transform.SetPositionAndRotation(pontoSaida.position, rotacao);

        if (controlador != null)
            controlador.enabled = true;
    }

    private static void ColocarTapeteNoCarro(GameObject tapete, Transform carro)
    {
        if (tapete == null || carro == null)
            return;

        tapete.SetActive(true);
        tapete.transform.SetParent(carro, true);
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    public void CaixaColocada()
    {
        if (conversaLiberada || caixas >= 5) return;
        caixas = Mathf.Min(caixas + 1, 5);
        if (caixas < 5)
        {
            GameHUD.SetTask("Leve as caixas até o carro");
            GameHUD.SetTaskDetails("Caixas: " + caixas + "/5  -  Extra: venda os parafusos coletados.");
        }
        else
        {
            conversaLiberada = true;
            GameHUD.SetTask("Converse com sua avó");
            GameHUD.SetTaskDetails("Aproxime-se dela e aperte E.");
        }
    }

    public IEnumerator Falar(string mensagem)
    {
        GameHUD.ShowDialogue(mensagem);
        yield return new WaitForSeconds(2.7f);
        GameHUD.HideDialogue();
    }

    public IEnumerator ConversaComAvo()
    {
        if (!PodeFalarComAvo()) yield break;
        conversaIniciada = true;
        yield return Falar("Neto: Pronto, vó. As caixas já estão no carro.");
        yield return Falar("Vó: Até que enfim! Já achei que a gente só ia sair amanhã.");
        yield return Falar("Neto: A senhora vai mesmo em cima daquele tapete?");
        yield return Falar("Vó: Vou. Já deixei tudo pronto.");
        yield return Falar("Neto: Vó, isso não vai dar certo...");
        yield return Falar("Vó: Para de enrolar e vem me ajudar, menino.");
        if (grandma != null) grandma.IrAteCarro();
        else Debug.LogError("Scene1Manager: grandma reference is missing.");
    }

    public void AvoChegouAoCarro() { StartCoroutine(SequenciaDescanso()); }

    private IEnumerator SequenciaDescanso()
    {
        yield return Falar("Neto: Pronto, vó. Vou descansar um pouco antes de pegar a estrada.");
        descansoLiberado = true;
        GameHUD.SetTask("Descanse antes de partir");
        GameHUD.SetTaskDetails("Vá até a cama e aperte E para dormir.");
    }

    public void IniciarSono()
    {
        if (!PodeDescansar()) return;
        dormindo = true;
        StartCoroutine(DormirETrocarCena());
    }

    private IEnumerator DormirETrocarCena()
    {
        GameHUD.SetTask("Descansando...");
        GameHUD.SetTaskDetails("");
        GameHUD.HideDialogue();
        const float fadeDuration = 2f;
        float tempo = 0f;
        while (tempo < fadeDuration)
        {
            tempo += Time.unscaledDeltaTime;
            GameHUD.SetFade(Mathf.Clamp01(tempo / fadeDuration));
            yield return null;
        }
        GameHUD.SetFade(1f);
        yield return new WaitForSecondsRealtime(tempoTelaPreta);
        if (Application.CanStreamedLevelBeLoaded(proximaCena)) SceneManager.LoadScene(proximaCena);
        else
        {
            Debug.LogError("Scene1Manager: next scene '" + proximaCena + "' is not in Build Profiles.");
            dormindo = false;
            GameHUD.SetFade(0f);
            GameHUD.SetTask("Não foi possível continuar a viagem");
            GameHUD.SetTaskDetails("Confira a próxima cena no Build Profiles.");
        }
    }
}
