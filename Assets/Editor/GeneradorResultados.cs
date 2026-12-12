using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Herramienta de editor para la etapa 12 (pantalla de resultados).
// Se usa desde el menú FICCT > Generar pantalla de resultados y después se guarda la escena.
//
// 1. En el HUD crea el panel PantallaResultados (oculto): fondo oscuro de pantalla completa,
//    Titulo, Detalle y BotonReiniciar.
// 2. Crea `Resultados` dentro de Emergencia con el componente PantallaResultados y le asigna
//    el jugador, su controlador, el punto de encuentro y las partes del panel.
//    (El script va en un objeto aparte porque el panel empieza desactivado, y un objeto
//    desactivado no ejecuta Update.)
// Se puede usar más de una vez: no duplica nada.
public static class GeneradorResultados
{
    [MenuItem("FICCT/Generar pantalla de resultados")]
    static void Generar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Resultados",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        GameObject emergencia = GameObject.Find("Emergencia");
        GameObject hud = GameObject.Find("HUD");
        GameObject jugador = GameObject.Find("Jugador");
        GameObject puntoEncuentro = GameObject.Find("PuntoEncuentro");
        if (emergencia == null || hud == null || jugador == null || puntoEncuentro == null)
        {
            EditorUtility.DisplayDialog("Resultados",
                "Falta Emergencia, HUD, Jugador o PuntoEncuentro. No se cambió nada.", "Aceptar");
            return;
        }

        // ---------- Panel ----------
        Transform panel = hud.transform.Find("PantallaResultados");
        if (panel == null)
        {
            panel = CrearPanel(hud.transform);
        }

        // ---------- Componente ----------
        Transform objeto = emergencia.transform.Find("Resultados");
        if (objeto == null)
        {
            objeto = new GameObject("Resultados").transform;
            Undo.RegisterCreatedObjectUndo(objeto.gameObject, "Generar resultados");
            objeto.SetParent(emergencia.transform, false);
        }
        PantallaResultados pantalla = objeto.GetComponent<PantallaResultados>();
        if (pantalla == null)
        {
            pantalla = Undo.AddComponent<PantallaResultados>(objeto.gameObject);
        }

        // Campos privados [SerializeField]: se escriben con SerializedObject, como lo haría el Inspector.
        SerializedObject datos = new SerializedObject(pantalla);
        datos.FindProperty("jugador").objectReferenceValue = jugador.transform;
        datos.FindProperty("controlador").objectReferenceValue = jugador.GetComponent<ControladorPrimeraPersona>();
        datos.FindProperty("puntoEncuentro").objectReferenceValue = puntoEncuentro.transform;
        datos.FindProperty("panel").objectReferenceValue = panel.gameObject;
        datos.FindProperty("titulo").objectReferenceValue = panel.Find("Titulo").GetComponent<TMP_Text>();
        datos.FindProperty("detalle").objectReferenceValue = panel.Find("Detalle").GetComponent<TMP_Text>();
        datos.FindProperty("botonReiniciar").objectReferenceValue = panel.Find("BotonReiniciar").GetComponent<Button>();
        datos.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(emergencia.scene);
        Selection.activeGameObject = objeto.gameObject;
        Debug.Log("Pantalla de resultados lista (HUD/PantallaResultados + Emergencia/Resultados). " +
            "Guarda la escena (Ctrl+S).");
    }

    static Transform CrearPanel(Transform hud)
    {
        // Fondo oscuro que cubre toda la pantalla (anclas de 0 a 1 en ambos ejes = estirado).
        GameObject fondo = CrearUI("PantallaResultados", hud);
        RectTransform rectFondo = (RectTransform)fondo.transform;
        rectFondo.anchorMin = Vector2.zero;
        rectFondo.anchorMax = Vector2.one;
        rectFondo.offsetMin = Vector2.zero;
        rectFondo.offsetMax = Vector2.zero;
        Image imagenFondo = fondo.AddComponent<Image>();
        imagenFondo.color = new Color(0f, 0f, 0f, 0.82f);
        // Último hijo del HUD: se dibuja encima de todo lo demás.
        fondo.transform.SetAsLastSibling();

        TextMeshProUGUI titulo = CrearTexto("Titulo", fondo.transform, 64f, TextAlignmentOptions.Center);
        titulo.fontStyle = FontStyles.Bold;
        Colocar(titulo.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(1200f, 100f));

        TextMeshProUGUI detalle = CrearTexto("Detalle", fondo.transform, 28f, TextAlignmentOptions.TopLeft);
        Colocar(detalle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(1000f, 480f));

        GameObject boton = CrearUI("BotonReiniciar", fondo.transform);
        Colocar((RectTransform)boton.transform, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(320f, 70f));
        Image imagenBoton = boton.AddComponent<Image>();
        imagenBoton.color = new Color(0.85f, 0.25f, 0.2f);
        Button componenteBoton = boton.AddComponent<Button>();
        componenteBoton.targetGraphic = imagenBoton;

        TextMeshProUGUI textoBoton = CrearTexto("Texto", boton.transform, 30f, TextAlignmentOptions.Center);
        textoBoton.text = "Reiniciar (R)";
        RectTransform rectTexto = textoBoton.rectTransform;
        rectTexto.anchorMin = Vector2.zero;
        rectTexto.anchorMax = Vector2.one;
        rectTexto.offsetMin = Vector2.zero;
        rectTexto.offsetMax = Vector2.zero;

        // Oculto hasta que termine la partida.
        fondo.SetActive(false);
        return fondo.transform;
    }

    static GameObject CrearUI(string nombre, Transform padre)
    {
        // Los elementos de UI usan RectTransform en vez de Transform.
        GameObject objeto = new GameObject(nombre, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(objeto, "Generar resultados");
        objeto.layer = padre.gameObject.layer;
        objeto.transform.SetParent(padre, false);
        return objeto;
    }

    static TextMeshProUGUI CrearTexto(string nombre, Transform padre, float tamano, TextAlignmentOptions alineacion)
    {
        GameObject objeto = CrearUI(nombre, padre);
        TextMeshProUGUI texto = objeto.AddComponent<TextMeshProUGUI>();
        texto.text = "";
        texto.fontSize = tamano;
        texto.alignment = alineacion;
        texto.color = Color.white;
        texto.raycastTarget = false;   // así el texto no le quita el clic al botón
        return texto;
    }

    // Ancla (y pivote) en un punto de la pantalla, desplazamiento desde ahí y tamaño.
    static void Colocar(RectTransform rect, Vector2 ancla, Vector2 posicion, Vector2 tamano)
    {
        rect.anchorMin = ancla;
        rect.anchorMax = ancla;
        rect.pivot = ancla;
        rect.anchoredPosition = posicion;
        rect.sizeDelta = tamano;
    }
}
