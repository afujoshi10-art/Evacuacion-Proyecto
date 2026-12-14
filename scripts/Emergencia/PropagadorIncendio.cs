using System.Collections;
using UnityEngine;

/// <summary>
/// Propaga el incendio con el tiempo usando corrutinas:
/// enciende nuevos focos de fuego (ordenados desde el laboratorio del 3er piso) cada ciertos segundos.
/// Cerrar la puerta del laboratorio ralentiza la propagación.
/// </summary>
public class PropagadorIncendio : MonoBehaviour
{
    [Header("Propagación por oleadas")]
    [SerializeField] Fuego[] focosPropagacion;
    [SerializeField] float retardoInicial = 7f;
    [SerializeField] float intervaloEntreFocos = 8f;

    [Header("Ralentización (puerta cerrada)")]
    [SerializeField, Min(1f)] float factorRalentizado = 1.8f;

    bool iniciado;
    bool ralentizado;

    public bool EstaRalentizado => ralentizado;
    public int FocosTotales => focosPropagacion != null ? focosPropagacion.Length : 0;

    // Conectado al UnityEvent alIniciarEmergencia del GestorEmergencia.
    public void IniciarPropagacion()
    {
        if (iniciado) return;
        iniciado = true;
        StartCoroutine(CorrutinaPropagacion());
    }

    // Llamado por la misión "Cerrar la puerta del laboratorio".
    public void Ralentizar()
    {
        if (ralentizado) return;
        ralentizado = true;
        Debug.Log("[Propagación] Puerta del laboratorio cerrada: el fuego se propaga más lento.");
    }

    float IntervaloActual => ralentizado ? intervaloEntreFocos * factorRalentizado : intervaloEntreFocos;

    IEnumerator CorrutinaPropagacion()
    {
        if (focosPropagacion == null || focosPropagacion.Length == 0) yield break;

        yield return new WaitForSeconds(retardoInicial);

        for (int i = 0; i < focosPropagacion.Length; i++)
        {
            Fuego foco = focosPropagacion[i];
            if (foco != null && !foco.EstaEncendido && !foco.EstaApagado)
            {
                foco.Encender();
                Debug.Log($"[Propagación] Nuevo foco encendido en: {foco.name}");
            }

            if (i < focosPropagacion.Length - 1)
            {
                // Espera en pasos cortos para que la ralentización aplique de inmediato.
                float t = 0f;
                while (t < IntervaloActual)
                {
                    t += Time.deltaTime;
                    yield return null;
                }
            }
        }
    }
}
