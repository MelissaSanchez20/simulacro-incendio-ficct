using UnityEngine;

// Los tres estados que puede mostrar una señal de salida.
public enum EstadoSenal
{
    Normal,      // verde, encendida fija
    Emergencia,  // verde más brillante, late despacio
    Bloqueada    // roja, parpadea rápido: por aquí NO se sale
}

// Cartel de salida que usa el material del Shader Graph SG_SenalSalida.
// El shader tiene 4 propiedades (color, intensidad, parpadeo y velocidad de parpadeo);
// este script solo cambia esos valores según el estado.
public class SenalSalida : MonoBehaviour
{
    [Header("Estado")]
    [SerializeField] EstadoSenal estadoInicial = EstadoSenal.Normal;
    [Tooltip("Marcar si esta señal lleva a una ruta cortada: al iniciar la emergencia se pone en rojo.")]
    [SerializeField] bool bloqueadaEnEmergencia;

    [Header("Normal")]
    [SerializeField] Color colorNormal = new Color(0.1f, 0.7f, 0.25f);
    [SerializeField] float intensidadNormal = 1f;

    [Header("Emergencia")]
    [SerializeField] Color colorEmergencia = new Color(0.1f, 1f, 0.3f);
    [SerializeField] float intensidadEmergencia = 4f;
    [SerializeField] float velocidadEmergencia = 3f;

    [Header("Bloqueada")]
    [SerializeField] Color colorBloqueada = new Color(1f, 0.08f, 0.08f);
    [SerializeField] float intensidadBloqueada = 5f;
    [SerializeField] float velocidadBloqueada = 10f;

    // Shader.PropertyToID convierte el nombre (Reference del Shader Graph) en un número:
    // es más rápido que pasar el texto cada vez.
    static readonly int idColor = Shader.PropertyToID("_ColorSenal");
    static readonly int idIntensidad = Shader.PropertyToID("_Intensidad");
    static readonly int idParpadeo = Shader.PropertyToID("_Parpadeo");
    static readonly int idVelocidad = Shader.PropertyToID("_VelocidadParpadeo");

    Renderer render;
    // Un MaterialPropertyBlock cambia los valores solo para ESTE cartel:
    // todas las señales comparten el mismo material y cada una puede verse distinta.
    MaterialPropertyBlock bloque;

    public EstadoSenal Estado { get; private set; }

    void Awake()
    {
        render = GetComponent<Renderer>();
        bloque = new MaterialPropertyBlock();
    }

    void Start()
    {
        CambiarEstado(estadoInicial);
    }

    // Se llama desde SenalesEdificio al iniciar la emergencia.
    public void ActivarEmergencia()
    {
        CambiarEstado(bloqueadaEnEmergencia ? EstadoSenal.Bloqueada : EstadoSenal.Emergencia);
    }

    // Para la ruta bloqueada (etapa 11): se puede llamar desde un UnityEvent o desde otro script.
    public void Bloquear()
    {
        CambiarEstado(EstadoSenal.Bloqueada);
    }

    public void PonerNormal()
    {
        CambiarEstado(EstadoSenal.Normal);
    }

    public void CambiarEstado(EstadoSenal nuevoEstado)
    {
        Estado = nuevoEstado;

        switch (nuevoEstado)
        {
            case EstadoSenal.Normal:
                Aplicar(colorNormal, intensidadNormal, 0f, 0f);
                break;
            case EstadoSenal.Emergencia:
                Aplicar(colorEmergencia, intensidadEmergencia, 1f, velocidadEmergencia);
                break;
            case EstadoSenal.Bloqueada:
                Aplicar(colorBloqueada, intensidadBloqueada, 1f, velocidadBloqueada);
                break;
        }
    }

    void Aplicar(Color color, float intensidad, float parpadeo, float velocidad)
    {
        render.GetPropertyBlock(bloque);
        bloque.SetColor(idColor, color);
        bloque.SetFloat(idIntensidad, intensidad);
        bloque.SetFloat(idParpadeo, parpadeo);
        bloque.SetFloat(idVelocidad, velocidad);
        render.SetPropertyBlock(bloque);
    }
}
