using System.Collections;
using UnityEngine;

// Luces normales del edificio (aulas, pasillos, escalera).
// Al iniciar la emergencia se corta la luz: parpadean un momento y se apagan,
// y solo quedan encendidas las luces de emergencia (LucesAlarma).
public class LucesEdificio : MonoBehaviour
{
    [Header("Corte de luz")]
    [SerializeField] float duracionParpadeo = 1.5f;
    [SerializeField] float pausaMinima = 0.05f;
    [SerializeField] float pausaMaxima = 0.2f;

    Light[] luces;
    bool cortadas;

    void Awake()
    {
        // Toma todas las luces hijas: así no hay que arrastrar decenas de luces en el Inspector.
        luces = GetComponentsInChildren<Light>(true);
    }

    // Se llama desde el UnityEvent de GestorEmergencia.
    public void Cortar()
    {
        if (cortadas)
        {
            return;
        }
        cortadas = true;
        StartCoroutine(ParpadearYApagar());
    }

    // Una corrutina puede esperar (yield) sin congelar el juego: el parpadeo dura varios frames.
    IEnumerator ParpadearYApagar()
    {
        float tiempo = 0f;
        while (tiempo < duracionParpadeo)
        {
            // Cada luz queda encendida o apagada al azar, como una falla eléctrica.
            foreach (Light luz in luces)
            {
                luz.enabled = Random.value > 0.5f;
            }

            float pausa = Random.Range(pausaMinima, pausaMaxima);
            yield return new WaitForSeconds(pausa);
            tiempo += pausa;
        }

        foreach (Light luz in luces)
        {
            luz.enabled = false;
        }
    }
}
