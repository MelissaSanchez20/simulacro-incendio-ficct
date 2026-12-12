using TMPro;
using UnityEngine;

// Cartel flotante sobre la cabeza de una persona con puntaje: "Decano · 100 pts".
// Siempre mira a la cámara (billboard) y, cuando la persona queda rescatada, pasa a verde.
// Va en un hijo de la persona con un TextMeshPro (texto 3D, no de la interfaz).
public class EtiquetaPersona : MonoBehaviour
{
    [SerializeField] PersonaEvacuando persona;
    [SerializeField] TMP_Text texto;
    [SerializeField] Color colorPendiente = new Color(1f, 0.9f, 0.3f);
    [SerializeField] Color colorRescatada = new Color(0.4f, 1f, 0.4f);

    Transform camara;
    bool mostrandoRescatada;

    void Start()
    {
        if (persona == null)
        {
            persona = GetComponentInParent<PersonaEvacuando>();
        }
        if (texto == null)
        {
            texto = GetComponent<TMP_Text>();
        }
        if (Camera.main != null)
        {
            camara = Camera.main.transform;
        }
        Actualizar(false);
    }

    // LateUpdate corre después de que la persona y la cámara se movieron: el cartel no tiembla.
    void LateUpdate()
    {
        if (camara != null)
        {
            // Mismo sentido que la mirada de la cámara: el texto se lee de frente y no al revés.
            transform.rotation = Quaternion.LookRotation(transform.position - camara.position);
        }

        bool rescatada = persona != null && persona.Rescatada;
        if (rescatada != mostrandoRescatada)
        {
            Actualizar(rescatada);
        }
    }

    void Actualizar(bool rescatada)
    {
        mostrandoRescatada = rescatada;
        if (texto == null || persona == null)
        {
            return;
        }
        string estado = rescatada ? "¡Rescatado! +" : "";
        texto.text = persona.NombreVisible + "\n<size=70%>" + estado + persona.Puntos + " pts</size>";
        texto.color = rescatada ? colorRescatada : colorPendiente;
    }
}
