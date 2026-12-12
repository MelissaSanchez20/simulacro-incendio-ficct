using UnityEngine;
using UnityEngine.Serialization;

// Luces de emergencia rojas: apagadas hasta que empieza la emergencia; entonces laten.
// Usa todas las luces hijas de este objeto (una o varias por piso).
public class LucesAlarma : MonoBehaviour
{
    [SerializeField] Light sol;
    [SerializeField] float intensidadMaxima = 4f;
    [SerializeField] float velocidad = 2f;
    [FormerlySerializedAs("intendidadSolEmergencia")]
    [SerializeField] float intensidadSolEmergencia = 0.4f;
    [SerializeField] float intensidadCieloEmergencia = 0.3f;

    Light[] luces;
    bool activas;

    void Awake()
    {
        // Toma todas las luces hijas: así se pueden agregar luces de emergencia sin tocar el Inspector.
        luces = GetComponentsInChildren<Light>(true);
        foreach (Light luz in luces)
        {
            luz.enabled = false;
        }
    }

    public void Activar()
    {
        activas = true;
        sol.intensity = intensidadSolEmergencia;

        RenderSettings.ambientIntensity = intensidadCieloEmergencia;
        DynamicGI.UpdateEnvironment();

        foreach (Light luz in luces)
        {
            luz.enabled = true;
        }
    }

    void Update()
    {
        if (!activas)
        {
            return;
        }

        float latido = Mathf.PingPong(Time.time * velocidad, 1f);
        foreach (Light luz in luces)
        {
            luz.intensity = latido * intensidadMaxima;
        }
    }
}
