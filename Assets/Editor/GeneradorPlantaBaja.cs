using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramienta de editor: arma la planta baja de la FICCT colocando los prefabs modulares de 6 m.
// Está en la carpeta Editor, así que Unity no la incluye en la build del juego.
// Se usa una sola vez desde el menú FICCT > Generar planta baja y después se guarda la escena.
//
// Distribución (grilla de 6 m; las coordenadas son el centro de cada módulo):
//   z 12..18  Aula 3 | Aula 4 | Zona escalera
//   z  6..12  Pasillo (salida principal al oeste, salida de emergencia al este)
//   z  0.. 6  Aula 1 | Aula 2 | Laboratorio
//   Afuera: vereda al sur (z -6..0) que une la salida principal con el patio (x 36..54).
public static class GeneradorPlantaBaja
{
    const string rutaPrefabs = "Assets/Prefabs/";
    const float alturaPiso = -0.1f;   // el piso mide 0.2 de alto: su cara de arriba queda en y = 0
    const float alturaPared = 1.5f;   // la pared mide 3 de alto: va de y = 0 a y = 3
    const float alturaSenal = 2.4f;

    static GameObject prefabPiso;
    static GameObject prefabPared;
    static GameObject prefabPuerta;
    static GameObject prefabSenal;

    static Transform carpetaPisos;
    static Transform carpetaParedes;
    static Transform carpetaSenales;

    [MenuItem("FICCT/Generar planta baja")]
    static void Generar()
    {
        // Lo que se crea en modo Play se borra al detener el juego: solo se genera en modo edición.
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Planta baja",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        // Evita duplicar la planta si el menú se usa dos veces. Nunca borra nada.
        if (GameObject.Find("PlantaBaja") != null)
        {
            EditorUtility.DisplayDialog("Planta baja",
                "Ya existe un objeto PlantaBaja en la escena. No se generó nada.", "Aceptar");
            return;
        }

        if (!CargarPrefabs())
        {
            return;
        }

        GameObject raiz = new GameObject("PlantaBaja");
        Undo.RegisterCreatedObjectUndo(raiz, "Generar planta baja");
        carpetaPisos = CrearCarpeta("Pisos", raiz.transform);
        carpetaParedes = CrearCarpeta("Paredes", raiz.transform);
        carpetaSenales = CrearCarpeta("Senales", raiz.transform);

        GenerarPisos();
        GenerarParedesExteriores();
        GenerarParedesPasillo();
        GenerarTabiques();
        GenerarSenales();

        // Marca la escena como modificada para que Unity pida guardarla.
        EditorSceneManager.MarkSceneDirty(raiz.scene);
        Selection.activeGameObject = raiz;
        Debug.Log("Planta baja generada. Revisa la escena y guárdala (Ctrl+S).");
    }

