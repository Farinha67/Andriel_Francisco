using TMPro;
using UnityEngine;

public class BoxCounter : MonoBehaviour
{
    public TMP_Text counterText;
    public int currentBoxes = 0;
    public int maxBoxes = 5;

    private void Start()
    {
        // The task tab now owns the visible crate count.
        if (counterText != null) counterText.gameObject.SetActive(false);
    }

    public void AddBox()
    {
        if (currentBoxes < maxBoxes) currentBoxes++;
        if (counterText != null) counterText.text = currentBoxes + "/" + maxBoxes;
    }
}