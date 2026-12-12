using UnityEngine;
using UnityEngine.AI;

// Persona del edificio, movida por un NavMeshAgent. Pasa por estas fases:
// 1. Rutina: antes de la alarma camina despacio entre sus puntos de rutina (en el aula o por el
//    pasillo) y se queda un rato en cada uno.
// 2. Reaccionando: al sonar la alarma se frena unos instantes (cada persona tarda distinto).
// 3. Hacia la salida: corre a una salida (casi siempre la más cercana, a veces otra).
// 4. Hacia el punto de encuentro y, al llegar, a salvo.
// Cada persona elige al azar su velocidad, su tiempo de reacción y su salida: así no se mueven todas iguales.
// Se registra sola en GestorEmergencia: no hace falta agregarla al UnityEvent.
//
// Persona desorientada: al sonar la alarma NO evacúa. Se queda en el lugar mirando a los lados
// (y se pinta de amarillo) hasta que el jugador la encuentra y pulsa E (InteraccionJugador).
// Entonces lo sigue; al llegar cerca de una salida queda rescatada y sigue sola al punto de encuentro.
// Persona herida (atrapada): igual que la desorientada, pero no hace rutina (está quieta desde el
// principio), se pinta de naranja y al seguir al jugador camina más despacio.
// Puntaje: algunas personas (decano, docentes, estudiantes atrapados) valen puntos al rescatarlas.
// GestorMisiones suma los puntos de las rescatadas; EtiquetaPersona muestra el nombre y los puntos.
public class PersonaEvacuando : MonoBehaviour
{
    enum Fase { Rutina, Reaccionando, HaciaSalida, HaciaPuntoEncuentro, ASalvo, EsperandoAyuda, Siguiendo }

    [Header("Referencias")]
    [SerializeField] Transform puntoEncuentro;
    [SerializeField] Transform cuerpo;
    [Tooltip("Puntos afuera de cada salida del edificio. Si está vacío, va directo al punto de encuentro.")]
    [SerializeField] Transform[] salidas;

    [Header("Rutina previa")]
    [SerializeField] Vector3[] puntosRutina;
    [Tooltip("Elegir el siguiente punto al azar (en clase) o recorrerlos en orden (caminante).")]
    [SerializeField] bool rutinaAlAzar = true;
    [SerializeField] float esperaMinima = 2f;
    [SerializeField] float esperaMaxima = 6f;
    [SerializeField] float velocidadRutinaMinima = 1f;
    [SerializeField] float velocidadRutinaMaxima = 1.6f;

    [Header("Evacuación")]
    [SerializeField] float velocidadEvacuacionMinima = 3f;
    [SerializeField] float velocidadEvacuacionMaxima = 5.5f;
    [SerializeField] float reaccionMinima = 0.2f;
    [SerializeField] float reaccionMaxima = 2.5f;
    [Range(0f, 1f)]
    [SerializeField] float probabilidadSalidaCercana = 0.7f;
    [Tooltip("Radio alrededor del punto de encuentro: cada persona se para en un lugar distinto del patio.")]
    [SerializeField] float radioPuntoEncuentro = 3f;
    [SerializeField] float distanciaLlegada = 1.2f;

    [Header("Desorientada")]
    [Tooltip("Al sonar la alarma no evacúa sola: espera a que el jugador la guíe (tecla E).")]
    [SerializeField] bool desorientada;
    [SerializeField] Color colorDesorientada = new Color(1f, 0.85f, 0.1f);
    [SerializeField] float velocidadGiro = 70f;          // grados por segundo mientras mira a los lados
    [SerializeField] float distanciaAlGuia = 1.8f;       // se detiene a esta distancia del jugador
    [SerializeField] float velocidadSiguiendo = 4.5f;
    [Tooltip("A esta distancia de una salida queda rescatada y sigue sola al punto de encuentro.")]
    [SerializeField] float distanciaRescate = 3f;

