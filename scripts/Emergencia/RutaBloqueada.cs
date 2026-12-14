using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Bloquea una salida o pasillo durante la emergencia (derrumbe + fuego grande + humo)
/// activando un NavMeshObstacle con carving para que las personas recalculen su ruta
/// y cambiando la señal de salida asociada al estado Bloqueada.
/// </summary>
public class RutaBloqueada : MonoBehaviour
{
    [Header("Temporización")]
    [SerializeField] float segundosHastaBloqueo = 9f;

    [Header("Elementos del bloqueo")]
    [SerializeField] NavMeshObstacle obstaculoNavMesh;
    [SerializeField] GameObject visualDerrumbe;
    [SerializeField] Fuego fuegoBloqueo;
    [SerializeField] ParticleSystem humoDenso;
    [SerializeField] SenalSalidaEmergencia[] senalesAsociadas;

    bool programado;
    bool bloqueado;

    public bool EstaBloqueado => bloqueado;

    void Awake()
    {
        if (obstaculoNavMesh == null) obstaculoNavMesh = GetComponent<NavMeshObstacle>();
        if (obstaculoNavMesh != null)
        {
            obstaculoNavMesh.carving = true;
            obstaculoNavMesh.carveOnlyStationary = false;
            obstaculoNavMesh.enabled = false;
        }
        if (visualDerrumbe != null) visualDerrumbe.SetActive(false);
        if (humoDenso != null) humoDenso.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    // Conectado al UnityEvent alIniciarEmergencia del GestorEmergencia.
    public void ProgramarBloqueo()
    {
        if (programado || bloqueado) return;
        programado = true;
        StartCoroutine(CorrutinaBloqueo());
    }

    IEnumerator CorrutinaBloqueo()
    {
        yield return new WaitForSeconds(segundosHastaBloqueo);
        ActivarBloqueo();
        yield return new WaitForSeconds(0.3f);

        PersonaEvacuando[] personas = FindObjectsByType<PersonaEvacuando>(FindObjectsSortMode.None);
        foreach (PersonaEvacuando p in personas)
        {
            if (p != null) p.RecalcularRutaEvacuacion();
        }
    }

    public void ActivarBloqueo()
    {
        if (bloqueado) return;
        bloqueado = true;

        if (visualDerrumbe != null) visualDerrumbe.SetActive(true);
        if (obstaculoNavMesh != null)
        {
            obstaculoNavMesh.carving = true;
            obstaculoNavMesh.carveOnlyStationary = false;
            obstaculoNavMesh.enabled = true;
        }
        if (fuegoBloqueo != null) fuegoBloqueo.Encender();
        if (humoDenso != null) humoDenso.Play();

        if (senalesAsociadas != null)
        {
            foreach (SenalSalidaEmergencia senal in senalesAsociadas)
            {
                if (senal != null) senal.MarcarBloqueada();
            }
        }

        Debug.Log($"[RutaBloqueada] Pasillo/salida bloqueado con NavMeshObstacle carve: {name}");
    }
}
