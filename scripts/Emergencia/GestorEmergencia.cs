using System;
using UnityEngine;
using UnityEngine.Events;

public class GestorEmergencia : MonoBehaviour
{

    [SerializeField] float segundosAntesDeEmpezar = 3f;
    [SerializeField] UnityEvent alIniciarEmergencia;

    // Evento por código (lo escucha GestorSimulacro para iniciar el cronómetro).
    public static event Action AlIniciar;
    public static bool EmergenciaIniciada { get; private set; }

    void Awake()
    {
        EmergenciaIniciada = false;
    }

    void Start()
    {
        // En el modo juego FICCT la emergencia la inicia el menú de inicio (botón "Comenzar").
        if (GestorPartidaFICCT.Activo) return;
        Invoke(nameof(IniciarEmergencia), segundosAntesDeEmpezar);
    }

    public void IniciarEmergencia()
    {
        if (EmergenciaIniciada) return;
        EmergenciaIniciada = true;
        CancelInvoke(nameof(IniciarEmergencia));
        Debug.Log("!Empezo la emergencia!");
        alIniciarEmergencia.Invoke();
        AlIniciar?.Invoke();
    }
}
