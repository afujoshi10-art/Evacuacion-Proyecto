using TMPro;
using UnityEngine;

/// <summary>
/// Extintor ubicado en el escenario que el jugador puede recoger pulsando [E].
/// </summary>
public class ExtintorRecogible : MonoBehaviour
{
    [SerializeField] TextMeshPro etiqueta;
    bool recogido;
    Transform camaraPrincipal;

    public bool EstaDisponible => !recogido && gameObject.activeInHierarchy;

    void Start()
    {
        if (Camera.main != null) camaraPrincipal = Camera.main.transform;
    }

    void Update()
    {
        if (etiqueta == null || recogido) return;
        if (camaraPrincipal == null && Camera.main != null) camaraPrincipal = Camera.main.transform;
        if (camaraPrincipal != null)
        {
            etiqueta.transform.rotation = Quaternion.LookRotation(etiqueta.transform.position - camaraPrincipal.position);
        }
    }

    public void Recoger()
    {
        if (recogido) return;
        recogido = true;
        gameObject.SetActive(false);
    }
}
