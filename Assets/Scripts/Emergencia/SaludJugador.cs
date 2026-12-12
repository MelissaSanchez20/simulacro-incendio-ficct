using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
 
// La vida del jugador. Si toca el fuego se prende: pierde vida poco a poco,
// la pantalla se pone roja y ve llamas. Si la vida llega a 0, pierde.
public class SaludJugador : MonoBehaviour
{
    [Header("Vida")]
    [SerializeField] float vidaMaxima = 100f;
    [SerializeField] float danoPorSegundo = 20f;
    [SerializeField] float segundosEnLlamas = 2f;   // sigue ardiendo un rato después de salir del fuego
 
    [Header("Referencias")]
    [SerializeField] ControladorPrimeraPersona controlador;
    [SerializeField] Slider barraVida;
    [SerializeField] Image pantallaRoja;
    [SerializeField] ParticleSystem llamasEnVista;
    [SerializeField] AudioSource sonidoQuemadura;
    [SerializeField] GameObject mensajeFinal;
 
    float vida;
    float tiempoEnLlamas;   // segundos que le quedan ardiendo
    bool derrotado;
    string causa = "Te quemaste con el fuego";   // se muestra en la pantalla de resultados
 
    void Start()
    {
        vida = vidaMaxima;
        barraVida.maxValue = vidaMaxima;
        barraVida.value = vida;
        mensajeFinal.SetActive(false);
    }
 
    // La llama el fuego en cada cuadro mientras el jugador lo toca.
    public void Prender()
    {
        tiempoEnLlamas = segundosEnLlamas;
        causa = "Te quemaste con el fuego";
    }
 
    // Daño directo (por ejemplo, el humo: DanoPorHumo). La cantidad ya viene multiplicada por Time.deltaTime.
    public void RecibirDano(float cantidad, string motivo = "El humo te asfixió")
    {
        if (derrotado)
        {
            return;
        }
        causa = motivo;
        vida -= cantidad;
        barraVida.value = vida;
        if (vida <= 0f)
        {
            Perder();
        }
    }
 
    void Update()
    {
        if (derrotado)
        {
            // Con R se vuelve a cargar la escena desde el principio.
            // (Si hay pantalla de resultados, el reinicio lo maneja ella.)
            if (PantallaResultados.Instancia == null && Keyboard.current.rKey.wasPressedThisFrame)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            return;
        }
 
        bool ardiendo = tiempoEnLlamas > 0f;
        if (ardiendo)
        {
            tiempoEnLlamas -= Time.deltaTime;
            // Time.deltaTime son los segundos desde el cuadro anterior:
            // multiplicar por él hace que se pierda danoPorSegundo en cada segundo.
            vida -= danoPorSegundo * Time.deltaTime;
            barraVida.value = vida;
            if (vida <= 0f)
            {
                Perder();
                return;
            }
        }
 
        MostrarQuemadura(ardiendo);
    }
 
    void MostrarQuemadura(bool ardiendo)
    {
        // Cuanta menos vida, más roja la pantalla. Mientras arde, además titila.
        float alfa = (1f - vida / vidaMaxima) * 0.5f;
        if (ardiendo)
        {
            alfa += 0.15f + Mathf.PingPong(Time.time * 2f, 0.15f);
        }
        Color color = pantallaRoja.color;
        color.a = alfa;
        pantallaRoja.color = color;
 
        // Enciende o apaga las llamas y el sonido solo cuando cambia el estado.
        if (ardiendo && !llamasEnVista.isPlaying)
        {
            llamasEnVista.Play();
            sonidoQuemadura.Play();
        }
        else if (!ardiendo && llamasEnVista.isPlaying)
        {
            llamasEnVista.Stop();
            sonidoQuemadura.Stop();
        }
    }
 
    void Perder()
    {
        derrotado = true;
        vida = 0f;
        barraVida.value = 0f;
        controlador.enabled = false;   // ya no se mueve, y su OnDisable libera el ratón
        llamasEnVista.Stop();
        sonidoQuemadura.Stop();
        Debug.Log("El jugador perdió: " + causa);

        // Con pantalla de resultados se muestra el resumen; si no, el mensaje viejo.
        if (PantallaResultados.Instancia != null)
        {
            PantallaResultados.Instancia.Terminar(false, causa);
        }
        else
        {
            mensajeFinal.SetActive(true);
        }
    }
}
