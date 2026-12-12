using System.Collections;
using UnityEngine;
using UnityEngine.AI;
 
// Un foco de fuego. Está apagado hasta que empieza la emergencia (o hasta que lo prende un vecino).
// Encendido, quema al jugador que entra en su zona.
// Propagación: al encenderse, una corrutina espera unos segundos y prende a sus fuegos vecinos,
// que a su vez prenden a los suyos. También activa el humo de la zona donde está (ZonaHumo).
public class Fuego : MonoBehaviour
{
    [Header("Partes del fuego")]
    [SerializeField] ParticleSystem llamas;
    [SerializeField] ParticleSystem humo;
    [SerializeField] Light luz;
    [SerializeField] AudioSource sonido;
 
    [Header("Luz")]
    [SerializeField] float intensidadLuz = 3f;
    [SerializeField] float velocidadParpadeo = 8f;
 
    [Header("Propagación")]
    [Tooltip("Fuegos (apagados) que este fuego prende después de un tiempo.")]
    [SerializeField] Fuego[] vecinos;
    [SerializeField] float segundosParaPropagar = 20f;
    [Range(0f, 0.5f)]
    [SerializeField] float variacionTiempo = 0.25f;   // ±25 %: no todos los fuegos se propagan al mismo ritmo
 
    bool encendido;
    // El NavMeshObstacle corta el NavMesh para que las personas rodeen el fuego.
    // Solo debe hacerlo cuando el fuego está encendido.
    NavMeshObstacle obstaculo;
    SaludJugador jugadorDentro;   // el jugador, mientras esté dentro de la zona del fuego
 
    void Awake()
    {
        luz.enabled = false;
        obstaculo = GetComponent<NavMeshObstacle>();
        if (obstaculo != null)
        {
            obstaculo.enabled = false;
        }
    }
 
    public bool Encendido => encendido;
 
    // La llama el evento "Al Iniciar Emergencia" del GestorEmergencia.
    // También la llama un fuego vecino al propagarse. Encender dos veces no hace nada nuevo.
    public void Encender()
    {
        if (encendido)
        {
            return;
        }
        encendido = true;
        llamas.Play();
        humo.Play();
        luz.enabled = true;
        sonido.Play();
 
        if (obstaculo != null)
        {
            obstaculo.enabled = true;
        }
 
        // El humo empieza a llenar la zona (piso) donde está este fuego.
        ZonaHumo.ActivarEn(transform.position);
 
        if (vecinos != null && vecinos.Length > 0)
        {
            StartCoroutine(Propagar());
        }
    }
 
    // Una corrutina puede esperar (yield) sin congelar el juego.
    IEnumerator Propagar()
    {
        float espera = segundosParaPropagar * Random.Range(1f - variacionTiempo, 1f + variacionTiempo);
        yield return new WaitForSeconds(espera);
 
        foreach (Fuego vecino in vecinos)
        {
            // Si mientras tanto lo apagaron (extintor, etapa 10), ya no se propaga.
            if (!encendido)
            {
                yield break;
            }
            if (vecino != null)
            {
                vecino.Encender();
            }
            yield return new WaitForSeconds(2f);
        }
    }
 
    void Update()
    {
        if (!encendido)
        {
            return;
        }
 
        // PerlinNoise da números entre 0 y 1 que cambian suave: la luz titila como una llama.
        float ruido = Mathf.PerlinNoise(Time.time * velocidadParpadeo, 0f);
        luz.intensity = intensidadLuz * (0.6f + 0.4f * ruido);
 
        // Mientras el jugador siga dentro, lo mantiene en llamas.
        if (jugadorDentro != null)
        {
            jugadorDentro.Prender();
        }
    }
 
    // Unity llama a estas dos funciones cuando algo entra o sale del Box Collider con Is Trigger.
    void OnTriggerEnter(Collider otro)
    {
        SaludJugador salud = otro.GetComponent<SaludJugador>();
        if (salud != null)
        {
            jugadorDentro = salud;
        }
    }
 
    void OnTriggerExit(Collider otro)
    {
        if (otro.GetComponent<SaludJugador>() != null)
        {
            jugadorDentro = null;
        }
    }
}
