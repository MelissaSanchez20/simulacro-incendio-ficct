using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Una zona (caja) del edificio que se llena de humo: un piso entero, la escalera...
// - Empieza vacía. Se activa cuando se enciende un fuego dentro de ella (Fuego.Encender)
//   o cuando el humo llega desde una zona vecina.
// - Una corrutina sube su densidad de 0 a densidadMaxima en segundosHastaLleno.
// - Al pasar el umbral, espera segundosParaPropagar y activa a sus vecinas
//   (así el humo sube por la escalera piso por piso).
// La caja no es un Collider (no afecta al NavMesh ni a la física): es un Bounds calculado
// con la posición del objeto y el tamaño. Se ve en la vista Scene como un cubo gris.
public class ZonaHumo : MonoBehaviour
{
    // Todas las zonas activas de la escena, para preguntar "¿cuánto humo hay en este punto?".
    static readonly List<ZonaHumo> zonas = new List<ZonaHumo>();

    [Header("Tamaño (centro = posición del objeto)")]
    [SerializeField] Vector3 tamano = new Vector3(36f, 3f, 18f);

    [Header("Llenado")]
    [Range(0f, 1f)]
    [SerializeField] float densidadMaxima = 1f;
    [SerializeField] float segundosHastaLleno = 45f;

    [Header("Propagación")]
    [SerializeField] ZonaHumo[] vecinas;
    [Range(0f, 1f)]
    [Tooltip("Fracción de densidadMaxima a partir de la cual el humo empieza a pasar a las vecinas.")]
    [SerializeField] float umbralPropagacion = 0.4f;
    [SerializeField] float segundosParaPropagar = 10f;

    bool activa;

    // 0 = sin humo, 1 = humo denso.
    public float Densidad { get; private set; }

    Bounds Limites => new Bounds(transform.position, tamano);

    void OnEnable()
    {
        zonas.Add(this);
    }

    void OnDisable()
    {
        zonas.Remove(this);
    }

    // La mayor densidad de humo entre las zonas que contienen ese punto (0 si no hay ninguna).
    public static float DensidadEn(Vector3 punto)
    {
        float densidad = 0f;
        foreach (ZonaHumo zona in zonas)
        {
            if (zona.Limites.Contains(punto))
            {
                densidad = Mathf.Max(densidad, zona.Densidad);
            }
        }
        return densidad;
    }

    // Activa las zonas que contienen ese punto (lo usa el fuego al encenderse).
    public static void ActivarEn(Vector3 punto)
    {
        foreach (ZonaHumo zona in zonas)
        {
            if (zona.Limites.Contains(punto))
            {
                zona.Activar();
            }
        }
    }

    public void Activar()
    {
        if (activa)
        {
            return;
        }
        activa = true;
        StartCoroutine(Llenar());
    }

    IEnumerator Llenar()
    {
        bool propagada = false;
        while (Densidad < densidadMaxima)
        {
            // Sube a ritmo constante: densidadMaxima / segundosHastaLleno por segundo.
            Densidad = Mathf.MoveTowards(Densidad, densidadMaxima, densidadMaxima / segundosHastaLleno * Time.deltaTime);

            if (!propagada && Densidad >= densidadMaxima * umbralPropagacion)
            {
                propagada = true;
                StartCoroutine(PropagarAVecinas());
            }
            yield return null;   // espera al siguiente frame
        }

        if (!propagada)
        {
            StartCoroutine(PropagarAVecinas());
        }
    }

    IEnumerator PropagarAVecinas()
    {
        yield return new WaitForSeconds(segundosParaPropagar);
        if (vecinas == null)
        {
            yield break;
        }
        foreach (ZonaHumo vecina in vecinas)
        {
            if (vecina != null)
            {
                vecina.Activar();
            }
        }
    }

    // Cubo gris en la vista Scene, solo con la zona seleccionada (así no tapa la vista): más opaco cuanto más humo hay.
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.5f, 0.5f, 0.5f, 0.08f + 0.4f * Densidad);
        Gizmos.DrawCube(transform.position, tamano);
        Gizmos.color = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        Gizmos.DrawWireCube(transform.position, tamano);
    }
}
