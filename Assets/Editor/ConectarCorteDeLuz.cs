using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;

// Herramienta de editor: agrega LucesEdificio.Cortar al evento "Al Iniciar Emergencia" de GestorEmergencia.
// Hace lo mismo que el botón + del Inspector, pero sin arrastrar nada.
// Además repara el evento:
// - quita las filas repetidas (mismo objeto y mismo método), que aparecen al pulsar + sin querer
//   porque Unity copia la última fila;
// - quita las filas sin función (quedan así si se suelta un objeto en la fila equivocada);
// - agrega Evacuar para cada persona de la escena que no lo tenga.
public static class ConectarCorteDeLuz
{
    [MenuItem("FICCT/Conectar corte de luz")]
    static void Conectar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Corte de luz",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        GestorEmergencia gestor = Object.FindAnyObjectByType<GestorEmergencia>();
        LucesEdificio lucesEdificio = Object.FindAnyObjectByType<LucesEdificio>();
        if (gestor == null || lucesEdificio == null)
        {
            EditorUtility.DisplayDialog("Corte de luz",
                "No se encontró GestorEmergencia o LucesEdificio en la escena. No se cambió nada.", "Aceptar");
            return;
        }

        // El evento es un campo privado de GestorEmergencia: desde una herramienta de editor
        // se puede leer con reflexión (buscar el campo por su nombre).
        FieldInfo campo = typeof(GestorEmergencia).GetField("alIniciarEmergencia",
            BindingFlags.NonPublic | BindingFlags.Instance);
        UnityEvent evento = (UnityEvent)campo.GetValue(gestor);

        // Undo permite deshacer con Ctrl+Z.
        Undo.RecordObject(gestor, "Conectar corte de luz");

        int quitadas = QuitarRepetidas(evento);

        // Filas a medio armar: sin función, o LucesEdificio puesto con una función que no tiene.
        for (int i = evento.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            string metodo = evento.GetPersistentMethodName(i);
            bool sinFuncion = string.IsNullOrEmpty(metodo);
            bool lucesMal = evento.GetPersistentTarget(i) == lucesEdificio && metodo != "Cortar";
            if (sinFuncion || lucesMal)
            {
                UnityEventTools.RemovePersistentListener(evento, i);
                quitadas++;
            }
        }

        bool yaConectado = false;
        for (int i = 0; i < evento.GetPersistentEventCount(); i++)
        {
            if (evento.GetPersistentTarget(i) == lucesEdificio && evento.GetPersistentMethodName(i) == "Cortar")
            {
                yaConectado = true;
            }
        }

        if (!yaConectado)
        {
            UnityEventTools.AddVoidPersistentListener(evento, lucesEdificio.Cortar);
        }

        int personasAgregadas = AgregarPersonasFaltantes(evento);

        EditorUtility.SetDirty(gestor);
        EditorSceneManager.MarkSceneDirty(gestor.gameObject.scene);
        Selection.activeGameObject = gestor.gameObject;

        string mensaje = yaConectado ? "LucesEdificio.Cortar ya estaba conectado." : "LucesEdificio.Cortar conectado.";
        if (quitadas > 0)
        {
            mensaje += " Se quitaron " + quitadas + " fila(s) repetida(s) o sin función.";
        }
        if (personasAgregadas > 0)
        {
            mensaje += " Se agregó Evacuar para " + personasAgregadas + " persona(s).";
        }
        Debug.Log(mensaje + " Guarda la escena (Ctrl+S).");
    }

    // Cada PersonaEvacuando de la escena tiene que recibir la orden de evacuar.
    static int AgregarPersonasFaltantes(UnityEvent evento)
    {
        int agregadas = 0;
        PersonaEvacuando[] personas = Object.FindObjectsByType<PersonaEvacuando>(FindObjectsSortMode.None);
        foreach (PersonaEvacuando persona in personas)
        {
            bool tieneFila = false;
            for (int i = 0; i < evento.GetPersistentEventCount(); i++)
            {
                if (evento.GetPersistentTarget(i) == persona && evento.GetPersistentMethodName(i) == "Evacuar")
                {
                    tieneFila = true;
                }
            }

            if (!tieneFila)
            {
                UnityEventTools.AddVoidPersistentListener(evento, persona.Evacuar);
                agregadas++;
            }
        }
        return agregadas;
    }

    // Recorre de atrás hacia adelante para que borrar una fila no cambie el índice de las que faltan revisar.
    static int QuitarRepetidas(UnityEvent evento)
    {
        int quitadas = 0;
        for (int i = evento.GetPersistentEventCount() - 1; i > 0; i--)
        {
            for (int j = 0; j < i; j++)
            {
                bool mismoObjeto = evento.GetPersistentTarget(i) == evento.GetPersistentTarget(j);
                bool mismoMetodo = evento.GetPersistentMethodName(i) == evento.GetPersistentMethodName(j);
                if (mismoObjeto && mismoMetodo)
                {
                    UnityEventTools.RemovePersistentListener(evento, i);
                    quitadas++;
                    break;
                }
            }
        }
        return quitadas;
    }
}
