using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ButtonHoverEffect : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip hoverSound;
    [SerializeField] private Image targetImage;

    public Color normalColor = Color.white;
    public Color hoverColor = Color.cyan;
    public float scaleMultiplier = 1.1f;
    [SerializeField] private float transitionSpeed = 14f;

    private Vector3 originalScale;
    private Vector3 targetScale;
    private Color targetColor;

    private void Awake()
    {
        if (targetImage == null)
            targetImage = GetComponent<Image>();

        originalScale = transform.localScale;
        targetScale = originalScale;
        targetColor = normalColor;
    }

    private void Start()
    {
        if (targetImage != null)
            targetImage.color = normalColor;
    }

    private void Update()
    {
        float blend = 1f - Mathf.Exp(-transitionSpeed * Time.unscaledDeltaTime);
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, blend);

        if (targetImage != null)
            targetImage.color = Color.Lerp(targetImage.color, targetColor, blend);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        targetColor = hoverColor;
        targetScale = originalScale * scaleMultiplier;

        if (audioSource != null && hoverSound != null && !audioSource.isPlaying)
            audioSource.PlayOneShot(hoverSound);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        targetColor = normalColor;
        targetScale = originalScale;
    }
}
