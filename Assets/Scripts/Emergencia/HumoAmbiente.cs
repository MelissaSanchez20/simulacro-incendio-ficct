using UnityEngine;

// Lo que se VE del humo: niebla (RenderSettings.fog) alrededor de la cámara.
// Desde que empieza la emergencia, la niebla sigue al humo de la zona donde está la cámara
// (ZonaHumo.DensidadEn): espesa dentro de un piso lleno de humo, casi nada en el patio.
// El daño por humo lo hace DanoPorHumo, en el jugador.
public class HumoAmbiente : MonoBehaviour
{
    [SerializeField] Color colorHumo = new Color(0.35f, 0.35f, 0.35f);
    [Tooltip("Densidad de la niebla cuando la zona está llena de humo.")]
    [SerializeField] float densidadMaxima = 0.06f;
    [Tooltip("Bruma mínima durante la emergencia, aunque no haya humo cerca.")]
    [SerializeField] float densidadMinima = 0.004f;
    [Tooltip("Segundos que tarda la niebla en pasar de nada a máxima (al entrar o salir de una zona).")]
    [SerializeField] float segundosTransicion = 3f;

    bool activo;
    Transform camara;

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

        if (camara == null)
        {
            if (Camera.main == null)
            {
                return;
            }
            camara = Camera.main.transform;
        }

        // Lerp(a, b, t) da un valor entre a y b: con t = 0 da a, con t = 1 da b.
        float humo = ZonaHumo.DensidadEn(camara.position);
        float objetivo = Mathf.Lerp(densidadMinima, densidadMaxima, humo);

        // MoveTowards cambia la niebla de a poco: no salta de golpe al cruzar una puerta.
        float paso = densidadMaxima / segundosTransicion * Time.deltaTime;
        RenderSettings.fogDensity = Mathf.MoveTowards(RenderSettings.fogDensity, objetivo, paso);
    }
}
