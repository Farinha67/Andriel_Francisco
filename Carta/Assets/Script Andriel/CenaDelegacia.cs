using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class CenaDelegacia : MonoBehaviour
{
    [Header("Player")]
    public Transform jogador;
    [Header("Officer")]
    public Transform oficial;
    public float distanciaInteracao = 3f;
    [Header("Police car")]
    public GameObject carroPolicia;
    public Transform pontoChegada;
    public Transform pontoEntradaCarro;
    public float velocidadeCarro = 8f;
    public float distanciaCarro = 3f;
    [SerializeField] private AudioClip efeitoSonoroSirenePolicia;
    [Header("Officer walking")]
    public RuntimeAnimatorController walkController;
    public float velocidadeCaminhada = 1.7f;
    [Header("Next scene")]
    public string nomeCenaInterrogatorio = "InterrogatorioFinal";
    public float duracaoFade = 2f;
    [Header("Dialogue")]
    public float tempoDialogo = 3f;
    [SerializeField] private AudioClip efeitoSonoroFalas;

    private bool conversando;
    private bool dialogoConcluido;
    private bool podeConversar;
    private bool fim;

    private void Start()
    {
        GameHUD.SetDialogueSound(efeitoSonoroFalas);
        if (carroPolicia != null) carroPolicia.SetActive(false);
        GameHUD.SetTask("V\u00E1 \u00E0 delegacia e fale com um oficial");
        GameHUD.SetTaskDetails("Aproxime-se e aperte E para conversar.");
    }

    private void Update()
    {
        if (jogador == null || fim || Time.timeScale == 0f || GameHUD.IsShopOpen || GameHUD.IsDialogueOpen)
        {
            GameHUD.ClearPrompt(this);
            return;
        }
        podeConversar = !dialogoConcluido && !conversando && oficial != null &&
                         DistanciaHorizontal(jogador.position, oficial.position) <= distanciaInteracao;
        if (podeConversar)
        {
            GameHUD.SetPrompt(this, "E  -  Falar com o oficial", 20);
            if (Input.GetKeyDown(KeyCode.E) && GameHUD.IsPrimaryPrompt(this))
            {
                dialogoConcluido = true;
                podeConversar = false;
                GameHUD.ClearPrompt(this);
                StartCoroutine(SequenciaDelegacia());
            }
        }
        else GameHUD.ClearPrompt(this);
    }

    private float DistanciaHorizontal(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }

    private IEnumerator Falar(string fala, float duracao)
    {
        GameHUD.ShowDialogue(fala);
        yield return new WaitForSeconds(duracao);
        GameHUD.HideDialogue();
    }

    private IEnumerator SequenciaDelegacia()
    {
        conversando = true;
        GameHUD.SetTask("Converse com o oficial");
        GameHUD.SetTaskDetails("Espere a viatura com o oficial.");
        yield return Falar("Oficial: Encontramos seu carro na estrada.", tempoDialogo);
        yield return Falar("Oficial: Sua av\u00F3 est\u00E1 com os socorristas. Ela estava ao lado do carro, perto do tapete.", 4f);
        yield return Falar("Neto: Ouvi a batida e fui procurar por ela. S\u00F3 encontrei o tapete no ch\u00E3o.", 4f);
        yield return Falar("Oficial: Ela j\u00E1 est\u00E1 sendo atendida. Agora preciso entender o que aconteceu.", 4f);
        yield return Falar("Oficial: Vamos at\u00E9 a delegacia. Voc\u00EA me conta com calma.", 3.5f);
        yield return Falar("Oficial: A viatura est\u00E1 chegando. Vamos esperar aqui.", 3f);

        if (carroPolicia != null)
        {
            carroPolicia.SetActive(true);
            TocarSireneDaViatura();
            if (pontoChegada != null)
            {
                while (DistanciaHorizontal(carroPolicia.transform.position, pontoChegada.position) > 0.2f)
                {
                    Vector3 direcao = pontoChegada.position - carroPolicia.transform.position;
                    direcao.y = 0f;
                    if (direcao.sqrMagnitude > 0.001f)
                        carroPolicia.transform.rotation = Quaternion.Slerp(carroPolicia.transform.rotation, Quaternion.LookRotation(direcao), Time.deltaTime * 3f);
                    carroPolicia.transform.position = Vector3.MoveTowards(carroPolicia.transform.position, pontoChegada.position, velocidadeCarro * Time.deltaTime);
                    yield return null;
                }
            }
        }
        Rigidbody carroCorpo = carroPolicia != null ? carroPolicia.GetComponent<Rigidbody>() : null;
        if (carroCorpo != null)
        {
            carroCorpo.linearVelocity = Vector3.zero;
            carroCorpo.angularVelocity = Vector3.zero;
            carroCorpo.isKinematic = true;
        }
        yield return StartCoroutine(AcompanharAteViatura());
    }

    private void TocarSireneDaViatura()
    {
        if (carroPolicia == null || efeitoSonoroSirenePolicia == null)
            return;

        AudioSource sirene = carroPolicia.AddComponent<AudioSource>();
        sirene.clip = efeitoSonoroSirenePolicia;
        sirene.playOnAwake = false;
        sirene.loop = false;
        sirene.volume = 0.8f;
        sirene.spatialBlend = 0.35f;
        sirene.minDistance = 8f;
        sirene.maxDistance = 80f;
        sirene.Play();
    }

    private IEnumerator AcompanharAteViatura()
    {
        if (jogador == null || carroPolicia == null)
        {
            Debug.LogError("CenaDelegacia: jogador ou viatura não foi atribuído.");
            yield break;
        }

        conversando = true;
        GameHUD.ClearPrompt(this);
        GameHUD.SetTask("Acompanhe o oficial até a viatura");
        GameHUD.SetTaskDetails("O depoimento continua na delegacia.");
        yield return Falar("Oficial: Vem. A viatura já chegou.", 2.8f);

        MonoBehaviour movimento = jogador.GetComponent<PlayerMovement>();
        MonoBehaviour olhar = jogador.GetComponentInChildren<MouseLook>(true);
        MonoBehaviour interacaoCarro = jogador.GetComponent<PlayerVehicleInteraction>();
        CharacterController controlador = jogador.GetComponent<CharacterController>();
        bool movimentoAtivo = movimento != null && movimento.enabled;
        bool olharAtivo = olhar != null && olhar.enabled;
        bool interacaoAtiva = interacaoCarro != null && interacaoCarro.enabled;
        bool controladorAtivo = controlador != null && controlador.enabled;
        Animator animacaoOficial = oficial != null ? oficial.GetComponentInChildren<Animator>(true) : null;

        if (movimento != null) movimento.enabled = false;
        if (olhar != null) olhar.enabled = false;
        if (interacaoCarro != null) interacaoCarro.enabled = false;
        if (controlador != null) controlador.enabled = false;
        if (animacaoOficial != null)
        {
            animacaoOficial.applyRootMotion = false;
            if (walkController != null) animacaoOficial.runtimeAnimatorController = walkController;
            DefinirAnimacaoCaminhada(animacaoOficial, true);
        }

        Vector3 destinoJogador = CalcularParadaAoLadoDaViatura();
        Vector3 destinoOficial = destinoJogador - carroPolicia.transform.forward * 1.15f;
        if (oficial != null) destinoOficial.y = oficial.position.y;

        GameHUD.SetFade(0f);
        while (Vector3.Distance(jogador.position, destinoJogador) > 0.12f ||
               (oficial != null && Vector3.Distance(oficial.position, destinoOficial) > 0.12f))
        {
            float passo = Mathf.Max(0.1f, velocidadeCaminhada) * Time.deltaTime;
            MoverPersonagem(jogador, destinoJogador, passo);
            if (oficial != null) MoverPersonagem(oficial, destinoOficial, passo * 1.08f);


            yield return null;
        }

        jogador.position = destinoJogador;
        if (oficial != null) oficial.position = destinoOficial;
        if (animacaoOficial != null) DefinirAnimacaoCaminhada(animacaoOficial, false);
        if (movimento != null) movimento.enabled = movimentoAtivo;
        if (olhar != null) olhar.enabled = olharAtivo;
        if (interacaoCarro != null) interacaoCarro.enabled = interacaoAtiva;
        if (controlador != null) controlador.enabled = controladorAtivo;

        GameHUD.SetTask("Chegando à delegacia...");
        GameHUD.SetTaskDetails("");
        yield return Falar("Oficial: Certo. Vamos terminar essa conversa na delegacia.", 2.5f);
        yield return StartCoroutine(Fade(1f));
        fim = true;
        if (Application.CanStreamedLevelBeLoaded(nomeCenaInterrogatorio))
        {
            SceneManager.LoadScene(nomeCenaInterrogatorio);
        }
        else
        {
            fim = false;
            GameHUD.SetFade(0f);
            GameHUD.SetTask("N\u00E3o foi poss\u00EDvel continuar");
            GameHUD.SetTaskDetails("A pr\u00F3xima cena n\u00E3o est\u00E1 no Build Profiles.");
            Debug.LogError("CenaDelegacia: next scene '" + nomeCenaInterrogatorio + "' is not included in Build Profiles.");
        }
    }

    private Vector3 CalcularParadaAoLadoDaViatura()
    {
        Transform viatura = carroPolicia.transform;
        Vector3 referenciaPorta = pontoEntradaCarro != null
            ? pontoEntradaCarro.position
            : viatura.position + viatura.right;

        Vector3 lateral = Vector3.ProjectOnPlane(referenciaPorta - viatura.position, Vector3.up);
        if (lateral.sqrMagnitude < 0.01f) lateral = viatura.right;
        lateral.Normalize();

        Renderer[] renderers = carroPolicia.GetComponentsInChildren<Renderer>();
        Bounds limites = new Bounds(viatura.position, new Vector3(2.4f, 1.8f, 4.5f));
        bool encontrouRenderer = false;
        foreach (Renderer renderer in renderers)
        {
            if (renderer == null || !renderer.enabled) continue;
            if (!encontrouRenderer)
            {
                limites = renderer.bounds;
                encontrouRenderer = true;
            }
            else limites.Encapsulate(renderer.bounds);
        }

        Vector3 frente = Vector3.ProjectOnPlane(viatura.forward, Vector3.up).normalized;
        Vector3 extensao = limites.extents;
        float meiaLargura = Mathf.Abs(lateral.x) * extensao.x + Mathf.Abs(lateral.z) * extensao.z;
        float meioComprimento = Mathf.Abs(frente.x) * extensao.x + Mathf.Abs(frente.z) * extensao.z;
        float posicaoLongitudinal = Vector3.Dot(referenciaPorta - limites.center, frente);
        posicaoLongitudinal = Mathf.Clamp(posicaoLongitudinal, -meioComprimento * 0.65f, meioComprimento * 0.65f);

        Vector3 parada = limites.center + lateral * (meiaLargura + 0.85f) + frente * posicaoLongitudinal;
        parada.y = jogador.position.y;
        return parada;
    }
    private void MoverPersonagem(Transform personagem, Vector3 destino, float passo)
    {
        Vector3 direcao = destino - personagem.position;
        direcao.y = 0f;
        if (direcao.sqrMagnitude > 0.001f)
        {
            Quaternion rotacao = Quaternion.LookRotation(direcao);
            personagem.rotation = Quaternion.Slerp(personagem.rotation, rotacao, Time.deltaTime * 4f);
        }
        personagem.position = Vector3.MoveTowards(personagem.position, destino, passo);
    }

    private void DefinirAnimacaoCaminhada(Animator animator, bool andando)
    {
        foreach (AnimatorControllerParameter parametro in animator.parameters)
        {
            if (parametro.type == AnimatorControllerParameterType.Bool &&
                (parametro.name == "Andando" || parametro.name == "Walking"))
            {
                animator.SetBool(parametro.name, andando);
                return;
            }
        }
    }

    private IEnumerator Fade(float destino)
    {
        float tempo = 0f;
        while (tempo < duracaoFade)
        {
            tempo += Time.unscaledDeltaTime;
            GameHUD.SetFade(Mathf.Lerp(0f, destino, Mathf.Clamp01(tempo / duracaoFade)));
            yield return null;
        }
        GameHUD.SetFade(destino);
    }

    private void OnDisable()
    {
        GameHUD.ClearPrompt(this);
        GameHUD.HideDialogue();
    }
}
