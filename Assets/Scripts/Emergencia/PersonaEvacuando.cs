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
public class PersonaEvacuando : MonoBehaviour
{
    enum Fase { Rutina, Reaccionando, HaciaSalida, HaciaPuntoEncuentro, ASalvo }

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

    [Header("Animación")]
    [SerializeField] float alturaRebote = 0.12f;
    [SerializeField] float pasosPorSegundo = 3f;

    NavMeshAgent agente;
    Vector3 posicionCuerpo;
    Fase fase = Fase.Rutina;
    float temporizador;   // espera en la rutina o tiempo de reacción, según la fase
    int indiceRutina = -1;
    float velocidadEvacuacion;

    public bool ASalvo => fase == Fase.ASalvo;
    public bool Evacuando => fase != Fase.Rutina;

    void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
        posicionCuerpo = cuerpo.localPosition;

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
        fase = Fase.Reaccionando;
        temporizador = Random.Range(reaccionMinima, reaccionMaxima);
        agente.ResetPath();   // se frena: la persona se da cuenta de lo que pasa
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
                // Si la salida quedó cortada (por ejemplo, por el fuego), el NavMesh no encuentra
                // un camino completo: en ese caso va directo al punto de encuentro por otro lado.
                bool caminoCortado = !agente.pathPending && agente.pathStatus != NavMeshPathStatus.PathComplete;
                if (Llego() || caminoCortado)
                {
                    IrAlPuntoDeEncuentro();
                }
                break;

            case Fase.HaciaPuntoEncuentro:
                if (Llego())
                {
                    fase = Fase.ASalvo;
                }
                break;
        }

        AnimarCuerpo();
    }

    void ActualizarRutina()
    {
        if (puntosRutina == null || puntosRutina.Length == 0)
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
