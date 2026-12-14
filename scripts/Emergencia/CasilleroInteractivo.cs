using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Puerta de casillero: gira sobre su bisagra (pivote) al pulsar E mirándola de cerca.
public class CasilleroInteractivo : MonoBehaviour
{
    public float anguloAbierto = 95f;
    public float duracionGiro = 0.35f;
    public float distanciaInteraccion = 2.2f;

    bool abierto;
    Coroutine giro;

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;
        Camera cam = Camera.main;
        if (cam == null) return;
        if (Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, distanciaInteraccion)
            && hit.collider.GetComponentInParent<CasilleroInteractivo>() == this)
            Alternar();
    }

    void Alternar()
    {
        abierto = !abierto;
        if (giro != null) StopCoroutine(giro);
        giro = StartCoroutine(Girar(abierto ? anguloAbierto : 0f));
    }

    IEnumerator Girar(float angulo)
    {
        Quaternion inicio = transform.localRotation;
        Quaternion fin = Quaternion.Euler(0f, angulo, 0f);
        for (float t = 0f; t < duracionGiro; t += Time.deltaTime)
        {
            transform.localRotation = Quaternion.Slerp(inicio, fin, Mathf.SmoothStep(0f, 1f, t / duracionGiro));
            yield return null;
        }
        transform.localRotation = fin;
    }
}
