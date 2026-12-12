using UnityEngine;

// Pasa todas las señales de salida de la escena al modo emergencia.
// Así el UnityEvent de GestorEmergencia necesita una sola fila y no una por cartel.
public class SenalesEdificio : MonoBehaviour
{
    SenalSalida[] senales;
    bool activas;

    void Awake()
    {
        // Busca en toda la escena (no solo en los hijos): las señales de la planta baja
        // están dentro de PlantaBaja/Senales y las demás dentro de este objeto.
        senales = FindObjectsByType<SenalSalida>(FindObjectsSortMode.None);
    }

    // Se llama desde el UnityEvent de GestorEmergencia.
    public void ActivarEmergencia()
    {
        if (activas)
        {
            return;
        }
        activas = true;

        foreach (SenalSalida senal in senales)
        {
            senal.ActivarEmergencia();
        }
    }
}
