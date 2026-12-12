using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// El extintor en la mano del jugador (va en el Jugador).
// Mientras se mantiene el clic izquierdo: sale el chorro (partículas) y se lanza un "rayo grueso"
// (SphereCast) desde la cámara. Si el primer obstáculo que toca es un fuego, le resta resistencia:
// los fuegos pequeños se apagan; los grandes no (aparece un aviso).
// La carga dura cargaMaxima segundos de uso; recoger otro extintor la vuelve a llenar.
public class Extintor : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Transform camara;
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] GameObject modeloEnMano;     // el extintor que se ve en la mano (empieza oculto)
    [SerializeField] ParticleSystem chorro;
    [SerializeField] TMP_Text textoEstado;

    [Header("Uso")]
    [SerializeField] float alcance = 4f;
    [Tooltip("Grosor del chorro: con un rayo fino sería muy difícil acertarle al fuego.")]
    [SerializeField] float radioChorro = 0.35f;
    [SerializeField] float cargaMaxima = 15f;     // segundos de chorro
    [SerializeField] float segundosAvisoGrande = 2f;

    [Header("Mensajes")]
    [SerializeField] string mensajeFuegoGrande = "¡Fuego demasiado grande para el extintor: evacúa!";
    [SerializeField] string mensajeVacio = "Extintor vacío";

    float carga;
    float tiempoAviso;

    public bool TieneExtintor { get; private set; }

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
        if (modeloEnMano != null)
        {
            modeloEnMano.SetActive(false);
        }
        MostrarTexto("");
    }

    // La llama ExtintorRecogible al recogerlo con E.
    public void Equipar()
    {
        TieneExtintor = true;
        carga = cargaMaxima;
        if (modeloEnMano != null)
        {
            modeloEnMano.SetActive(true);
        }
    }

    void Update()
    {
        if (!TieneExtintor)
        {
            return;
        }

        // Si el jugador perdió (controlador apagado) no puede seguir usándolo.
        bool puedeUsar = controlador == null || controlador.enabled;
        bool clic = Mouse.current != null && Mouse.current.leftButton.isPressed;
        bool usando = puedeUsar && clic && carga > 0f;

        ActualizarChorro(usando);

        if (usando)
        {
            carga = Mathf.Max(0f, carga - Time.deltaTime);
            Rociar();
        }

        if (tiempoAviso > 0f)
        {
            tiempoAviso -= Time.deltaTime;
            MostrarTexto(mensajeFuegoGrande);
        }
        else if (carga <= 0f)
        {
            MostrarTexto(mensajeVacio);
        }
        else
        {
            int porcentaje = Mathf.CeilToInt(carga / cargaMaxima * 100f);
            MostrarTexto("Extintor: " + porcentaje + " %  (clic izquierdo)");
        }
    }

    // Play/Stop solo cuando cambia el estado (llamarlos cada frame reiniciaría el chorro).
    void ActualizarChorro(bool usando)
    {
        if (chorro == null)
        {
            return;
        }
        if (usando && !chorro.isPlaying)
        {
            chorro.Play();
        }
        else if (!usando && chorro.isPlaying)
        {
            chorro.Stop();
        }
    }

    void Rociar()
    {
        if (camara == null)
        {
            return;
        }

        // SphereCastAll devuelve TODO lo que toca la esfera en su recorrido, incluidos los triggers
        // (el fuego es un trigger). Se recorre de lo más cercano a lo más lejano:
        // si antes del fuego hay una pared (collider sólido), el chorro no pasa.
        RaycastHit[] golpes = Physics.SphereCastAll(camara.position, radioChorro, camara.forward, alcance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        System.Array.Sort(golpes, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit golpe in golpes)
        {
            // El propio jugador no cuenta.
            if (golpe.collider.transform.IsChildOf(transform))
            {
                continue;
            }

            Fuego fuego = golpe.collider.GetComponentInParent<Fuego>();
            if (fuego != null && fuego.Encendido)
            {
                if (!fuego.RecibirExtintor(Time.deltaTime))
                {
                    tiempoAviso = segundosAvisoGrande;
                }
                return;
            }

            // Un collider sólido (pared, piso) frena el chorro. Los triggers (zonas) no.
            if (!golpe.collider.isTrigger)
            {
                return;
            }
        }
    }

    void MostrarTexto(string mensaje)
    {
        if (textoEstado != null)
        {
            textoEstado.text = mensaje;
        }
    }
}
