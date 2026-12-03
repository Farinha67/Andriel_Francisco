using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    [Header("Pause panel")]
    [SerializeField] private GameObject pausePainel;
    [Header("Settings")]
    [SerializeField] private KeyCode teclaPause = KeyCode.Escape;
    [SerializeField] private bool iniciarPausado = false;
    private bool pausado;

    private void Start()
    {
        pausado = iniciarPausado;
        if (pausePainel != null) pausePainel.SetActive(pausado);
        AtualizarEstado();
    }

    private void Update()
    {
        if (GameHUD.IsShopOpen || GameHUD.IsDialogueOpen) return;
        if (Input.GetKeyDown(teclaPause)) AlternarPause();
    }

    public void AlternarPause()
    {
        if (GameHUD.IsShopOpen) return;
        pausado = !pausado;
        if (pausePainel != null) pausePainel.SetActive(pausado);
        AtualizarEstado();
    }

    public void Pausar()
    {
        pausado = true;
        if (pausePainel != null) pausePainel.SetActive(true);
        AtualizarEstado();
    }

    public void Continuar()
    {
        pausado = false;
        if (pausePainel != null) pausePainel.SetActive(false);
        AtualizarEstado();
    }

    private void AtualizarEstado()
    {
        Time.timeScale = pausado ? 0f : 1f;
        Cursor.lockState = pausado ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = pausado;
        GameHUD.SetPaused(pausado);
    }

    public void SairDoJogo()
    {
        Time.timeScale = 1f;
        Application.Quit();
    }

    public void VoltarAoMenuPrincipal()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Menu");
    }
}