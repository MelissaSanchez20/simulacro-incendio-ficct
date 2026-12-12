using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramienta de editor para la etapa 8 (misiones).
// Se usa desde el menú FICCT > Generar misiones y después se guarda la escena.
//
// 1. Marca como heridas a 3 personas de los pisos 3 y 4 (con la desorientada del piso 2
//    hay 4 personas para ayudar; la misión pide rescatar 3).
// 2. Crea el objeto `Misiones` dentro de Emergencia, con GestorMisiones y sus dos misiones extra:
//    - PulsadorAlarma: en el pasillo de la planta baja, en la pared norte (cerca de la escalera).
//    - Zona_RevisarAula4_Piso4: trigger que cubre el Aula 4 del piso 4.
// 3. Crea en el HUD el texto TextoMisiones (arriba a la derecha) y se lo asigna al gestor.
// Se puede usar más de una vez: no duplica nada.
public static class GeneradorMisiones
{
    const string rutaPrefabPulsador = "Assets/Prefabs/Marcador_Alarma.prefab";
    static readonly string[] personasHeridas =
    {
        "Persona_P3_3_Aula4", "Persona_P4_3_Aula2", "Persona_P4_4_Laboratorio",
    };

    // Pared maciza Aula4/pasillo: centro x 21, z 12, espesor 0.2. El pulsador (0.05 de espesor)
    // va del lado del pasillo: 12 - 0.1 - 0.025 = 11.875.
    static readonly Vector3 posicionPulsador = new Vector3(21f, 1.4f, 11.875f);

    // Aula 4 del piso 4: centro (18, 15), el piso 4 empieza en y = 9.
    static readonly Vector3 centroZonaAula = new Vector3(18f, 10.25f, 15f);
    static readonly Vector3 tamanoZonaAula = new Vector3(5.6f, 2.5f, 5.6f);

    [MenuItem("FICCT/Generar misiones")]
    static void Generar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Misiones",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        GameObject emergencia = GameObject.Find("Emergencia");
        GameObject hud = GameObject.Find("HUD");
        GameObject prefabPulsador = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefabPulsador);
        if (emergencia == null || hud == null || prefabPulsador == null)
        {
            EditorUtility.DisplayDialog("Misiones",
                "Falta el objeto Emergencia, el HUD o " + rutaPrefabPulsador + ". No se cambió nada.", "Aceptar");
            return;
        }

        int heridas = MarcarHeridas();

        // Objeto raíz de las misiones, con el gestor.
        Transform misiones = emergencia.transform.Find("Misiones");
        if (misiones == null)
        {
            misiones = new GameObject("Misiones").transform;
            Undo.RegisterCreatedObjectUndo(misiones.gameObject, "Generar misiones");
            misiones.SetParent(emergencia.transform, false);
        }
        GestorMisiones gestor = misiones.GetComponent<GestorMisiones>();
        if (gestor == null)
        {
            gestor = Undo.AddComponent<GestorMisiones>(misiones.gameObject);
        }

        CrearPulsador(misiones, prefabPulsador);
        CrearZonaAula(misiones);
        TMP_Text texto = CrearTexto(hud.transform);
        ConfigurarGestor(gestor, texto);

        EditorSceneManager.MarkSceneDirty(emergencia.scene);
        Selection.activeGameObject = misiones.gameObject;
        Debug.Log("Misiones listas: " + heridas + " persona(s) herida(s), pulsador, zona del Aula 4 (piso 4) " +
            "y TextoMisiones. Guarda la escena (Ctrl+S).");
    }

    static int MarcarHeridas()
    {
        int marcadas = 0;
        foreach (string nombre in personasHeridas)
        {
            GameObject objeto = GameObject.Find(nombre);
            PersonaEvacuando persona = objeto != null ? objeto.GetComponent<PersonaEvacuando>() : null;
            if (persona == null)
            {
                Debug.LogWarning("No se encontró " + nombre + ": no se marcó como herida.");
                continue;
            }
            // Campo privado [SerializeField]: se escribe con SerializedObject, como lo haría el Inspector.
            SerializedObject datos = new SerializedObject(persona);
            datos.FindProperty("herida").boolValue = true;
            datos.ApplyModifiedProperties();
            marcadas++;
        }
        return marcadas;
    }

    static void CrearPulsador(Transform padre, GameObject prefab)
    {
        if (padre.Find("PulsadorAlarma") != null)
        {
            return;
        }
        // InstantiatePrefab mantiene el enlace con el prefab Marcador_Alarma.
        GameObject pulsador = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        pulsador.name = "PulsadorAlarma";
        // Sin girar: la caja es delgada en Z, igual que la pared del pasillo.
        pulsador.transform.SetPositionAndRotation(posicionPulsador, Quaternion.identity);
        pulsador.AddComponent<PulsadorAlarma>();
    }

    static void CrearZonaAula(Transform padre)
    {
        if (padre.Find("Zona_RevisarAula4_Piso4") != null)
        {
            return;
        }
        GameObject zona = new GameObject("Zona_RevisarAula4_Piso4");
        Undo.RegisterCreatedObjectUndo(zona, "Generar misiones");
        zona.transform.SetParent(padre, false);
        zona.transform.position = centroZonaAula;

        BoxCollider caja = zona.AddComponent<BoxCollider>();
        caja.isTrigger = true;   // no choca: solo avisa cuando alguien entra
        caja.size = tamanoZonaAula;
        zona.AddComponent<RevisarAula>();
    }

    static TMP_Text CrearTexto(Transform hud)
    {
        Transform existente = hud.Find("TextoMisiones");
        if (existente != null)
        {
            return existente.GetComponent<TMP_Text>();
        }

        GameObject objeto = new GameObject("TextoMisiones", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(objeto, "Generar misiones");
        objeto.layer = hud.gameObject.layer;
        objeto.transform.SetParent(hud, false);

        // Anclado arriba a la derecha de la pantalla.
        RectTransform rect = (RectTransform)objeto.transform;
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-20f, -20f);
        rect.sizeDelta = new Vector2(640f, 220f);

        TextMeshProUGUI texto = objeto.AddComponent<TextMeshProUGUI>();
        texto.text = "";
        texto.fontSize = 22f;
        texto.alignment = TextAlignmentOptions.TopLeft;
        texto.color = Color.white;
        texto.raycastTarget = false;
        return texto;
    }

    static void ConfigurarGestor(GestorMisiones gestor, TMP_Text texto)
    {
        SerializedObject datos = new SerializedObject(gestor);
        datos.FindProperty("textoMisiones").objectReferenceValue = texto;

        // Solo se cargan las misiones si la lista está vacía: no pisa cambios hechos a mano en el Inspector.
        SerializedProperty lista = datos.FindProperty("misionesExtra");
        if (lista.arraySize == 0)
        {
            lista.arraySize = 2;
            EscribirMision(lista.GetArrayElementAtIndex(0), "pulsador",
                "Activar el pulsador de alarma (planta baja, pasillo junto a la escalera)");
            EscribirMision(lista.GetArrayElementAtIndex(1), "revisar_aula",
                "Revisar que el Aula 4 del piso 4 quede vacía");
        }
        datos.ApplyModifiedProperties();
    }

    static void EscribirMision(SerializedProperty mision, string id, string descripcion)
    {
        mision.FindPropertyRelative("id").stringValue = id;
        mision.FindPropertyRelative("descripcion").stringValue = descripcion;
    }
}
