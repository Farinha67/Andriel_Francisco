using UnityEngine;

public class PickupItem : MonoBehaviour
{
    [Header("References")]
    public Transform handPoint;
    public Transform cameraTransform;
    [Header("Settings")]
    public float pickupRange = 5f;

    private GameObject heldItem;
    private Rigidbody heldRb;
    private Collider[] heldColliders;
    private CarDropZone carDropZone;

    private void Awake()
    {
        if (handPoint == null)
        {
            Transform[] objects = GetComponentsInChildren<Transform>(true);
            foreach (Transform candidate in objects)
                if (candidate.name == "HandPoint") { handPoint = candidate; break; }
        }
        if (cameraTransform == null)
        {
            Camera camera = GetComponentInChildren<Camera>(true);
            cameraTransform = camera != null ? camera.transform : (Camera.main != null ? Camera.main.transform : transform);
        }
        if (handPoint != null)
        {
            handPoint.SetParent(transform, false);
            handPoint.localPosition = new Vector3(0.35f, 0.85f, 0.6f);
            handPoint.localRotation = Quaternion.identity;
            handPoint.localScale = Vector3.one;
        }
        else Debug.LogError("PickupItem: HandPoint was not found on " + gameObject.name);
    }

    private void Start() { carDropZone = FindFirstObjectByType<CarDropZone>(); }

    private void Update()
    {
        if (Time.timeScale == 0f || GameHUD.IsShopOpen || GameHUD.IsDialogueOpen)
        {
            GameHUD.ClearPrompt(this);
            return;
        }
        if (heldItem == null)
        {
            GameObject target = FindCrateLookedAt();
            if (target != null)
            {
                GameHUD.SetPrompt(this, "E  -  Pegar caixa", 10);
                if (Input.GetKeyDown(KeyCode.E) && GameHUD.IsPrimaryPrompt(this)) PickUp(target);
            }
            else GameHUD.ClearPrompt(this);
            return;
        }

        bool canDeposit = carDropZone != null && carDropZone.JogadorPerto() && !carDropZone.Lotado;
        if (canDeposit)
        {
            GameHUD.SetPrompt(this, "E  -  Colocar caixa no carro", 20);
            if (Input.GetKeyDown(KeyCode.E) && GameHUD.IsPrimaryPrompt(this)) carDropZone.ColocarCaixa(this);
        }
        else GameHUD.ClearPrompt(this);
    }

    private GameObject FindCrateLookedAt()
    {
        if (handPoint == null || cameraTransform == null ||
            !Physics.Raycast(cameraTransform.position, cameraTransform.forward, out RaycastHit hit, pickupRange, ~0, QueryTriggerInteraction.Ignore))
            return null;
        if (hit.collider.attachedRigidbody != null && hit.collider.attachedRigidbody.CompareTag("Pickup"))
            return hit.collider.attachedRigidbody.gameObject;
        Transform target = hit.collider.transform;
        while (target != null)
        {
            if (target.CompareTag("Pickup")) return target.gameObject;
            target = target.parent;
        }
        return null;
    }

    private void PickUp(GameObject crate)
    {
        if (crate == null || handPoint == null) return;
        heldItem = crate;
        heldRb = crate.GetComponent<Rigidbody>();
        heldColliders = crate.GetComponentsInChildren<Collider>(true);
        if (heldRb != null)
        {
            heldRb.linearVelocity = Vector3.zero;
            heldRb.angularVelocity = Vector3.zero;
            heldRb.isKinematic = true;
            heldRb.useGravity = false;
        }
        if (heldColliders != null)
            foreach (Collider itemCollider in heldColliders)
                if (itemCollider != null) itemCollider.enabled = false;
        heldItem.SetActive(true);
        heldItem.transform.SetParent(handPoint, true);
        heldItem.transform.localPosition = Vector3.zero;
        heldItem.transform.localRotation = Quaternion.identity;
        foreach (Renderer renderer in heldItem.GetComponentsInChildren<Renderer>(true)) renderer.enabled = true;
        GameHUD.ShowToast("Caixa nas m\u00E3os. Leve-a at\u00E9 o carro.");
        GameHUD.ClearPrompt(this);
    }

    public bool TemCaixa() { return heldItem != null; }

    public bool EstaSegurando(GameObject objeto)
    {
        return heldItem != null && objeto != null &&
               (objeto == heldItem || objeto.transform.IsChildOf(heldItem.transform));
    }

    public void DepositarCaixa()
    {
        if (heldItem == null) return;
        GameObject crate = heldItem;
        heldItem = null;
        heldRb = null;
        heldColliders = null;
        Destroy(crate);
        GameHUD.ShowToast("Caixa colocada no carro.");
    }

    private void OnDisable() { GameHUD.ClearPrompt(this); }
}
