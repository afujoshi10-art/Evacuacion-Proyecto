using UnityEngine;

public class HumoAmbiente : MonoBehaviour
{
    [SerializeField] Color colorHumo = new Color(0.35f, 0.35f, 0.35f);
    [SerializeField] float densidadMaxima = 0.045f;
    [SerializeField] float segundosHastaMaximo = 150f;

    bool activo;

    public bool EstaActivo => activo;
    public float DensidadActual => activo ? RenderSettings.fogDensity : 0f;
    public float IntensidadNormalizada => activo && densidadMaxima > 0f
        ? Mathf.Clamp01(RenderSettings.fogDensity / densidadMaxima)
        : 0f;

    public void Activar()
    {
        activo = true;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = colorHumo;
        RenderSettings.fogDensity = 0f;
    }

    void Update()
    {
        if (!activo)
        {
            return;
        }

        float paso = densidadMaxima / Mathf.Max(1f, segundosHastaMaximo) * Time.deltaTime;
        RenderSettings.fogDensity = Mathf.MoveTowards(RenderSettings.fogDensity, densidadMaxima, paso);
    }
}