    [Header("Herida")]
    [Tooltip("Está herida: no se mueve sola, espera ayuda y sigue al jugador despacio.")]
    [SerializeField] bool herida;
    [SerializeField] Color colorHerida = new Color(1f, 0.45f, 0.1f);
    [SerializeField] float velocidadHerida = 2.2f;

    [Header("Puntaje")]
    [Tooltip("Nombre que ve el jugador (\"Decano\", \"Docente\"...). Vacío = persona común.")]
    [SerializeField] string nombreVisible = "";
    [Tooltip("Puntos que suma el jugador al rescatarla (guiarla hasta una salida).")]
    [SerializeField] int puntos;

    [Header("Animación")]
    [SerializeField] float alturaRebote = 0.12f;
    [SerializeField] float pasosPorSegundo = 3f;

    // Cada cuánto se vuelve a pedir el camino hacia el jugador (cada frame sería un gasto innecesario).
    const float intervaloSeguir = 0.2f;
    static readonly int idColorBase = Shader.PropertyToID("_BaseColor");

    NavMeshAgent agente;
    Vector3 posicionCuerpo;
    Fase fase = Fase.Rutina;
    float temporizador;   // espera en la rutina, tiempo de reacción o intervalo al seguir, según la fase
    int indiceRutina = -1;
    float velocidadEvacuacion;
    float distanciaDetencionOriginal;
    Transform guia;

    public bool ASalvo => fase == Fase.ASalvo;
    public bool Evacuando => fase != Fase.Rutina;
    public bool EsDesorientada => desorientada;
    public bool EsHerida => herida;
    // Está esperando que el jugador la guíe (desorientada o herida, alarma ya sonó, nadie la guía todavía).
    public bool NecesitaAyuda => fase == Fase.EsperandoAyuda;
    public bool SiguiendoAlJugador => fase == Fase.Siguiendo;
    public bool Rescatada { get; private set; }
    public string NombreVisible => nombreVisible;
    public int Puntos => puntos;
    public int PuntosObtenidos => Rescatada ? puntos : 0;

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        posicionCuerpo = cuerpo.localPosition;
        distanciaDetencionOriginal = agente.stoppingDistance;

        if (puntoEncuentro == null)
        {
            GameObject punto = GameObject.Find("PuntoEncuentro");
            if (punto != null)
            {
                puntoEncuentro = punto.transform;
            }
        }

