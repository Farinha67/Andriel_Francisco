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
    [Header("Next scene")]
    public string nomeCenaInterrogatorio = "InterrogatorioFinal";
    public float duracaoFade = 2f;
    [Header("Dialogue")]
    public float tempoDialogo = 3f;

    private bool conversando;
    private bool dialogoConcluido;
    private bool aguardandoEntrada;
    private bool podeConversar;
    private bool podeEntrar;
    private bool fim;

    private void Start()
    {
        if (carroPolicia != null) carroPolicia.SetActive(false);
        GameHUD.SetTask("Va a delegacia e fale com um oficial");
        GameHUD.SetTaskDetails("Aproxime-se e aperte E para conversar.");
    }

    private void Update()
    {
        if (jogador == null || fim || Time.timeScale == 0f || GameHUD.IsShopOpen || GameHUD.IsDialogueOpen)
        {
            GameHUD.ClearPrompt(this);
            return;
        }
        podeConversar = !dialogoConcluido && !conversando && !aguardandoEntrada && oficial != null &&
                         DistanciaHorizontal(jogador.position, oficial.position) <= distanciaInteracao;
        podeEntrar = aguardandoEntrada && !conversando && DistanciaDoPontoDeEntrada() <= distanciaCarro;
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
        else if (podeEntrar)
        {
            GameHUD.SetPrompt(this, "E  -  Entrar na viatura", 20);
            if (Input.GetKeyDown(KeyCode.E) && GameHUD.IsPrimaryPrompt(this)) StartCoroutine(EntrarNaViatura());
        }
        else GameHUD.ClearPrompt(this);
    }

    private float DistanciaDoPontoDeEntrada()
    {
        Transform alvo = pontoEntradaCarro != null ? pontoEntradaCarro : (carroPolicia != null ? carroPolicia.transform : null);
        return alvo == null ? float.MaxValue : DistanciaHorizontal(jogador.position, alvo.position);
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
        GameHUD.SetTaskDetails("Acompanhe as informacoes.");
        yield return Falar("Oficial: Encontramos seu carro.", tempoDialogo);
        yield return Falar("Oficial: Mas precisamos conversar sobre uma coisa.", tempoDialogo);
        yield return Falar("Oficial: Sua av\u00F3 foi encontrada no tapete que estava sobre o veiculo.", 4f);
        yield return Falar("Jogador: O que?! Eu nao sabia de nada!", tempoDialogo);
        yield return Falar("Oficial: Precisamos entender o que aconteceu.", tempoDialogo);
        yield return Falar("Oficial: Me acompanhe ate a delegacia. Precisamos fazer algumas perguntas.", 4f);
        yield return Falar("Oficial: Entre na viatura, por favor.", 3f);

        if (carroPolicia != null)
        {
            carroPolicia.SetActive(true);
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
        aguardandoEntrada = true;
        conversando = false;
        GameHUD.SetTask("Entre na viatura policial");
        GameHUD.SetTaskDetails("Aproxime-se e aperte E.");
    }

    private IEnumerator EntrarNaViatura()
    {
        conversando = true;
        aguardandoEntrada = false;
        podeEntrar = false;
        GameHUD.ClearPrompt(this);
        GameHUD.SetTask("Seguindo para a delegacia...");
        GameHUD.SetTaskDetails("");
        yield return Falar("Jogador: Vamos.", 1f);
        yield return StartCoroutine(Fade(1f));
        fim = true;
        if (Application.CanStreamedLevelBeLoaded(nomeCenaInterrogatorio)) SceneManager.LoadScene(nomeCenaInterrogatorio);
        else
        {
            fim = false;
            GameHUD.SetFade(0f);
            GameHUD.SetTask("Nao foi possivel continuar");
            GameHUD.SetTaskDetails("A proxima cena nao esta no Build Profiles.");
            Debug.LogError("CenaDelegacia: next scene '" + nomeCenaInterrogatorio + "' is not included in Build Profiles.");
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
