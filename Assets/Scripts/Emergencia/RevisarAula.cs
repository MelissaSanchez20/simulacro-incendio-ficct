using UnityEngine;

// Zona de un aula que hay que revisar (misión extra "revisar que el aula esté vacía").
// Necesita un Collider marcado como Is Trigger que cubra el aula. Cuando el jugador entra
// después de que sonó la alarma, la misión se completa.
// El CharacterController del jugador dispara OnTriggerEnter al entrar en un trigger.
[RequireComponent(typeof(BoxCollider))]
public class RevisarAula : MonoBehaviour
{
    [SerializeField] string idMision = "revisar_aula";

    bool revisada;

    void OnTriggerEnter(Collider otro)
    {
        if (revisada)
        {
            return;
        }

        // Solo cuenta el jugador (es el único con SaludJugador) y solo durante la emergencia.
        bool esJugador = otro.GetComponent<SaludJugador>() != null;
        bool emergencia = GestorEmergencia.Instancia != null && GestorEmergencia.Instancia.EmergenciaIniciada;
        if (!esJugador || !emergencia)
        {
            return;
        }

        revisada = true;
        if (GestorMisiones.Instancia != null)
        {
            GestorMisiones.Instancia.Completar(idMision);
        }
    }

    // Dibuja la zona en la vista Scene solo al seleccionarla (no se ve en el juego).
    void OnDrawGizmosSelected()
    {
        BoxCollider caja = GetComponent<BoxCollider>();
        if (caja == null)
        {
            return;
        }
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.25f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawCube(caja.center, caja.size);
    }
}
