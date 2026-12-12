using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// Herramienta de editor para la etapa 11 (ruta bloqueada).
// Se usa desde el menú FICCT > Generar ruta bloqueada y después se guarda la escena.
//
// Crea `RutaBloqueada_SalidaPrincipal` dentro de Emergencia, delante de la salida principal
// (lado del pasillo, x 0.2..1.8, z 7.5..10.5: la puerta mide 1 m y está en z 8.5..9.5):
// - NavMeshObstacle con Carve (apagado hasta el derrumbe) y BoxCollider sólido del mismo tamaño;
// - `Escombros`: bloques con el material de las paredes (ocultos hasta el derrumbe);
// - la señal Senal_SalidaPrincipal, que pasa a Bloqueada;
// - el texto TextoAlerta en el HUD (arriba al centro).
// Se puede usar más de una vez: no duplica nada.
public static class GeneradorRutaBloqueada
{
    const string nombre = "RutaBloqueada_SalidaPrincipal";
    const string rutaMaterial = "Assets/Materiales/Mat_Pared.mat";
    static readonly Vector3 centro = new Vector3(1f, 1.1f, 9f);
    static readonly Vector3 tamano = new Vector3(1.6f, 2.2f, 3f);

    // Bloques de escombros: posición local, escala y giro (en grados).
    static readonly Vector3[,] bloques =
    {
        { new Vector3(0f, -0.7f, 0f),     new Vector3(1.5f, 0.8f, 2.8f),  new Vector3(0f, 10f, 5f) },
        { new Vector3(0.1f, 0f, -0.6f),   new Vector3(1f, 0.7f, 1.2f),    new Vector3(15f, 30f, 0f) },
        { new Vector3(-0.2f, 0.1f, 0.7f), new Vector3(0.9f, 0.6f, 1f),    new Vector3(-10f, -20f, 8f) },
        { new Vector3(0.2f, 0.6f, 0.1f),  new Vector3(0.8f, 0.5f, 0.9f),  new Vector3(5f, 45f, -12f) },
        { new Vector3(0f, 0.9f, 0f),      new Vector3(0.25f, 0.25f, 3.2f), new Vector3(0f, 0f, 25f) },   // viga
    };

    [MenuItem("FICCT/Generar ruta bloqueada")]
    static void Generar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Ruta bloqueada",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        GameObject emergencia = GameObject.Find("Emergencia");
        GameObject hud = GameObject.Find("HUD");
        GameObject senal = GameObject.Find("Senal_SalidaPrincipal");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(rutaMaterial);
        if (emergencia == null || hud == null || material == null)
        {
            EditorUtility.DisplayDialog("Ruta bloqueada",
                "Falta Emergencia, el HUD o " + rutaMaterial + ". No se cambió nada.", "Aceptar");
            return;
        }
        if (emergencia.transform.Find(nombre) != null)
        {
            EditorUtility.DisplayDialog("Ruta bloqueada",
                "Ya existe " + nombre + " dentro de Emergencia. No se cambió nada.", "Aceptar");
            return;
        }

        GameObject raiz = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(raiz, "Generar ruta bloqueada");
        raiz.transform.SetParent(emergencia.transform, false);
        raiz.transform.position = centro;

        // Carve: el obstáculo recorta un hueco en el NavMesh (los agentes no pueden pasar por ahí).
        NavMeshObstacle obstaculo = raiz.AddComponent<NavMeshObstacle>();
        obstaculo.shape = NavMeshObstacleShape.Box;
        obstaculo.size = tamano;
        obstaculo.carving = true;
        obstaculo.enabled = false;

        BoxCollider caja = raiz.AddComponent<BoxCollider>();
        caja.size = tamano;
        caja.enabled = false;

        Transform escombros = new GameObject("Escombros").transform;
        escombros.SetParent(raiz.transform, false);
        for (int i = 0; i < bloques.GetLength(0); i++)
        {
            GameObject bloque = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bloque.name = "Bloque_" + (i + 1);
            bloque.transform.SetParent(escombros, false);
            bloque.transform.localPosition = bloques[i, 0];
            bloque.transform.localScale = bloques[i, 1];
            bloque.transform.localRotation = Quaternion.Euler(bloques[i, 2]);
            // El BoxCollider de la raíz ya bloquea el paso: los bloques no necesitan collider.
            Object.DestroyImmediate(bloque.GetComponent<Collider>());
            bloque.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
        escombros.gameObject.SetActive(false);

        RutaBloqueada ruta = raiz.AddComponent<RutaBloqueada>();
        TMP_Text texto = CrearTexto(hud.transform);

        // Campos privados [SerializeField]: se escriben con SerializedObject, como lo haría el Inspector.
        SerializedObject datos = new SerializedObject(ruta);
        datos.FindProperty("escombros").objectReferenceValue = escombros;
        datos.FindProperty("textoAlerta").objectReferenceValue = texto;
        SerializedProperty senales = datos.FindProperty("senales");
        SenalSalida componenteSenal = senal != null ? senal.GetComponent<SenalSalida>() : null;
        senales.arraySize = componenteSenal != null ? 1 : 0;
        if (componenteSenal != null)
        {
            senales.GetArrayElementAtIndex(0).objectReferenceValue = componenteSenal;
        }
        else
        {
            Debug.LogWarning("No se encontró Senal_SalidaPrincipal con SenalSalida: la señal no se pondrá en rojo.");
        }
        datos.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(emergencia.scene);
        Selection.activeGameObject = raiz;
        Debug.Log(nombre + " creado (obstáculo, escombros, señal y aviso). Guarda la escena (Ctrl+S).");
    }

    static TMP_Text CrearTexto(Transform hud)
    {
        Transform existente = hud.Find("TextoAlerta");
        if (existente != null)
        {
            return existente.GetComponent<TMP_Text>();
        }

        GameObject objeto = new GameObject("TextoAlerta", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(objeto, "Generar ruta bloqueada");
        objeto.layer = hud.gameObject.layer;
        objeto.transform.SetParent(hud, false);

        // Arriba al centro de la pantalla.
        RectTransform rect = (RectTransform)objeto.transform;
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -120f);
        rect.sizeDelta = new Vector2(1000f, 60f);

        TextMeshProUGUI texto = objeto.AddComponent<TextMeshProUGUI>();
        texto.text = "";
        texto.fontSize = 34f;
        texto.fontStyle = FontStyles.Bold;
        texto.alignment = TextAlignmentOptions.Center;
        texto.color = new Color(1f, 0.35f, 0.2f);
        texto.raycastTarget = false;
        return texto;
    }
}
