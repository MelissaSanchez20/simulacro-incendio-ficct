using UnityEngine;

// Daño por respirar humo (va en el Jugador).
// El humo caliente sube y se junta arriba: de pie se respira mucho más humo que agachado (Ctrl).
// Daño por segundo = danoPorSegundo x densidad del humo (0..1) x (multiplicadorAgachado si está agachado).
public class DanoPorHumo : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] SaludJugador salud;
    [SerializeField] ControladorPrimeraPersona controlador;

    [Header("Daño")]
    [Tooltip("Vida por segundo que se pierde de pie con el humo al máximo.")]
    [SerializeField] float danoPorSegundo = 5f;
    [Range(0f, 1f)]
    [Tooltip("Agachado se recibe esta fracción del daño (0.25 = la cuarta parte).")]
    [SerializeField] float multiplicadorAgachado = 0.25f;
    [Tooltip("Por debajo de esta densidad el humo no hace daño.")]
    [SerializeField] float densidadMinimaDano = 0.05f;
    [Tooltip("Altura de la boca sobre la posición del jugador, de pie.")]
    [SerializeField] float alturaCabeza = 0.6f;

    void Awake()
    {
        if (salud == null)
        {
            salud = GetComponent<SaludJugador>();
        }
        if (controlador == null)
        {
            controlador = GetComponent<ControladorPrimeraPersona>();
        }
    }

    void Update()
    {
        // Si el controlador está apagado, el jugador ya perdió.
        if (salud == null || controlador == null || !controlador.enabled)
        {
            return;
        }

        float densidad = ZonaHumo.DensidadEn(transform.position + Vector3.up * alturaCabeza);
        if (densidad < densidadMinimaDano)
        {
            return;
        }

        float multiplicador = controlador.EstaAgachado ? multiplicadorAgachado : 1f;
        // Time.deltaTime: así el daño es "por segundo" sin importar cuántos frames por segundo haya.
        salud.RecibirDano(danoPorSegundo * densidad * multiplicador * Time.deltaTime);
    }
}
