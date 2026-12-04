using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("MOTOR")]
    [SerializeField] private float aceleracao = 22f;
    [SerializeField] private float velocidadeMaxima = 25f;
    [SerializeField] private float velocidadeRe = 10f;

    [Header("DIRECAO")]
    [SerializeField] private float velocidadeRotacao = 90f;

    [Header("FREIO")]
    [SerializeField] private float forcaFreio = 12f;
    [SerializeField] private float desaceleracao = 6f;

    [Header("ADERENCIA")]
    [SerializeField] private float aderenciaLateral = 5f;

    [Header("FISICA")]
    [SerializeField] private float massa = 1200f;
    [SerializeField] private float drag = 0.15f;
    [SerializeField] private float angularDrag = 2f;

    [Header("CAMERA")]
    [SerializeField] private Camera cameraCarro;

    [Header("SAIDA")]
    public Transform exitPoint;
    public Transform driverSeatPoint;

    [Header("SOM")]
    [SerializeField] private AudioSource audioMotor;
    [SerializeField] private AudioClip somMotor;

    [Header("DEBUG")]
    [SerializeField] private bool debugar = true;

    private Rigidbody rb;

    private float movimento;
    private float direcao;

    private bool estaDirigindo;

    public bool EstaDirigindo => estaDirigindo;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        ConfigurarAudioMotor(somMotor);
        AplicarMaterialDeAderencia();
    }

    public void ConfigurarParaViagem(Transform pontoDeSaida, Transform pontoMotorista)
    {
        exitPoint = pontoDeSaida;
        driverSeatPoint = pontoMotorista;
    }

    public void ConfigurarAudioMotor(AudioClip clip)
    {
        if (clip != null)
            somMotor = clip;

        if (audioMotor == null)
            audioMotor = GetComponent<AudioSource>();
        if (audioMotor == null)
            audioMotor = gameObject.AddComponent<AudioSource>();

        if (somMotor != null)
            audioMotor.clip = somMotor;

        audioMotor.playOnAwake = false;
        audioMotor.loop = true;
        audioMotor.spatialBlend = 0.15f;
        audioMotor.dopplerLevel = 0f;
        audioMotor.volume = 0.65f;
        audioMotor.pitch = 0.82f;
        audioMotor.minDistance = 2f;
        audioMotor.maxDistance = 35f;
    }

    public void PararParaTransicao()
    {
        DesativarModoDirigir();
        if (rb == null)
            rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }
    }

    private void Start()
    {
        rb.mass = massa;
        rb.linearDamping = drag;
        rb.angularDamping = angularDrag;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.useGravity = false;
        rb.isKinematic = true;

        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        rb.constraints =
            RigidbodyConstraints.FreezeRotationX |
            RigidbodyConstraints.FreezeRotationZ;

        rb.centerOfMass = new Vector3(0f, -0.5f, 0f);

        if (audioMotor != null)
        {
            audioMotor.loop = true;
            audioMotor.Stop();
        }
        DesativarModoDirigir();
    }

    // Colliders com atrito alto prendem o carro no chão
    private void AplicarMaterialDeAderencia()
    {
        PhysicsMaterial mat = new PhysicsMaterial("CarroComAderencia")
        {
            dynamicFriction = 0.35f,
            staticFriction = 0.45f,
            frictionCombine = PhysicsMaterialCombine.Average,
            bounciness = 0f
        };

        foreach (Collider c in GetComponentsInChildren<Collider>())
        {
            if (!c.isTrigger)
                c.material = mat;
        }
    }

    private void Update()
    {
        if (!estaDirigindo)
            return;

        movimento = Input.GetAxisRaw("Vertical");
        direcao = Input.GetAxisRaw("Horizontal");

        ControlarSom();
    }

    private void FixedUpdate()
    {
        if (!estaDirigindo)
            return;

        if (rb.isKinematic)
        {
            Debug.LogWarning("Rigidbody está KINEMATIC! Algum outro script ativou isso.");
            return;
        }

        Acelerar();
        AplicarFreio();
        AplicarAderencia();
        GirarCarro();
        LimitarVelocidade();

        if (debugar && Mathf.Abs(movimento) > 0.01f)
        {
            Debug.Log($"Vel: {rb.linearVelocity.magnitude:F2} | Pos: {rb.position}");
        }
    }

    private void Acelerar()
    {
        if (Mathf.Abs(movimento) < 0.01f)
            return;

        float velocidadeFrente = Vector3.Dot(
            rb.linearVelocity,
            transform.forward
        );

        if (movimento > 0 && velocidadeFrente >= velocidadeMaxima)
            return;

        if (movimento < 0 && velocidadeFrente <= -velocidadeRe)
            return;

        rb.AddForce(
            transform.forward * movimento * aceleracao,
            ForceMode.Acceleration
        );
    }

    private void AplicarFreio()
    {
        Vector3 velocidade = rb.linearVelocity;
        Vector3 horizontal = new Vector3(velocidade.x, 0f, velocidade.z);

        if (Input.GetKey(KeyCode.Space))
        {
            horizontal = Vector3.MoveTowards(
                horizontal, Vector3.zero, forcaFreio * Time.fixedDeltaTime);
        }
        else if (Mathf.Abs(movimento) < 0.01f)
        {
            horizontal = Vector3.MoveTowards(
                horizontal, Vector3.zero, desaceleracao * Time.fixedDeltaTime);
        }

        rb.linearVelocity = new Vector3(horizontal.x, velocidade.y, horizontal.z);
    }

    private void AplicarAderencia()
    {
        Vector3 lateral = transform.right *
            Vector3.Dot(rb.linearVelocity, transform.right);

        rb.AddForce(-lateral * aderenciaLateral, ForceMode.Acceleration);
    }

    private void GirarCarro()
    {
        float velocidade = new Vector3(
            rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude;

        if (velocidade < 0.3f)
            return;

        float intensidade = Mathf.Clamp01(velocidade / 5f);
        float sentido = movimento < 0 ? -1f : 1f;

        float rotacao = direcao * velocidadeRotacao * intensidade *
                        sentido * Time.fixedDeltaTime;

        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, rotacao, 0f));
    }

    private void LimitarVelocidade()
    {
        Vector3 velocidade = rb.linearVelocity;
        Vector3 horizontal = new Vector3(velocidade.x, 0f, velocidade.z);

        float limite = movimento < 0 ? velocidadeRe : velocidadeMaxima;

        if (horizontal.magnitude > limite)
            horizontal = horizontal.normalized * limite;

        rb.linearVelocity = new Vector3(horizontal.x, velocidade.y, horizontal.z);
    }

    private void ControlarSom()
    {
        if (audioMotor == null || audioMotor.clip == null)
            return;

        float velocidade = rb != null ? rb.linearVelocity.magnitude : 0f;
        float acelerador = Mathf.Clamp01(Mathf.Abs(movimento));
        float velocidadeNormalizada = Mathf.Clamp01(velocidade / Mathf.Max(1f, velocidadeMaxima));
        float intensidade = Mathf.Clamp01(acelerador * 0.55f + velocidadeNormalizada * 0.45f);
        float pitchAlvo = Mathf.Lerp(0.82f, 1.4f, intensidade);
        float volumeAlvo = Mathf.Lerp(0.34f, 0.72f, intensidade);

        audioMotor.pitch = Mathf.Lerp(audioMotor.pitch, pitchAlvo, Time.deltaTime * 3f);
        audioMotor.volume = Mathf.Lerp(audioMotor.volume, volumeAlvo, Time.deltaTime * 3f);
        if (!audioMotor.isPlaying)
            audioMotor.Play();
    }

    public void AtivarModoDirigir()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody>();
        if (rb == null)
            return;

        estaDirigindo = true;

        movimento = 0f;
        direcao = 0f;

        rb.isKinematic = false;
        rb.useGravity = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.WakeUp();

        if (audioMotor != null && audioMotor.clip != null && !audioMotor.isPlaying)
            audioMotor.Play();

        if (cameraCarro != null)
        {
            cameraCarro.enabled = true;

            AudioListener listener = cameraCarro.GetComponent<AudioListener>();
            if (listener != null)
                listener.enabled = true;
        }

        Debug.Log("MODO DIRIGIR ATIVADO!");
    }

    public void DesativarModoDirigir()
    {
        estaDirigindo = false;

        movimento = 0f;
        direcao = 0f;

        if (audioMotor != null)
            audioMotor.Stop();

        if (rb == null)
            rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        if (cameraCarro != null)
        {
            AudioListener listener = cameraCarro.GetComponent<AudioListener>();
            if (listener != null)
                listener.enabled = false;

            cameraCarro.enabled = false;
        }

        Debug.Log("MODO DIRIGIR DESATIVADO!");
    }
}