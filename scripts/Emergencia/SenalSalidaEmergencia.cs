using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Controla una señal de salida. Con el shader de señal (Shader Graph SG_SenalEmergencia o
/// Custom/SenalEmergencia) solo envía _Estado y el shader anima; con URP/Lit anima desde C#.
/// Estados: Normal (verde fijo),
/// Emergencia (ámbar pulsante) o Bloqueada (rojo con parpadeo rápido).
/// </summary>
public class SenalSalidaEmergencia : MonoBehaviour
{
    public enum EstadoSenal
    {
        Normal = 0,
        Emergencia = 1,
        Bloqueada = 2
    }

    [Header("Componentes")]
    [SerializeField] Renderer[] renderersSenal;
    [SerializeField] Light luzSenal;
    [SerializeField] TextMeshPro etiquetaTexto;

    [Header("Colores (_BaseColor y _EmissionColor)")]
    [SerializeField] Color colorNormal = new Color(0.10f, 0.75f, 0.25f);
    [SerializeField] Color colorEmergencia = new Color(1.0f, 0.65f, 0.05f);
    [SerializeField] Color colorBloqueada = new Color(0.85f, 0.08f, 0.06f);

    [Header("Luz auxiliar")]
    [SerializeField] float intensidadLuzNormal = 0.6f;
    [SerializeField] float intensidadLuzEmergencia = 1.8f;
    [SerializeField] float intensidadLuzBloqueada = 2.6f;

    [Header("Velocidad de parpadeo")]
    [SerializeField] float velocidadParpadeoEmergencia = 4.5f;
    [SerializeField] float velocidadParpadeoBloqueada = 7.0f;

    EstadoSenal estadoActual = EstadoSenal.Normal;
    Material[] materialesSenal;
    Color colorActual;

    static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");
    static readonly int PropEstado = Shader.PropertyToID("_Estado");

    public EstadoSenal EstadoActual => estadoActual;

    void Awake()
    {
        if (renderersSenal == null || renderersSenal.Length == 0)
        {
            renderersSenal = GetComponentsInChildren<Renderer>(true);
        }
        if (luzSenal == null)
        {
            luzSenal = GetComponentInChildren<Light>(true);
        }

        // Instancia propia por señal para que cambien sin afectar a las demás
        List<Material> lista = new List<Material>();
        foreach (Renderer r in renderersSenal)
        {
            if (r == null || r is ParticleSystemRenderer) continue;
            if (r.GetComponent<TextMeshPro>() != null) continue;
            Material m = r.material;
            if (!m.HasProperty(PropBaseColor)) continue;
            m.EnableKeyword("_EMISSION");
            lista.Add(m);
        }
        materialesSenal = lista.ToArray();

        AplicarEstado(EstadoSenal.Normal);
    }

    // Conectado al UnityEvent alIniciarEmergencia del GestorEmergencia.
    public void ActivarEmergencia()
    {
        if (estadoActual == EstadoSenal.Bloqueada) return;
        AplicarEstado(EstadoSenal.Emergencia);
    }

    // Invocado por RutaBloqueada cuando el pasillo/salida asociada se bloquea.
    public void MarcarBloqueada()
    {
        AplicarEstado(EstadoSenal.Bloqueada);
    }

    public void AplicarEstado(EstadoSenal nuevoEstado)
    {
        estadoActual = nuevoEstado;
        colorActual = nuevoEstado == EstadoSenal.Normal ? colorNormal
                    : nuevoEstado == EstadoSenal.Emergencia ? colorEmergencia
                    : colorBloqueada;
        AplicarColor(1f);

        if (etiquetaTexto != null)
        {
            switch (nuevoEstado)
            {
                case EstadoSenal.Normal:
                    etiquetaTexto.text = "SALIDA";
                    etiquetaTexto.color = Color.white;
                    break;
                case EstadoSenal.Emergencia:
                    etiquetaTexto.text = "SALIDA ->";
                    etiquetaTexto.color = new Color(1f, 0.96f, 0.7f);
                    break;
                case EstadoSenal.Bloqueada:
                    etiquetaTexto.text = "BLOQUEADA";
                    etiquetaTexto.color = new Color(1f, 0.85f, 0.85f);
                    break;
            }
        }

        if (luzSenal != null)
        {
            luzSenal.enabled = true;
            luzSenal.color = colorActual;
            luzSenal.intensity = nuevoEstado == EstadoSenal.Normal ? intensidadLuzNormal
                               : nuevoEstado == EstadoSenal.Emergencia ? intensidadLuzEmergencia
                               : intensidadLuzBloqueada;
        }
    }

    void Update()
    {
        if (estadoActual == EstadoSenal.Normal) return;

        float brillo;
        float luz;
        if (estadoActual == EstadoSenal.Emergencia)
        {
            float s = 0.5f + 0.5f * Mathf.Sin(Time.time * velocidadParpadeoEmergencia);
            brillo = Mathf.Lerp(0.4f, 1.6f, s);
            luz = Mathf.Lerp(0.45f, intensidadLuzEmergencia, s);
        }
        else
        {
            float s = 0.5f + 0.5f * Mathf.Sin(Time.time * velocidadParpadeoBloqueada * 2.2f);
            bool encendida = s > 0.45f;
            brillo = encendida ? 2.1f : 0.25f;
            luz = encendida ? intensidadLuzBloqueada : 0.2f;
        }

        AplicarColor(brillo);
        if (luzSenal != null) luzSenal.intensity = luz;
    }

    void AplicarColor(float brillo)
    {
        if (materialesSenal == null) return;
        foreach (Material m in materialesSenal)
        {
            // Shader de señal (Shader Graph o Custom/SenalEmergencia): el shader anima solo
            if (m.HasProperty(PropEstado))
            {
                m.SetFloat(PropEstado, (float)estadoActual);
                continue;
            }
            m.SetColor(PropBaseColor, colorActual);
            m.SetColor(PropEmissionColor, colorActual * brillo);
        }
    }
}
