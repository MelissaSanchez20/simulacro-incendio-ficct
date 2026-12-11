using UnityEngine;
using UnityEngine.InputSystem;

// Mueve al jugador en primera persona con CharacterController e Input Actions.
[RequireComponent(typeof(CharacterController))]
public class ControladorPrimeraPersona : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] Transform camara;
    [SerializeField] InputActionReference accionMover;
    [SerializeField] InputActionReference accionMirar;
    [SerializeField] InputActionReference accionCorrer;

    [Header("Velocidades (m/s)")]
    [SerializeField] float velocidadCaminar = 3.2f;
    [SerializeField] float velocidadCorrer = 5.4f;
    [SerializeField] float velocidadAgachado = 1.6f;
    [SerializeField] float gravedad = -20f;

    [Header("Agacharse (mantener Ctrl)")]
    [SerializeField] float alturaAgachado = 1.0f;
    [SerializeField] float alturaCamaraAgachado = 0.8f;
    [SerializeField] float rapidezAgacharse = 10f;

    [Header("Mirada")]
    [SerializeField] float sensibilidad = 0.12f;
    [SerializeField] float limiteVertical = 85f;

    CharacterController controlador;
    float velocidadVertical;
    float giroVertical;

    // Alturas de pie: se leen de la escena para no repetir los números en el código.
    float alturaDePie;
    float alturaCamaraDePie;
    float alturaActual;

    // Otros scripts (por ejemplo el daño por humo) podrán preguntar si el jugador va agachado.
    public bool EstaAgachado { get; private set; }

    void Awake()
    {
        controlador = GetComponent<CharacterController>();
        alturaDePie = controlador.height;
        alturaCamaraDePie = camara.localPosition.y;
        alturaActual = alturaDePie;
    }

    void OnEnable()
    {
        accionMover.action.Enable();
        accionMirar.action.Enable();
        accionCorrer.action.Enable();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        Mirar();
        Agacharse();
        Mover();
    }

    void Mirar()
    {
        Vector2 raton = accionMirar.action.ReadValue<Vector2>() * sensibilidad;

        // El cuerpo gira a los lados y solo la cámara mira arriba y abajo.
        transform.Rotate(0f, raton.x, 0f);
        giroVertical = Mathf.Clamp(giroVertical - raton.y, -limiteVertical, limiteVertical);
        camara.localRotation = Quaternion.Euler(giroVertical, 0f, 0f);
    }

    void Mover()
    {
        Vector2 entrada = accionMover.action.ReadValue<Vector2>();
        float velocidad = velocidadCaminar;
        if (EstaAgachado)
        {
            velocidad = velocidadAgachado;
        }
        else if (accionCorrer.action.IsPressed())
        {
            velocidad = velocidadCorrer;
        }

        // Convierte la tecla pulsada en una dirección según hacia dónde mira el jugador.
        Vector3 direccion = transform.right * entrada.x + transform.forward * entrada.y;
        Vector3 movimiento = direccion * velocidad;

        // La gravedad acumula velocidad hacia abajo mientras el jugador no toca el suelo.
        if (controlador.isGrounded && velocidadVertical < 0f)
        {
            velocidadVertical = -2f;
        }
        velocidadVertical += gravedad * Time.deltaTime;
        movimiento.y = velocidadVertical;

        controlador.Move(movimiento * Time.deltaTime);
    }

    void Agacharse()
    {
        bool quiereAgacharse = Keyboard.current != null && Keyboard.current.ctrlKey.isPressed;

        // Al soltar Ctrl solo se levanta si no hay un techo o una mesa encima.
        if (quiereAgacharse)
        {
            EstaAgachado = true;
        }
        else if (EstaAgachado && PuedeLevantarse())
        {
            EstaAgachado = false;
        }

        // Lerp con Time.deltaTime hace el cambio suave en lugar de un salto brusco.
        float alturaObjetivo = EstaAgachado ? alturaAgachado : alturaDePie;
        alturaActual = Mathf.Lerp(alturaActual, alturaObjetivo, rapidezAgacharse * Time.deltaTime);

        // El pivote está en los pies: el centro de la cápsula siempre queda a media altura.
        controlador.height = alturaActual;
        controlador.center = new Vector3(0f, alturaActual / 2f, 0f);

        // La cámara baja en la misma proporción que la cápsula.
        float progreso = Mathf.InverseLerp(alturaDePie, alturaAgachado, alturaActual);
        Vector3 posicionCamara = camara.localPosition;
        posicionCamara.y = Mathf.Lerp(alturaCamaraDePie, alturaCamaraAgachado, progreso);
        camara.localPosition = posicionCamara;
    }

    bool PuedeLevantarse()
    {
        // Lanza una esfera hacia arriba desde la cabeza agachada hasta la altura de pie.
        float radio = controlador.radius * 0.9f;
        Vector3 origen = transform.position + Vector3.up * (alturaActual - radio);
        float distancia = alturaDePie - alturaActual;
        return !Physics.SphereCast(origen, radio, Vector3.up, out _, distancia,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    // CharacterController impide mover al jugador directamente: se apaga, se mueve y se enciende.
    public void Teletransportar(Vector3 posicion)
    {
        controlador.enabled = false;
        transform.position = posicion;
        controlador.enabled = true;
        velocidadVertical = 0f;
    }
}