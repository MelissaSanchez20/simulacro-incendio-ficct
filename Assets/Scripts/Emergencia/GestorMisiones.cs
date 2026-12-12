using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

// Lleva la cuenta de las misiones y las muestra en el HUD desde que suena la alarma.
// - Misión principal: rescatar a cierta cantidad de personas (heridas o desorientadas) guiándolas con E.
//   El número sale de GestorEmergencia.CantidadRescatadas.
// - Misiones extra: cada objeto de misión (PulsadorAlarma, RevisarAula) llama a Completar(id).
// - Puntaje: cada persona con puntos (decano 100, docentes 50, estudiantes atrapados 25) los suma
//   al quedar rescatada. Solo se muestra: no cambia la condición de victoria.
// La pantalla de resultados (etapa 12) lee de aquí qué se cumplió.
public class GestorMisiones : MonoBehaviour
{
    // Una misión extra: el id la identifica en el código; la descripción es lo que ve el jugador.
    [System.Serializable]
    public class MisionExtra
    {
        public string id;
        public string descripcion;
        [HideInInspector] public bool completada;
    }

    public static GestorMisiones Instancia { get; private set; }

    [Header("Rescates")]
    [SerializeField] int rescatesNecesarios = 3;
    [SerializeField] string descripcionRescates = "Rescatar personas heridas o desorientadas (E)";

    [Header("Misiones extra")]
    [SerializeField] List<MisionExtra> misionesExtra = new List<MisionExtra>();

    [Header("HUD")]
    [SerializeField] TMP_Text textoMisiones;
    [SerializeField] Color colorPendiente = Color.white;
    [SerializeField] Color colorCompletada = new Color(0.4f, 1f, 0.4f);

    // StringBuilder arma textos largos sin crear un string nuevo por cada +.
    readonly StringBuilder texto = new StringBuilder();

    public int RescatesNecesarios => rescatesNecesarios;
    public int Rescatados => GestorEmergencia.Instancia != null ? GestorEmergencia.Instancia.CantidadRescatadas : 0;
    public bool RescatesCompletos => Rescatados >= rescatesNecesarios;
    public IReadOnlyList<MisionExtra> MisionesExtra => misionesExtra;

    public int MisionesExtraCompletadas
    {
        get
        {
            int cantidad = 0;
            foreach (MisionExtra mision in misionesExtra)
            {
                if (mision.completada)
                {
                    cantidad++;
                }
            }
            return cantidad;
        }
    }

    // Puntos de las personas rescatadas y el total posible (si se rescatara a todas las que valen puntos).
    public int Puntaje => SumarPuntos(true);
    public int PuntajeMaximo => SumarPuntos(false);

    int SumarPuntos(bool soloRescatadas)
    {
        GestorEmergencia gestor = GestorEmergencia.Instancia;
        if (gestor == null)
        {
            return 0;
        }
        int total = 0;
        foreach (PersonaEvacuando persona in gestor.Personas)
        {
            total += soloRescatadas ? persona.PuntosObtenidos : persona.Puntos;
        }
        return total;
    }

    public bool TodasCompletas => RescatesCompletos && MisionesExtraCompletadas == misionesExtra.Count;

    void Awake()
    {
        Instancia = this;
    }

    void OnDestroy()
    {
        if (Instancia == this)
        {
            Instancia = null;
        }
    }

    // Lo llaman los objetos de misión. Devuelve true si la misión no estaba completada todavía.
    public bool Completar(string id)
    {
        foreach (MisionExtra mision in misionesExtra)
        {
            if (mision.id == id && !mision.completada)
            {
                mision.completada = true;
                Debug.Log("Misión completada: " + mision.descripcion);
                return true;
            }
        }
        return false;
    }

    void Update()
    {
        if (textoMisiones == null)
        {
            return;
        }

        // Antes de la alarma no hay misiones que mostrar.
        bool emergencia = GestorEmergencia.Instancia != null && GestorEmergencia.Instancia.EmergenciaIniciada;
        if (!emergencia)
        {
            textoMisiones.text = "";
            return;
        }

        texto.Clear();
        texto.Append("<b>MISIONES</b>\n");
        AgregarLinea(descripcionRescates + " (" + Mathf.Min(Rescatados, rescatesNecesarios) + "/" +
            rescatesNecesarios + ")", RescatesCompletos);
        foreach (MisionExtra mision in misionesExtra)
        {
            AgregarLinea(mision.descripcion, mision.completada);
        }
        int maximo = PuntajeMaximo;
        if (maximo > 0)
        {
            texto.Append("<b>PUNTAJE: ").Append(Puntaje).Append(" / ").Append(maximo).Append("</b>\n");
        }
        textoMisiones.text = texto.ToString();
    }

    // TextMeshPro entiende etiquetas de "rich text" como <color=#RRGGBB> para pintar parte del texto.
    void AgregarLinea(string descripcion, bool completada)
    {
        string color = ColorUtility.ToHtmlStringRGB(completada ? colorCompletada : colorPendiente);
        texto.Append("<color=#").Append(color).Append(">");
        texto.Append(completada ? "[X] " : "[  ] ").Append(descripcion);
        texto.Append("</color>\n");
    }
}
