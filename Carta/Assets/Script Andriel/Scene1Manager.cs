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
            caixas = 5;
            conversaLiberada = true;
            conversaIniciada = true;
            descansoLiberado = true;

            if (grandma != null)
            {
                if (grandma.tapete != null)
                {
                    if (grandma.pontoTapete != null)
                        grandma.tapete.transform.SetPositionAndRotation(grandma.pontoTapete.position, grandma.pontoTapete.rotation);
                    grandma.tapete.SetActive(true);
                }
                grandma.gameObject.SetActive(false);
            }

            GameHUD.SetTask("Venda as maçãs e siga viagem");
            GameHUD.SetTaskDetails("Converse com o lojista. Depois, descanse antes de partir.");
            return;
        }
        GameHUD.SetTask("Leve as caixas at\u00E9 o carro");
        GameHUD.SetTaskDetails("Caixas: 0/5  -  Extra: venda as ma\u00E7\u00E3s coletadas.");
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    public void CaixaColocada()
    {
        if (conversaLiberada || caixas >= 5) return;
        caixas = Mathf.Min(caixas + 1, 5);
        if (caixas < 5)
        {
            GameHUD.SetTask("Leve as caixas at\u00E9 o carro");
            GameHUD.SetTaskDetails("Caixas: " + caixas + "/5  -  Extra: venda as ma\u00E7\u00E3s coletadas.");
        }
        else
        {
            conversaLiberada = true;
            GameHUD.SetTask("Converse com sua av\u00F3");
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
        yield return Falar("Neto: Pronto, v\u00F3. As caixas j\u00E1 est\u00E3o no carro.");
        yield return Falar("V\u00F3: At\u00E9 que enfim! J\u00E1 achei que a gente s\u00F3 ia sair amanh\u00E3.");
        yield return Falar("Neto: A senhora vai mesmo em cima daquele tapete?");
        yield return Falar("V\u00F3: Vou. J\u00E1 deixei tudo pronto.");
        yield return Falar("Neto: V\u00F3, isso n\u00E3o vai dar certo...");
        yield return Falar("V\u00F3: Para de enrolar e vem me ajudar, menino.");
        if (grandma != null) grandma.IrAteCarro();
        else Debug.LogError("Scene1Manager: grandma reference is missing.");
    }

    public void AvoChegouAoCarro() { StartCoroutine(SequenciaDescanso()); }

    private IEnumerator SequenciaDescanso()
    {
        yield return Falar("Neto: Pronto, v\u00F3. Vou descansar um pouco antes de pegar a estrada.");
        descansoLiberado = true;
        GameHUD.SetTask("Descanse antes de partir");
        GameHUD.SetTaskDetails("V\u00E1 at\u00E9 a cama e aperte E para dormir.");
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
            GameHUD.SetTask("N\u00E3o foi poss\u00EDvel continuar a viagem");
            GameHUD.SetTaskDetails("Confira a pr\u00F3xima cena no Build Profiles.");
        }
    }
}
