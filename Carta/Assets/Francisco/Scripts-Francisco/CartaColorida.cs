using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class CartaColorida : MonoBehaviour
{
    [Header("Configura??es")]
    [SerializeField] private Image imagem;
    [SerializeField] private float duracaoFade = 3.2f;
    [SerializeField] private float intervalo = 1.2f;

    private static readonly Color[] Paleta =
    {
        new Color(0.99f, 0.94f, 0.82f, 1f), // papel creme
        new Color(0.82f, 0.91f, 0.84f, 1f), // verde suave
        new Color(0.94f, 0.84f, 0.74f, 1f)  // areia quente
    };

    private void Start()
    {
        if (imagem == null)
            imagem = GetComponent<Image>();

        if (imagem != null)
            StartCoroutine(AlternarCores());
    }

    private IEnumerator AlternarCores()
    {
        Color corAtual = imagem.color;
        int indice = 0;

        while (true)
        {
            Color proximaCor = Paleta[indice % Paleta.Length];
            indice++;
            float tempo = 0f;

            while (tempo < duracaoFade)
            {
                tempo += Time.deltaTime;
                float progresso = Mathf.Clamp01(tempo / duracaoFade);
                imagem.color = Color.Lerp(corAtual, proximaCor, progresso);
                yield return null;
            }

            corAtual = proximaCor;
            yield return new WaitForSeconds(intervalo);
        }
    }
}
