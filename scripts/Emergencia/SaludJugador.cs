using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// La vida del jugador. Si toca el fuego se prende; si respira humo dentro del edificio,
// pierde vida más rápido estando de pie que agachado ([C] o [Ctrl]).
public class SaludJugador : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] float vidaMaxima = 100f;
    [SerializeField] float danoPorSegundo = 20f;
    [SerializeField] float segundosEnLlamas = 2f;

    [Header("Daño por humo")]
    [SerializeField] float danoHumoDePie = 2.2f;
    [SerializeField] float danoHumoAgachado = 0.5f;
    [SerializeField] float umbralIntensidadHumo = 0.12f;
    [SerializeField] float limiteExteriorZ = 0.2f;
    [SerializeField] float alturaPiso = 3.7f;
    // Multiplicador del daño del humo por nivel: PB, 1.º, 2.º, 3.º, 4.º
    [SerializeField] float[] multiplicadorPorPiso = { 0f, 0.35f, 0.65f, 1f, 1.25f };

    [Header("Referencias")]
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] Slider barraVida;
    [SerializeField] Image pantallaRoja;
    [SerializeField] ParticleSystem llamasEnVista;
    [SerializeField] AudioSource sonidoQuemadura;
    [SerializeField] GameObject mensajeFinal;

    float vida;
    float tiempoEnLlamas;
    bool derrotado;

    // Estado público para el modo juego FICCT (HUD, pantalla final).
    public static float VidaActual { get; private set; }
    public static float VidaMax { get; private set; } = 100f;
    public static bool Derrotado { get; private set; }
    public static SaludJugador Instancia { get; private set; }

    void Awake()
    {
        Instancia = this;
        Derrotado = false;
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }
    HumoAmbiente humoAmbiente;
    TextMeshProUGUI textoEstadoHumo;

    void Start()
    {
        vida = vidaMaxima;
        if (barraVida != null)
        {
            barraVida.maxValue = vidaMaxima;
            barraVida.value = vida;
        }
        if (mensajeFinal != null) mensajeFinal.SetActive(false);

        humoAmbiente = FindAnyObjectByType<HumoAmbiente>();
        CrearAvisoHumoHUD();
    }

    // La llama el fuego en cada cuadro mientras el jugador lo toca.
    public void Prender()
    {
        tiempoEnLlamas = segundosEnLlamas;
    }

    void Update()
    {
        VidaMax = vidaMaxima;
        VidaActual = Mathf.Max(0f, vida);
        Derrotado = derrotado;

        if (derrotado)
        {
            // En el modo juego FICCT, [R] se usa en misiones y el reinicio va por el botón del panel final.
            if (!GestorPartidaFICCT.Activo && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            return;
        }

        bool ardiendo = tiempoEnLlamas > 0f;
        if (ardiendo)
        {
            tiempoEnLlamas -= Time.deltaTime;
            vida -= danoPorSegundo * Time.deltaTime;
        }

        // Daño por inhalación de humo dentro del edificio: mucho menor si el jugador está agachado.
        bool enHumo = false;
        bool agachado = controlador != null && controlador.EstaAgachado;
        float multPiso = MultiplicadorHumoPiso();
        if (humoAmbiente != null && multPiso > 0f && humoAmbiente.IntensidadNormalizada >= umbralIntensidadHumo && transform.position.z > limiteExteriorZ)
        {
            enHumo = true;
            float factor = humoAmbiente.IntensidadNormalizada;
            float danoHumo = (agachado ? danoHumoAgachado : danoHumoDePie) * factor * multPiso;
            vida -= danoHumo * Time.deltaTime;
        }

        if (barraVida != null) barraVida.value = Mathf.Max(0f, vida);

        ActualizarAvisoHumo(enHumo, agachado);

        if (vida <= 0f)
        {
            Perder(ardiendo);
            return;
        }

        MostrarQuemadura(ardiendo, enHumo && !agachado);
    }

    // Planta baja = 0 (sin daño); cada piso superior quita más vida que el anterior.
    float MultiplicadorHumoPiso()
    {
        if (multiplicadorPorPiso == null || multiplicadorPorPiso.Length == 0) return 1f;
        int piso = Mathf.Max(0, Mathf.FloorToInt((transform.position.y + 0.5f) / Mathf.Max(0.5f, alturaPiso)));
        piso = Mathf.Min(piso, multiplicadorPorPiso.Length - 1);
        return multiplicadorPorPiso[piso];
    }

    void ActualizarAvisoHumo(bool enHumo, bool agachado)
    {
        if (textoEstadoHumo == null) return;

        if (!enHumo)
        {
            textoEstadoHumo.text = agachado ? "Agachado ([C] o [Ctrl] para levantarte)" : "";
            textoEstadoHumo.color = new Color(0.75f, 0.92f, 1f);
            return;
        }

        if (agachado)
        {
            textoEstadoHumo.text = "HUMO: Agachado (daño reducido) — Dirígete a la salida";
            textoEstadoHumo.color = new Color(0.45f, 1f, 0.55f);
        }
        else
        {
            textoEstadoHumo.text = "¡HUMO DENSO! Pierdes vida rápido de pie — Pulsa [C] o [Ctrl] para agacharte";
            textoEstadoHumo.color = new Color(1f, 0.72f, 0.25f);
        }
    }

    void MostrarQuemadura(bool ardiendo, bool ahogandoseDePie)
    {
        if (pantallaRoja != null)
        {
            float alfa = (1f - vida / vidaMaxima) * 0.5f;
            if (ardiendo)
            {
                alfa += 0.15f + Mathf.PingPong(Time.time * 2f, 0.15f);
            }
            else if (ahogandoseDePie)
            {
                alfa += 0.06f + Mathf.PingPong(Time.time * 1.4f, 0.06f);
            }
            Color color = pantallaRoja.color;
            color.a = Mathf.Clamp01(alfa);
            pantallaRoja.color = color;
        }

        if (llamasEnVista != null && sonidoQuemadura != null)
        {
            if (ardiendo && !llamasEnVista.isPlaying)
            {
                llamasEnVista.Play();
                sonidoQuemadura.Play();
            }
            else if (!ardiendo && llamasEnVista.isPlaying)
            {
                llamasEnVista.Stop();
                sonidoQuemadura.Stop();
            }
        }
    }

    void Perder(bool porFuego)
    {
        derrotado = true;
        vida = 0f;
        if (barraVida != null) barraVida.value = 0f;
        if (controlador != null) controlador.enabled = false;
        if (llamasEnVista != null) llamasEnVista.Stop();
        if (sonidoQuemadura != null) sonidoQuemadura.Stop();
        if (mensajeFinal != null && !GestorPartidaFICCT.Activo) mensajeFinal.SetActive(true);
        VidaActual = 0f;
        Derrotado = true;
        Debug.Log(porFuego ? "El jugador se quemó." : "El jugador cayó por inhalación de humo.");
    }

    void CrearAvisoHumoHUD()
    {
        Canvas canvas = barraVida != null ? barraVida.GetComponentInParent<Canvas>() : FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        GameObject go = new GameObject("AvisoHumoHUD");
        go.transform.SetParent(canvas.transform, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        // En el modo juego el cronómetro ocupa la parte superior: el aviso de humo baja un poco.
        rt.anchoredPosition = new Vector2(0f, GestorPartidaFICCT.Activo ? -150f : -24f);
        rt.sizeDelta = new Vector2(920f, 44f);

        textoEstadoHumo = go.AddComponent<TextMeshProUGUI>();
        textoEstadoHumo.alignment = TextAlignmentOptions.Center;
        textoEstadoHumo.fontSize = 22f;
        textoEstadoHumo.fontStyle = FontStyles.Bold;
        textoEstadoHumo.text = "";
    }
}