        // Cada persona es distinta: velocidad al caminar y al correr.
        agente.speed = Random.Range(velocidadRutinaMinima, velocidadRutinaMaxima);
        velocidadEvacuacion = Random.Range(velocidadEvacuacionMinima, velocidadEvacuacionMaxima);
        // Prioridades distintas ayudan a que dos personas que se cruzan no se traben (una le cede el paso).
        agente.avoidancePriority = Random.Range(30, 70);
        // Así no arrancan todas a caminar en el mismo frame.
        temporizador = Random.Range(0f, esperaMaxima);
    }

    void Start()
    {
        if (GestorEmergencia.Instancia != null)
        {
            GestorEmergencia.Instancia.Registrar(this);
        }
        else
        {
            Debug.LogWarning(name + ": no hay GestorEmergencia en la escena, nadie le avisará que evacúe.");
        }
    }

    void OnDestroy()
    {
        if (GestorEmergencia.Instancia != null)
        {
            GestorEmergencia.Instancia.QuitarRegistro(this);
        }
    }

    // La llama GestorEmergencia al sonar la alarma. Llamarla dos veces no hace nada nuevo.
    public void Evacuar()
    {
        if (fase != Fase.Rutina)
        {
            return;
        }
        agente.ResetPath();   // se frena: la persona se da cuenta de lo que pasa

        if (desorientada || herida)
        {
            fase = Fase.EsperandoAyuda;
            // Mientras está quieta la giramos nosotros; el agente no debe pisar esa rotación.
            agente.updateRotation = false;
            PintarCuerpo(herida ? colorHerida : colorDesorientada);
            return;
        }

        fase = Fase.Reaccionando;
        temporizador = Random.Range(reaccionMinima, reaccionMaxima);
    }

    // La llama InteraccionJugador cuando el jugador pulsa E frente a esta persona.
    public void SeguirA(Transform nuevoGuia)
    {
        if (!NecesitaAyuda)
        {
            return;
        }
        guia = nuevoGuia;
        fase = Fase.Siguiendo;
        temporizador = 0f;
        agente.updateRotation = true;
        agente.speed = herida ? velocidadHerida : velocidadSiguiendo;
        // stoppingDistance: el agente se frena a esa distancia del destino (no se mete encima del jugador).
        agente.stoppingDistance = distanciaAlGuia;
    }

    void Update()
    {
        switch (fase)
        {
            case Fase.Rutina:
                ActualizarRutina();
                break;

            case Fase.Reaccionando:
                temporizador -= Time.deltaTime;
                if (temporizador <= 0f)
                {
                    IrASalida();
                }
                break;

            case Fase.HaciaSalida:
                if (Llego())
                {
                    IrAlPuntoDeEncuentro();
                    break;
                }
                // Si un obstáculo (derrumbe, fuego) cortó el NavMesh, el agente ya no tiene un camino
                // completo hasta su salida: recalcula y elige otra salida que siga libre.
                // Si no queda ninguna, va directo al punto de encuentro por donde pueda.
                bool caminoCortado = !agente.pathPending && agente.pathStatus != NavMeshPathStatus.PathComplete;
                if (caminoCortado)
                {
                    IrASalida();
                }
                break;

            case Fase.HaciaPuntoEncuentro:
                if (Llego())
                {
                    fase = Fase.ASalvo;
                }
                break;

            case Fase.EsperandoAyuda:
                // La desorientada gira despacio, como buscando por dónde salir; la herida se queda quieta.
                if (!herida)
                {
                    transform.Rotate(0f, velocidadGiro * Time.deltaTime, 0f);
                }
                break;

            case Fase.Siguiendo:
                ActualizarSeguimiento();
                break;
        }

        AnimarCuerpo();
    }

    void ActualizarSeguimiento()
    {
        if (CercaDeUnaSalida())
        {
            // Ya está fuera de peligro: el resto del camino lo hace sola.
            Rescatada = true;
            guia = null;
            agente.stoppingDistance = distanciaDetencionOriginal;
            agente.speed = velocidadEvacuacion;
            QuitarPintura();
            IrAlPuntoDeEncuentro();
            return;
        }

        if (guia == null)
        {
            return;
        }

        temporizador -= Time.deltaTime;
        if (temporizador <= 0f)
        {
            temporizador = intervaloSeguir;
            agente.SetDestination(guia.position);
        }
    }

    bool CercaDeUnaSalida()
    {
        if (salidas == null)
        {
            return false;
        }
        foreach (Transform salida in salidas)
        {
            if (salida == null)
            {
                continue;
            }
            Vector3 diferencia = salida.position - transform.position;
            bool mismoPiso = Mathf.Abs(diferencia.y) < 1.5f;
            diferencia.y = 0f;
            if (mismoPiso && diferencia.magnitude <= distanciaRescate)
            {
                return true;
            }
        }
        return false;
    }

    // Cambia el color solo de esta persona (MaterialPropertyBlock), sin tocar el material compartido.
    void PintarCuerpo(Color color)
    {
        Renderer render = cuerpo.GetComponent<Renderer>();
        if (render == null)
        {
            return;
        }
        MaterialPropertyBlock bloque = new MaterialPropertyBlock();
        render.GetPropertyBlock(bloque);
        bloque.SetColor(idColorBase, color);
        render.SetPropertyBlock(bloque);
    }

    // Vuelve al color de su propio material (el traje del decano, la camisa de un docente...).
    void QuitarPintura()
    {
        Renderer render = cuerpo.GetComponent<Renderer>();
        if (render != null)
        {
            render.SetPropertyBlock(null);
        }
    }

    void ActualizarRutina()
    {
        // La herida no puede caminar sola: se queda donde está.
        if (herida || puntosRutina == null || puntosRutina.Length == 0)
        {
            return;
        }

        // Mientras camina hacia un punto no hace nada más.
        if (agente.pathPending || agente.remainingDistance > 0.3f)
        {
            return;
        }

        // Llegó: espera un rato antes de ir al siguiente punto.
        temporizador -= Time.deltaTime;
        if (temporizador > 0f)
        {
            return;
        }

        if (rutinaAlAzar)
        {
            indiceRutina = Random.Range(0, puntosRutina.Length);
        }
        else
        {
            indiceRutina = (indiceRutina + 1) % puntosRutina.Length;
        }
        agente.SetDestination(puntosRutina[indiceRutina]);
        temporizador = Random.Range(esperaMinima, esperaMaxima);
    }

    void IrASalida()
    {
        agente.speed = velocidadEvacuacion;

        Transform salida = ElegirSalida();
        if (salida == null)
        {
            IrAlPuntoDeEncuentro();
            return;
        }

        fase = Fase.HaciaSalida;
        agente.SetDestination(salida.position);
    }

    // Calcula el camino real (por el NavMesh, con escaleras y puertas) a cada salida y elige la más corta.
    // A veces elige otra al azar: en un simulacro no todos toman la mejor ruta.
    Transform ElegirSalida()
    {
        if (salidas == null || salidas.Length == 0)
        {
            return null;
        }

        Transform cercana = null;
        Transform otra = null;
        float menorDistancia = float.MaxValue;
        NavMeshPath camino = new NavMeshPath();

        foreach (Transform salida in salidas)
        {
            if (salida == null)
            {
                continue;
            }

            // Una salida sin camino completo está bloqueada: no se elige.
            if (!agente.CalculatePath(salida.position, camino) || camino.status != NavMeshPathStatus.PathComplete)
            {
                continue;
            }

            float distancia = LargoDelCamino(camino);
            if (distancia < menorDistancia)
            {
                if (cercana != null)
                {
                    otra = cercana;
                }
                menorDistancia = distancia;
                cercana = salida;
            }
            else
            {
                otra = salida;
            }
        }

        if (otra != null && Random.value > probabilidadSalidaCercana)
        {
            return otra;
        }
        return cercana;
    }

    static float LargoDelCamino(NavMeshPath camino)
    {
        float largo = 0f;
        for (int i = 1; i < camino.corners.Length; i++)
        {
            largo += Vector3.Distance(camino.corners[i - 1], camino.corners[i]);
        }
        return largo;
    }

    void IrAlPuntoDeEncuentro()
    {
        fase = Fase.HaciaPuntoEncuentro;
        if (puntoEncuentro == null)
        {
            Debug.LogWarning(name + ": no tiene punto de encuentro asignado.");
            return;
        }

        // Un lugar al azar alrededor del punto: así no se amontonan todos en el mismo metro cuadrado.
        Vector2 desvio = Random.insideUnitCircle * radioPuntoEncuentro;
        agente.SetDestination(puntoEncuentro.position + new Vector3(desvio.x, 0f, desvio.y));
    }

    // Con un camino parcial (cortado) la persona llega al final del tramo, pero no al destino:
    // por eso además se pide que el camino esté completo.
    bool Llego()
    {
        return !agente.pathPending
            && agente.pathStatus == NavMeshPathStatus.PathComplete
            && agente.remainingDistance <= distanciaLlegada;
    }

    // Rebote del cuerpo al caminar: más alto cuanto más rápido va (velocity / speed va de 0 a 1).
    void AnimarCuerpo()
    {
        float rapidez = agente.speed > 0f ? agente.velocity.magnitude / agente.speed : 0f;
        float rebote = Mathf.Abs(Mathf.Sin(Time.time * pasosPorSegundo * Mathf.PI)) * alturaRebote * rapidez;
        cuerpo.localPosition = posicionCuerpo + Vector3.up * rebote;
    }
}
