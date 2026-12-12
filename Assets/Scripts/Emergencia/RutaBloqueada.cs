using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

// Un derrumbe que bloquea una ruta durante la emergencia (por ejemplo, la salida principal).
// - Una corrutina espera a que suene la alarma y después segundosDespuesDeLaAlarma.
// - Caen los escombros (animación corta) y se activan:
//   · un NavMeshObstacle con Carve: "recorta" el NavMesh, así las personas ya no tienen camino por ahí
//     y recalculan su ruta (PersonaEvacuando elige otra salida);
//   · un BoxCollider sólido: el jugador tampoco puede pasar.
// - Las señales de esa salida pasan al estado Bloqueada (rojo) y aparece un aviso en pantalla.
[RequireComponent(typeof(NavMeshObstacle))]
[RequireComponent(typeof(BoxCollider))]
public class RutaBloqueada : MonoBehaviour
{
    [Header("Cuándo")]
    [SerializeField] float segundosDespuesDeLaAlarma = 20f;

    [Header("Partes")]
    [SerializeField] Transform escombros;          // objeto con los bloques (empieza oculto)
    [SerializeField] SenalSalida[] senales;        // señales que pasan a "Bloqueada"
    [SerializeField] float alturaCaida = 2f;
    [SerializeField] float segundosCaida = 0.4f;

    [Header("Aviso")]
    [SerializeField] TMP_Text textoAlerta;
    [SerializeField] string mensaje = "¡Derrumbe! La salida principal está bloqueada";
    [SerializeField] float segundosAviso = 4f;

    NavMeshObstacle obstaculo;
    BoxCollider bloqueo;

    public bool Bloqueada { get; private set; }

    void Awake()
    {
        obstaculo = GetComponent<NavMeshObstacle>();
        bloqueo = GetComponent<BoxCollider>();
        // Antes del derrumbe la ruta está libre.
        obstaculo.enabled = false;
        bloqueo.enabled = false;
        if (escombros != null)
        {
            escombros.gameObject.SetActive(false);
        }
        if (textoAlerta != null)
        {
            textoAlerta.text = "";
        }
    }

    // Start puede ser una corrutina: Unity la ejecuta paso a paso, frame tras frame.
    IEnumerator Start()
    {
        // WaitUntil espera hasta que la condición sea verdadera (revisándola en cada frame).
        yield return new WaitUntil(() =>
            GestorEmergencia.Instancia != null && GestorEmergencia.Instancia.EmergenciaIniciada);
        yield return new WaitForSeconds(segundosDespuesDeLaAlarma);
        Bloquear();
    }

    public void Bloquear()
    {
        if (Bloqueada)
        {
            return;
        }
        Bloqueada = true;

        obstaculo.enabled = true;
        bloqueo.enabled = true;

        if (senales != null)
        {
            foreach (SenalSalida senal in senales)
            {
                if (senal != null)
                {
                    senal.Bloquear();
                }
            }
        }

        if (escombros != null)
        {
            StartCoroutine(CaerEscombros());
        }
        if (textoAlerta != null)
        {
            StartCoroutine(MostrarAviso());
        }
        Debug.Log(name + ": ruta bloqueada. Las personas recalculan su camino.");
    }

    IEnumerator CaerEscombros()
    {
        Vector3 posicionFinal = escombros.localPosition;
        Vector3 posicionInicial = posicionFinal + Vector3.up * alturaCaida;
        escombros.localPosition = posicionInicial;
        escombros.gameObject.SetActive(true);

        float tiempo = 0f;
        while (tiempo < segundosCaida)
        {
            tiempo += Time.deltaTime;
            // t * t: empieza lento y acelera, como algo que cae.
            float t = Mathf.Clamp01(tiempo / segundosCaida);
            escombros.localPosition = Vector3.Lerp(posicionInicial, posicionFinal, t * t);
            yield return null;
        }
        escombros.localPosition = posicionFinal;
    }

    IEnumerator MostrarAviso()
    {
        textoAlerta.text = mensaje;
        yield return new WaitForSeconds(segundosAviso);
        textoAlerta.text = "";
    }
}
