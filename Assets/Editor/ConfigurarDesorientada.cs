using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramienta de editor para la etapa 7 (persona desorientada + tecla E).
// Se usa desde el menú FICCT > Configurar persona desorientada y después se guarda la escena.
//
// 1. Marca como desorientada a Persona_P2_4_Aula3 (está sola en el Aula 3 del piso 2:
//    el jugador tiene que subir a buscarla).
// 2. Agrega InteraccionJugador al Jugador y le asigna la cámara y el controlador.
// 3. Crea en el HUD el texto TextoInteraccion ("Pulsa E...") y se lo asigna.
// Se puede usar más de una vez: no duplica componentes ni textos.
public static class ConfigurarDesorientada
{
    const string nombrePersona = "Persona_P2_4_Aula3";

    [MenuItem("FICCT/Configurar persona desorientada")]
    static void Configurar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Persona desorientada",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        GameObject persona = GameObject.Find(nombrePersona);
        GameObject jugador = GameObject.Find("Jugador");
        GameObject hud = GameObject.Find("HUD");
        if (persona == null || persona.GetComponent<PersonaEvacuando>() == null || jugador == null || hud == null)
        {
            EditorUtility.DisplayDialog("Persona desorientada",
                "No se encontró " + nombrePersona + ", Jugador o HUD. Primero usa FICCT > Generar personas. " +
                "No se cambió nada.", "Aceptar");
            return;
        }

        // 1. Persona desorientada (campo privado [SerializeField]: se escribe con SerializedObject).
        SerializedObject datosPersona = new SerializedObject(persona.GetComponent<PersonaEvacuando>());
        datosPersona.FindProperty("desorientada").boolValue = true;
        datosPersona.ApplyModifiedProperties();

        // 2. Interacción del jugador.
        InteraccionJugador interaccion = jugador.GetComponent<InteraccionJugador>();
        if (interaccion == null)
        {
            interaccion = Undo.AddComponent<InteraccionJugador>(jugador);
        }

        // 3. Texto del aviso en el HUD.
        TMP_Text texto = CrearTexto(hud.transform);

        Camera camara = jugador.GetComponentInChildren<Camera>();
        SerializedObject datosInteraccion = new SerializedObject(interaccion);
        datosInteraccion.FindProperty("camara").objectReferenceValue = camara != null ? camara.transform : null;
        datosInteraccion.FindProperty("controlador").objectReferenceValue =
            jugador.GetComponent<ControladorPrimeraPersona>();
        datosInteraccion.FindProperty("textoAviso").objectReferenceValue = texto;
        datosInteraccion.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(jugador.scene);
        Selection.activeGameObject = persona;
        Debug.Log(nombrePersona + " quedó desorientada; InteraccionJugador y TextoInteraccion listos. " +
            "Guarda la escena (Ctrl+S).");
    }

    static TMP_Text CrearTexto(Transform hud)
    {
        Transform existente = hud.Find("TextoInteraccion");
        if (existente != null)
        {
            return existente.GetComponent<TMP_Text>();
        }

        // Los elementos de UI usan RectTransform en vez de Transform.
        GameObject objeto = new GameObject("TextoInteraccion", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(objeto, "Configurar persona desorientada");
        objeto.layer = hud.gameObject.layer;
        objeto.transform.SetParent(hud, false);

        // Anclado al centro de la pantalla, un poco más abajo de la mira.
        RectTransform rect = (RectTransform)objeto.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, -90f);
        rect.sizeDelta = new Vector2(900f, 60f);

        TextMeshProUGUI texto = objeto.AddComponent<TextMeshProUGUI>();
        texto.text = "";
        texto.fontSize = 30f;
        texto.alignment = TextAlignmentOptions.Center;
        texto.color = Color.white;
        texto.raycastTarget = false;   // es solo un aviso: no debe bloquear clics
        return texto;
    }
}
