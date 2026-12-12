using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Interacción del jugador con las personas que necesitan ayuda (tecla E).
// Busca a la persona desorientada más cercana que esté delante del jugador; si la encuentra,
// muestra el aviso "Pulsa E" y, al pulsar E, la persona empieza a seguir al jugador.
// No usa Raycast: recorre la lista de personas del GestorEmergencia (son pocas)
// y mide distancia y ángulo, así no depende de los colliders de las personas.
public class InteraccionJugador : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Transform camara;
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] TMP_Text textoAviso;

    [Header("Alcance")]
    [SerializeField] float distanciaMaxima = 2.5f;
    [Tooltip("Ángulo máximo entre hacia dónde mira el jugador y la persona.")]
    [SerializeField] float anguloMaximo = 50f;

    [Header("Mensajes")]
    [SerializeField] string mensajeAyudar = "Pulsa E para que te siga";
    [SerializeField] string mensajeTeSigue = "Te sigue: llévala hasta una salida";
    [SerializeField] float segundosMensajeTeSigue = 3f;

    float tiempoMensaje;   // segundos que le quedan al mensaje "te sigue"

    void Awake()
    {
        if (camara == null && Camera.main != null)
        {
            camara = Camera.main.transform;
        }
        if (controlador == null)
        {
            controlador = GetComponent<ControladorPrimeraPersona>();
        }
        MostrarAviso("");
    }

    void Update()
    {
        // Si el jugador murió (SaludJugador apaga el controlador) ya no puede ayudar a nadie.
        if (controlador != null && !controlador.enabled)
        {
            MostrarAviso("");
            return;
        }

        if (tiempoMensaje > 0f)
        {
            tiempoMensaje -= Time.deltaTime;
            MostrarAviso(mensajeTeSigue);
            return;
        }

        PersonaEvacuando persona = BuscarPersonaQueNecesitaAyuda();
        MostrarAviso(persona != null ? mensajeAyudar : "");

        bool pulsoE = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        if (persona != null && pulsoE)
        {
            persona.SeguirA(transform);
            tiempoMensaje = segundosMensajeTeSigue;
        }
    }

    PersonaEvacuando BuscarPersonaQueNecesitaAyuda()
    {
        GestorEmergencia gestor = GestorEmergencia.Instancia;
        if (gestor == null || camara == null)
        {
            return null;
        }

        PersonaEvacuando masCercana = null;
        float menorDistancia = distanciaMaxima;

        foreach (PersonaEvacuando persona in gestor.Personas)
        {
            if (!persona.NecesitaAyuda)
            {
                continue;
            }

            Vector3 haciaPersona = persona.transform.position - transform.position;
            // Mismo piso (están separados 3 m): si la diferencia de altura es grande, hay una losa en medio.
            if (Mathf.Abs(haciaPersona.y) > 2f)
            {
                continue;
            }
            haciaPersona.y = 0f;

            float distancia = haciaPersona.magnitude;
            Vector3 mirada = camara.forward;
            mirada.y = 0f;
            // Vector3.Angle da los grados entre dos direcciones (0 = justo enfrente).
            bool delante = Vector3.Angle(mirada, haciaPersona) <= anguloMaximo;

            if (distancia <= menorDistancia && delante)
            {
                menorDistancia = distancia;
                masCercana = persona;
            }
        }
        return masCercana;
    }

    void MostrarAviso(string mensaje)
    {
        if (textoAviso != null)
        {
            textoAviso.text = mensaje;
        }
    }
}
