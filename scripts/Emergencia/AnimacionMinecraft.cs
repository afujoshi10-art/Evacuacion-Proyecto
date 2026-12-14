using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Balancea brazos y piernas del personaje (modelo humano redondeado) según la velocidad del NavMeshAgent.
/// </summary>
public class AnimacionMinecraft : MonoBehaviour
{
    [SerializeField] Transform brazoIzq;
    [SerializeField] Transform brazoDer;
    [SerializeField] Transform piernaIzq;
    [SerializeField] Transform piernaDer;
    [SerializeField] float amplitud = 38f;
    [SerializeField] float frecuenciaBase = 1.6f;

    NavMeshAgent agente;
    float fase;

    // Pose sentada (rindiendo examen): piernas flexionadas y brazos sobre la paleta.
    public bool Sentado { get; set; }

    void Awake()
    {
        agente = GetComponentInParent<NavMeshAgent>();
    }

    void Update()
    {
        if (Sentado)
        {
            float escribir = Mathf.Sin(Time.time * 7f + GetInstanceID()) * 4f;
            if (piernaIzq != null) piernaIzq.localRotation = Quaternion.Euler(-88f, 0f, 0f);
            if (piernaDer != null) piernaDer.localRotation = Quaternion.Euler(-88f, 0f, 0f);
            if (brazoIzq != null) brazoIzq.localRotation = Quaternion.Euler(-50f, 0f, 8f);
            if (brazoDer != null) brazoDer.localRotation = Quaternion.Euler(-58f + escribir, 0f, -6f);
            return;
        }

        float vel = agente != null ? agente.velocity.magnitude : 0f;
        float t = Mathf.Clamp01(vel / 3.0f);
        fase += Time.deltaTime * (frecuenciaBase + vel * 1.1f) * Mathf.PI * 2f * 0.5f;
        float giro = Mathf.Sin(fase) * amplitud * t;

        if (brazoIzq != null) brazoIzq.localRotation = Quaternion.Euler(giro, 0f, 0f);
        if (brazoDer != null) brazoDer.localRotation = Quaternion.Euler(-giro, 0f, 0f);
        if (piernaIzq != null) piernaIzq.localRotation = Quaternion.Euler(-giro, 0f, 0f);
        if (piernaDer != null) piernaDer.localRotation = Quaternion.Euler(giro, 0f, 0f);
    }
}