    static bool CargarPrefabs()
    {
        prefabPiso = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefabs + "Piso_6x6.prefab");
        prefabPared = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefabs + "Pared_6m.prefab");
        prefabPuerta = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefabs + "Pared_Puerta_6m.prefab");
        prefabSenal = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefabs + "Marcador_Salida.prefab");

        if (prefabPiso == null || prefabPared == null || prefabPuerta == null || prefabSenal == null)
        {
            Debug.LogError("Falta algún prefab en " + rutaPrefabs + ". No se generó nada.");
            return false;
        }
        return true;
    }

    // ---------- Pisos ----------

    static void GenerarPisos()
    {
        // Edificio: 6 columnas x 3 filas.
        for (int columna = 0; columna < 6; columna++)
        {
            for (int fila = 0; fila < 3; fila++)
            {
                Piso("Piso_Edificio", 3 + columna * 6, 3 + fila * 6);
            }
        }

        // Explanada frente a la salida principal (oeste).
        for (int fila = 0; fila < 3; fila++)
        {
            Piso("Piso_Explanada", -3, -3 + fila * 6);
        }

        // Vereda al sur del edificio: conecta la salida principal con el patio.
        for (int columna = 0; columna < 6; columna++)
        {
            Piso("Piso_Vereda", 3 + columna * 6, -3);
        }

        // Patio (punto de encuentro) al este, frente a la salida de emergencia.
        for (int columna = 0; columna < 3; columna++)
        {
            for (int fila = 0; fila < 4; fila++)
            {
                Piso("Piso_Patio", 39 + columna * 6, -3 + fila * 6);
            }
        }
    }

    // ---------- Paredes ----------

    static void GenerarParedesExteriores()
    {
        // Fachadas sur (z 0) y norte (z 18), sin aberturas.
        for (int columna = 0; columna < 6; columna++)
        {
            Pared("Pared_FachadaSur", 3 + columna * 6, 0, false);
            Pared("Pared_FachadaNorte", 3 + columna * 6, 18, false);
        }

        // Lado oeste: Aula 1, salida principal (pasillo), Aula 3.
        Pared("Pared_Oeste_Aula1", 0, 3, true);
        Puerta("Puerta_SalidaPrincipal", 0, 9, true);
        Pared("Pared_Oeste_Aula3", 0, 15, true);

        // Lado este: Laboratorio, salida de emergencia (pasillo), zona de escalera.
        Pared("Pared_Este_Laboratorio", 36, 3, true);
        Puerta("Puerta_SalidaEmergencia", 36, 9, true);
        Pared("Pared_Este_Escalera", 36, 15, true);
    }

    static void GenerarParedesPasillo()
    {
        // Lado sur del pasillo (z 6): cada recinto tiene una pared maciza y una puerta.
        Pared("Pared_Aula1_Pasillo", 3, 6, false);
        Puerta("Puerta_Aula1", 9, 6, false);
        Puerta("Puerta_Aula2", 15, 6, false);
        Pared("Pared_Aula2_Pasillo", 21, 6, false);
        Puerta("Puerta_Laboratorio", 27, 6, false);
        Pared("Pared_Laboratorio_Pasillo", 33, 6, false);

        // Lado norte del pasillo (z 12).
        Pared("Pared_Aula3_Pasillo", 3, 12, false);
        Puerta("Puerta_Aula3", 9, 12, false);
        Puerta("Puerta_Aula4", 15, 12, false);
        Pared("Pared_Aula4_Pasillo", 21, 12, false);
        Puerta("Puerta_Escalera", 27, 12, false);
        Pared("Pared_Escalera_Pasillo", 33, 12, false);
    }

    static void GenerarTabiques()
    {
        // Paredes que separan los recintos entre sí (giradas para ir a lo largo de Z).
        Pared("Tabique_Aula1_Aula2", 12, 3, true);
        Pared("Tabique_Aula2_Laboratorio", 24, 3, true);
        Pared("Tabique_Aula3_Aula4", 12, 15, true);
        Pared("Tabique_Aula4_Escalera", 24, 15, true);
    }

    static void GenerarSenales()
    {
        // Carteles de salida del lado de adentro, sobre cada puerta de salida.
        Senal("Senal_SalidaPrincipal", 0.125f, 9);
        Senal("Senal_SalidaEmergencia", 35.875f, 9);
    }

    // ---------- Ayudantes ----------

    static Transform CrearCarpeta(string nombre, Transform padre)
    {
        Transform carpeta = new GameObject(nombre).transform;
        carpeta.SetParent(padre, false);
        return carpeta;
    }

    static void Piso(string nombre, float x, float z)
    {
        Colocar(prefabPiso, nombre, new Vector3(x, alturaPiso, z), false, carpetaPisos);
    }

    static void Pared(string nombre, float x, float z, bool girada)
    {
        Colocar(prefabPared, nombre, new Vector3(x, alturaPared, z), girada, carpetaParedes);
    }

    static void Puerta(string nombre, float x, float z, bool girada)
    {
        Colocar(prefabPuerta, nombre, new Vector3(x, alturaPared, z), girada, carpetaParedes);
    }

    static void Senal(string nombre, float x, float z)
    {
        Colocar(prefabSenal, nombre, new Vector3(x, alturaSenal, z), true, carpetaSenales);
    }

    // InstantiatePrefab (y no Instantiate) mantiene el enlace con el prefab:
    // si luego se cambia el prefab, todas las copias se actualizan.
    static void Colocar(GameObject prefab, string nombre, Vector3 posicion, bool girada, Transform padre)
    {
        GameObject objeto = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        objeto.name = nombre;
        objeto.transform.SetPositionAndRotation(posicion, Quaternion.Euler(0f, girada ? 90f : 0f, 0f));
    }
}
