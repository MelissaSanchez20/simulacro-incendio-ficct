using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// Interacción del jugador con la tecla E:
// - personas que necesitan ayuda (desorientadas o heridas): al pulsar E empiezan a seguir al jugador;
// - pulsadores de alarma (misión extra): al pulsar E se activan;
// - extintores: al pulsar E se recogen (Extintor).
// Busca lo más cercano que esté delante del jugador y muestra el aviso "Pulsa E..." correspondiente.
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
    PulsadorAlarma[] pulsadores;
    ExtintorRecogible[] extintores;
    Extintor extintor;   // el del jugador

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

    void Start()
    {
        // Los pulsadores no aparecen ni desaparecen durante el juego: basta buscarlos una vez.
        pulsadores = FindObjectsByType<PulsadorAlarma>();
        extintores = FindObjectsByType<ExtintorRecogible>();
        extintor = GetComponent<Extintor>();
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

        bool pulsoE = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;

        // Primero las personas: ayudar a alguien es más urgente que un pulsador.
        PersonaEvacuando persona = BuscarPersonaQueNecesitaAyuda();
        if (persona != null)
        {
            // Si vale puntos, el aviso dice quién es: "Pulsa E para que te siga (Decano, 100 pts)".
            bool conPuntos = persona.Puntos > 0 && persona.NombreVisible.Length > 0;
            MostrarAviso(conPuntos
                ? mensajeAyudar + " (" + persona.NombreVisible + ", " + persona.Puntos + " pts)"
                : mensajeAyudar);
            if (pulsoE)
            {
                persona.SeguirA(transform);
                tiempoMensaje = segundosMensajeTeSigue;
            }
            return;
        }

        PulsadorAlarma pulsador = BuscarPulsador();
        if (pulsador != null)
        {
            MostrarAviso(pulsador.MensajeInteraccion);
            if (pulsoE)
            {
                pulsador.Activar();
            }
            return;
        }

        ExtintorRecogible recogible = BuscarExtintor();
        if (recogible != null)
        {
            MostrarAviso(recogible.MensajeInteraccion);
            if (pulsoE)
            {
                recogible.Recoger(extintor);
            }
            return;
        }

        MostrarAviso("");
    }

    PulsadorAlarma BuscarPulsador()
    {
        if (pulsadores == null)
        {
            return null;
        }
        foreach (PulsadorAlarma pulsador in pulsadores)
        {
            if (pulsador.SePuedeActivar && EstaAlAlcance(pulsador.transform.position))
            {
                return pulsador;
            }
        }
        return null;
    }

    ExtintorRecogible BuscarExtintor()
    {
        if (extintores == null || extintor == null)
        {
            return null;
        }
        foreach (ExtintorRecogible recogible in extintores)
        {
            if (recogible.Disponible && EstaAlAlcance(recogible.transform.position))
            {
                return recogible;
            }
        }
        return null;
    }

    // Cerca (distanciaMaxima), en el mismo piso y delante de la mirada del jugador.
    bool EstaAlAlcance(Vector3 posicion)
    {
        if (camara == null)
        {
            return false;
        }
        Vector3 haciaObjeto = posicion - transform.position;
        if (Mathf.Abs(haciaObjeto.y) > 2f)
        {
            return false;
        }
        haciaObjeto.y = 0f;
        Vector3 mirada = camara.forward;
        mirada.y = 0f;
        return haciaObjeto.magnitude <= distanciaMaxima && Vector3.Angle(mirada, haciaObjeto) <= anguloMaximo;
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
