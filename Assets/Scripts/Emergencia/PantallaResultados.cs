using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Fin de la partida y pantalla de resultados.
// La partida termina cuando:
// - el jugador llega al punto de encuentro (patio) después de la alarma → ÉXITO si rescató
//   a las personas que pide GestorMisiones; si no, FRACASO;
// - el jugador muere (SaludJugador llama a Terminar) → FRACASO;
// - se acaba el tiempo límite → FRACASO.
// Muestra: tiempo, personas a salvo, rescates, misiones extra, puntaje y el resultado. R o el botón reinician.
public class PantallaResultados : MonoBehaviour
{
    public static PantallaResultados Instancia { get; private set; }

    [Header("Referencias")]
    [SerializeField] Transform jugador;
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] Transform puntoEncuentro;

    [Header("Interfaz")]
    [SerializeField] GameObject panel;
    [SerializeField] TMP_Text titulo;
    [SerializeField] TMP_Text detalle;
    [SerializeField] Button botonReiniciar;

    [Header("Reglas")]
    [Tooltip("Distancia al punto de encuentro para considerar que el jugador llegó al patio.")]
    [SerializeField] float radioLlegada = 8f;
    [SerializeField] float tiempoLimite = 300f;   // segundos desde la alarma

    [Header("Colores")]
    [SerializeField] Color colorExito = new Color(0.4f, 1f, 0.4f);
    [SerializeField] Color colorFracaso = new Color(1f, 0.35f, 0.3f);

    float tiempo;
    bool terminado;

    public bool Terminado => terminado;
    public float Tiempo => tiempo;

    void Awake()
    {
        Instancia = this;
        if (panel != null)
        {
            panel.SetActive(false);
        }
        if (botonReiniciar != null)
        {
            // AddListener conecta el botón por código (lo mismo que la lista On Click del Inspector).
            botonReiniciar.onClick.AddListener(Reiniciar);
        }
        if (puntoEncuentro == null)
        {
            GameObject punto = GameObject.Find("PuntoEncuentro");
            if (punto != null)
            {
                puntoEncuentro = punto.transform;
            }
        }
    }

    void OnDestroy()
    {
        if (Instancia == this)
        {
            Instancia = null;
        }
    }

    void Update()
    {
        if (terminado)
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                Reiniciar();
            }
            return;
        }

        GestorEmergencia gestor = GestorEmergencia.Instancia;
        if (gestor == null || !gestor.EmergenciaIniciada)
        {
            return;
        }

        tiempo += Time.deltaTime;

        if (tiempo >= tiempoLimite)
        {
            Terminar(false, "Se acabó el tiempo");
            return;
        }

        if (JugadorEnElPatio())
        {
            GestorMisiones misiones = GestorMisiones.Instancia;
            bool rescatesCompletos = misiones == null || misiones.RescatesCompletos;
            if (rescatesCompletos)
            {
                Terminar(true, "Llegaste al punto de encuentro y rescataste a las personas atrapadas");
            }
            else
            {
                Terminar(false, "Llegaste al punto de encuentro, pero dejaste gente atrapada adentro");
            }
        }
    }

    bool JugadorEnElPatio()
    {
        if (jugador == null || puntoEncuentro == null)
        {
            return false;
        }
        Vector3 diferencia = jugador.position - puntoEncuentro.position;
        // A nivel del suelo (no en un piso de arriba) y cerca en horizontal.
        bool mismaAltura = Mathf.Abs(diferencia.y) < 2f;
        diferencia.y = 0f;
        return mismaAltura && diferencia.magnitude <= radioLlegada;
    }

    // La llaman este mismo script (llegada o tiempo) y SaludJugador (al morir).
    public void Terminar(bool exito, string motivo)
    {
        if (terminado)
        {
            return;
        }
        terminado = true;

        // Apagar el controlador también libera el ratón (su OnDisable), para poder hacer clic en el botón.
        if (controlador != null)
        {
            controlador.enabled = false;
        }
        // timeScale = 0 congela todo lo que usa Time.deltaTime: personas, fuego, humo...
        Time.timeScale = 0f;

        if (panel != null)
        {
            panel.SetActive(true);
        }
        if (titulo != null)
        {
            titulo.text = exito ? "¡SIMULACRO SUPERADO!" : "SIMULACRO FALLIDO";
            titulo.color = exito ? colorExito : colorFracaso;
        }
        if (detalle != null)
        {
            detalle.text = ArmarDetalle(motivo);
        }
        Debug.Log((exito ? "Éxito: " : "Fracaso: ") + motivo);
    }

    string ArmarDetalle(string motivo)
    {
        StringBuilder texto = new StringBuilder();
        texto.Append(motivo).Append("\n\n");
        texto.Append("Tiempo: ").Append(FormatoTiempo(tiempo))
            .Append("  (límite ").Append(FormatoTiempo(tiempoLimite)).Append(")\n");

        GestorEmergencia gestor = GestorEmergencia.Instancia;
        if (gestor != null)
        {
            texto.Append("Personas a salvo en el punto de encuentro: ")
                .Append(gestor.CantidadASalvo).Append(" / ").Append(gestor.CantidadPersonas).Append("\n");
        }

        GestorMisiones misiones = GestorMisiones.Instancia;
        if (misiones != null)
        {
            texto.Append(Marca(misiones.RescatesCompletos)).Append("Personas rescatadas por ti: ")
                .Append(misiones.Rescatados).Append(" / ").Append(misiones.RescatesNecesarios).Append("\n");
            texto.Append("Misiones extra: ").Append(misiones.MisionesExtraCompletadas)
                .Append(" / ").Append(misiones.MisionesExtra.Count).Append("\n");
            foreach (GestorMisiones.MisionExtra mision in misiones.MisionesExtra)
            {
                texto.Append("   ").Append(Marca(mision.completada)).Append(mision.descripcion).Append("\n");
            }
            AgregarPuntaje(texto, misiones);
        }

        texto.Append("\nPulsa R o el botón para reiniciar.");
        return texto.ToString();
    }

    // Puntaje total y el detalle de cada persona que valía puntos (rescatada o no).
    static void AgregarPuntaje(StringBuilder texto, GestorMisiones misiones)
    {
        GestorEmergencia gestor = GestorEmergencia.Instancia;
        if (gestor == null || misiones.PuntajeMaximo == 0)
        {
            return;
        }
        texto.Append("<b>Puntaje: ").Append(misiones.Puntaje).Append(" / ")
            .Append(misiones.PuntajeMaximo).Append("</b>\n");
        foreach (PersonaEvacuando persona in gestor.Personas)
        {
            if (persona.Puntos > 0)
            {
                texto.Append("   ").Append(Marca(persona.Rescatada)).Append(persona.NombreVisible)
                    .Append(" (").Append(persona.Puntos).Append(" pts)\n");
            }
        }
    }

    static string Marca(bool cumplida)
    {
        return cumplida ? "[X] " : "[  ] ";
    }

    // 125 segundos → "02:05".
    static string FormatoTiempo(float segundos)
    {
        int total = Mathf.FloorToInt(segundos);
        return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
    }

    public void Reiniciar()
    {
        // timeScale no se reinicia solo al cargar la escena: hay que devolverlo a 1.
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
