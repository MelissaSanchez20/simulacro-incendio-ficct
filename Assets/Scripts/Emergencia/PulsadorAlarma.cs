using UnityEngine;

// Pulsador de alarma en la pared (misión extra): el jugador lo activa con E (InteraccionJugador)
// para avisar a los bomberos. Pasa de rojo a verde y completa su misión en GestorMisiones.
public class PulsadorAlarma : MonoBehaviour
{
    [Header("Misión")]
    [SerializeField] string idMision = "pulsador";
    [SerializeField] string mensajeInteraccion = "Pulsa E para activar el pulsador de alarma";

    [Header("Aspecto")]
    [SerializeField] Color colorActivado = new Color(0.2f, 1f, 0.3f);
    [SerializeField] AudioSource sonido;   // opcional

    static readonly int idColorBase = Shader.PropertyToID("_BaseColor");

    public bool Activado { get; private set; }
    public string MensajeInteraccion => mensajeInteraccion;

    // Solo tiene sentido pulsarlo cuando ya hay una emergencia.
    public bool SePuedeActivar => !Activado && GestorEmergencia.Instancia != null &&
        GestorEmergencia.Instancia.EmergenciaIniciada;

    public void Activar()
    {
        if (!SePuedeActivar)
        {
            return;
        }
        Activado = true;

        // MaterialPropertyBlock: cambia el color de este pulsador sin modificar el material compartido.
        Renderer render = GetComponent<Renderer>();
        if (render != null)
        {
            MaterialPropertyBlock bloque = new MaterialPropertyBlock();
            render.GetPropertyBlock(bloque);
            bloque.SetColor(idColorBase, colorActivado);
            render.SetPropertyBlock(bloque);
        }

        if (sonido != null)
        {
            sonido.Play();
        }

        if (GestorMisiones.Instancia != null)
        {
            GestorMisiones.Instancia.Completar(idMision);
        }
    }
}
