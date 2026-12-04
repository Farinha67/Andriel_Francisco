using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Collider))]
public class NaxtStages : MonoBehaviour
{
    [SerializeField] private string cenaParaCarregar = "CutScene";

    private bool carregandoCena;

    private void Awake()
    {
        Collider gatilho = GetComponent<Collider>();
        if (gatilho != null)
            gatilho.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (carregandoCena || other == null || !other.CompareTag("Player"))
            return;

        if (string.IsNullOrWhiteSpace(cenaParaCarregar))
        {
            Debug.LogError("NaxtStages: escolha a cena que este trigger deve carregar.", this);
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(cenaParaCarregar))
        {
            Debug.LogError("NaxtStages: a cena '" + cenaParaCarregar + "' não está nas cenas do build.", this);
            return;
        }

        carregandoCena = true;
        SceneManager.LoadScene(cenaParaCarregar);
    }
}
