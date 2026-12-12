using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Inicia la emergencia unos segundos después de empezar y avisa a todos:
// - por el UnityEvent (fuegos, luces, humo, alarma, señales), configurado en el Inspector;
// - a las personas: cada PersonaEvacuando se registra sola al empezar el juego,
//   así no hace falta agregar una fila al evento por cada persona.
public class GestorEmergencia : MonoBehaviour
{
    // Instancia única: las personas encuentran al gestor sin arrastrarlo en el Inspector.
    public static GestorEmergencia Instancia { get; private set; }

    [SerializeField] float segundosAntesDeEmpezar = 5f;
    [SerializeField] UnityEvent alIniciarEmergencia;

    readonly List<PersonaEvacuando> personas = new List<PersonaEvacuando>();

    public bool EmergenciaIniciada { get; private set; }
    public int CantidadPersonas => personas.Count;
    // De solo lectura: otros scripts (InteraccionJugador, misiones) pueden recorrerla pero no cambiarla.
    public IReadOnlyList<PersonaEvacuando> Personas => personas;

    // Cuántas personas guió el jugador hasta una salida.
    public int CantidadRescatadas
    {
        get
        {
            int cantidad = 0;
            foreach (PersonaEvacuando persona in personas)
            {
                if (persona.Rescatada)
                {
                    cantidad++;
                }
            }
            return cantidad;
        }
    }

    // Cuántas personas ya llegaron al punto de encuentro (para la pantalla de resultados).
    public int CantidadASalvo
    {
        get
        {
            int cantidad = 0;
            foreach (PersonaEvacuando persona in personas)
            {
                if (persona.ASalvo)
                {
                    cantidad++;
                }
            }
            return cantidad;
        }
    }

    void Awake()
    {
        // Awake se ejecuta antes que cualquier Start: cuando las personas se registren, ya existe.
        Instancia = this;
    }

    void OnDestroy()
    {
        if (Instancia == this)
        {
            Instancia = null;
        }
    }

    void Start()
    {
        Invoke(nameof(IniciarEmergencia), segundosAntesDeEmpezar);
    }

    public void Registrar(PersonaEvacuando persona)
    {
        if (personas.Contains(persona))
        {
            return;
        }
        personas.Add(persona);

        // Una persona que aparece cuando la alarma ya sonó evacúa enseguida.
        if (EmergenciaIniciada)
        {
            persona.Evacuar();
        }
    }

    public void QuitarRegistro(PersonaEvacuando persona)
    {
        personas.Remove(persona);
    }

    public void IniciarEmergencia()
    {
        if (EmergenciaIniciada)
        {
            return;
        }
        EmergenciaIniciada = true;

        Debug.Log("¡Empezó la emergencia! Personas a evacuar: " + personas.Count);
        alIniciarEmergencia.Invoke();

        foreach (PersonaEvacuando persona in personas)
        {
            persona.Evacuar();
        }
    }
}
