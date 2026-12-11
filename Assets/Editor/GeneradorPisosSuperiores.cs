using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramienta de editor: agrega los pisos 2, 3 y 4, la escalera y el techo sobre la planta baja.
// Se usa una sola vez desde el menú FICCT > Generar pisos superiores y después se guarda la escena.
//
// Cada piso mide 3 m (lo mismo que las paredes): el piso N empieza en y = 3 * (N - 1).
// Los pisos de arriba repiten la distribución de la planta baja (aulas, laboratorio, pasillo),
// pero sin salidas a la calle: para evacuar hay que bajar por la escalera.
//
// Escalera (zona norte, x 24..36, z 12..18), vista desde arriba:
//   z 18 ┌───────────────────────────────┐  fachada norte
//        │ B │  tramo: 12 escalones  ──► │ C │   B = descanso oeste (se sube desde aquí)
//   z 16 ├───┴═══════ baranda ══════════┴───┤   C = descanso este (aquí se llega)
//        │   zona libre hacia el pasillo     │
//   z 12 └──── puerta al pasillo (x 27) ─────┘
//        x 24  28                         34  36
// Los tramos de todos los pisos van uno encima del otro: entre un tramo y el de arriba quedan
// 2.75 m libres, así que se puede pasar de pie. Las losas de los pisos de arriba tienen un hueco
// sobre el carril de la escalera (x 28..34, z 16..18).
public static class GeneradorPisosSuperiores
{
    const string rutaPrefabs = "Assets/Prefabs/";
    const float alturaPiso = 3f;
    const int cantidadPisos = 4;          // contando la planta baja

    // Escalera
    const int escalonesPorTramo = 12;
    const float altoEscalon = 0.25f;      // 12 x 0.25 = 3 m, un piso completo
    const float fondoEscalon = 0.5f;      // 12 x 0.5 = 6 m de largo (pendiente de unos 27°)
    const float inicioTramoX = 28f;
    const float finTramoX = 34f;
    const float centroCarrilZ = 17f;
    const float anchoCarril = 1.8f;       // deja 0.1 m libres contra la fachada y contra la baranda

    static GameObject prefabPiso;
    static GameObject prefabPared;
    static GameObject prefabPuerta;
    static Material materialPiso;
    static Material materialPared;

    [MenuItem("FICCT/Generar pisos superiores")]
    static void Generar()
    {
        // Lo que se crea en modo Play se borra al detener el juego: solo se genera en modo edición.
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Pisos superiores",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        if (GameObject.Find("PlantaBaja") == null)
        {
            EditorUtility.DisplayDialog("Pisos superiores",
                "Primero hay que generar la planta baja (FICCT > Generar planta baja).", "Aceptar");
            return;
        }

        // Evita duplicar los pisos si el menú se usa dos veces. Nunca borra nada.
        if (GameObject.Find("PisosSuperiores") != null)
        {
            EditorUtility.DisplayDialog("Pisos superiores",
                "Ya existe un objeto PisosSuperiores en la escena. No se generó nada.", "Aceptar");
            return;
        }

        if (!CargarRecursos())
        {
            return;
        }

        GameObject raiz = new GameObject("PisosSuperiores");
        Undo.RegisterCreatedObjectUndo(raiz, "Generar pisos superiores");

        // Pisos 2, 3 y 4.
        for (int numero = 2; numero <= cantidadPisos; numero++)
        {
            GenerarPiso(numero, raiz.transform);
        }

        GenerarEscalera(raiz.transform);
        GenerarTecho(raiz.transform);

        // Marca la escena como modificada para que Unity pida guardarla.
        EditorSceneManager.MarkSceneDirty(raiz.scene);
        Selection.activeGameObject = raiz;
        Debug.Log("Pisos superiores generados. Revisa la escena, haz Bake en Navegacion y guarda (Ctrl+S).");
    }

    static bool CargarRecursos()
    {
        prefabPiso = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefabs + "Piso_6x6.prefab");
        prefabPared = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefabs + "Pared_6m.prefab");
        prefabPuerta = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefabs + "Pared_Puerta_6m.prefab");

        if (prefabPiso == null || prefabPared == null || prefabPuerta == null)
        {
            Debug.LogError("Falta algún prefab en " + rutaPrefabs + ". No se generó nada.");
            return false;
        }

        // Los escalones, losas con hueco y barandas son cubos: les ponemos los mismos materiales
        // que usan los prefabs para que todo el edificio se vea igual.
        materialPiso = prefabPiso.GetComponentInChildren<MeshRenderer>().sharedMaterial;
        materialPared = prefabPared.GetComponentInChildren<MeshRenderer>().sharedMaterial;
        return true;
    }

    // ---------- Un piso completo ----------

    static void GenerarPiso(int numero, Transform raiz)
    {
        float baseY = (numero - 1) * alturaPiso;
        Transform piso = CrearCarpeta("Piso_" + numero, raiz);
        Transform losas = CrearCarpeta("Losas", piso);
        Transform paredes = CrearCarpeta("Paredes", piso);

        GenerarLosa(baseY, losas);
        GenerarParedes(baseY, paredes);
    }

    static void GenerarLosa(float baseY, Transform padre)
    {
        // Las 4 primeras columnas (x 0..24) y la fila sur y el pasillo de las 2 últimas son losas enteras.
        for (int columna = 0; columna < 6; columna++)
        {
            for (int fila = 0; fila < 3; fila++)
            {
                bool esZonaEscalera = columna >= 4 && fila == 2;
                if (!esZonaEscalera)
                {
                    Piso("Losa", 3 + columna * 6, 3 + fila * 6, baseY, padre);
                }
            }
        }

        // Zona de la escalera (x 24..36, z 12..18) con el hueco del carril (x 28..34, z 16..18).
        float y = baseY - 0.1f;
        Cubo("Losa_Escalera_Sur", new Vector3(30f, y, 14f), new Vector3(12f, 0.2f, 4f), materialPiso, padre);
        Cubo("Losa_Descanso_Oeste", new Vector3(26f, y, 17f), new Vector3(4f, 0.2f, 2f), materialPiso, padre);
        Cubo("Losa_Descanso_Este", new Vector3(35f, y, 17f), new Vector3(2f, 0.2f, 2f), materialPiso, padre);
    }

    static void GenerarParedes(float baseY, Transform padre)
    {
        // Fachadas sur (z 0) y norte (z 18).
        for (int columna = 0; columna < 6; columna++)
        {
            Pared("Pared_FachadaSur", 3 + columna * 6, 0, false, baseY, padre);
            Pared("Pared_FachadaNorte", 3 + columna * 6, 18, false, baseY, padre);
        }

        // Lados oeste y este: macizos, en los pisos de arriba no hay salidas a la calle.
        for (int fila = 0; fila < 3; fila++)
        {
            Pared("Pared_Oeste", 0, 3 + fila * 6, true, baseY, padre);
            Pared("Pared_Este", 36, 3 + fila * 6, true, baseY, padre);
        }

        // Lado sur del pasillo (z 6), igual que en la planta baja.
        Pared("Pared_Aula_Pasillo", 3, 6, false, baseY, padre);
        Puerta("Puerta_Aula", 9, 6, false, baseY, padre);
        Puerta("Puerta_Aula", 15, 6, false, baseY, padre);
        Pared("Pared_Aula_Pasillo", 21, 6, false, baseY, padre);
        Puerta("Puerta_Laboratorio", 27, 6, false, baseY, padre);
        Pared("Pared_Laboratorio_Pasillo", 33, 6, false, baseY, padre);

        // Lado norte del pasillo (z 12).
        Pared("Pared_Aula_Pasillo", 3, 12, false, baseY, padre);
        Puerta("Puerta_Aula", 9, 12, false, baseY, padre);
        Puerta("Puerta_Aula", 15, 12, false, baseY, padre);
        Pared("Pared_Aula_Pasillo", 21, 12, false, baseY, padre);
        Puerta("Puerta_Escalera", 27, 12, false, baseY, padre);
        Pared("Pared_Escalera_Pasillo", 33, 12, false, baseY, padre);

        // Tabiques entre recintos.
        Pared("Tabique", 12, 3, true, baseY, padre);
        Pared("Tabique", 24, 3, true, baseY, padre);
        Pared("Tabique", 12, 15, true, baseY, padre);
        Pared("Tabique", 24, 15, true, baseY, padre);
    }

    // ---------- Escalera ----------

    static void GenerarEscalera(Transform raiz)
    {
        Transform escalera = CrearCarpeta("Escalera", raiz);

        // Un tramo por cada piso, menos el último (desde el piso 4 no se sube más).
        for (int tramo = 1; tramo < cantidadPisos; tramo++)
        {
            float baseY = (tramo - 1) * alturaPiso;
            Transform carpetaTramo = CrearCarpeta("Tramo_" + tramo + "_a_" + (tramo + 1), escalera);

            for (int i = 0; i < escalonesPorTramo; i++)
            {
                // Cada escalón es una placa delgada (no un bloque macizo hasta el suelo):
                // así queda espacio libre por debajo para el tramo del piso de abajo.
                float x = inicioTramoX + fondoEscalon * (i + 0.5f);
                float y = baseY + altoEscalon * (i + 0.5f);
                Cubo("Escalon_" + (i + 1), new Vector3(x, y, centroCarrilZ),
                    new Vector3(fondoEscalon, altoEscalon, anchoCarril), materialPiso, carpetaTramo);
            }
        }

        // Baranda: pared que separa el carril de la escalera del resto de la zona, en todos los pisos.
        // Evita caerse por el hueco de las losas.
        float altoTotal = cantidadPisos * alturaPiso;
        Cubo("Baranda_Escalera", new Vector3((inicioTramoX + finTramoX) / 2f, altoTotal / 2f, 16f),
            new Vector3(finTramoX - inicioTramoX, altoTotal, 0.2f), materialPared, escalera);

        // En el último piso no hay tramo hacia arriba: se tapa el borde oeste del hueco.
        float baseUltimo = (cantidadPisos - 1) * alturaPiso;
        Cubo("Baranda_UltimoPiso", new Vector3(inicioTramoX, baseUltimo + alturaPiso / 2f, centroCarrilZ),
            new Vector3(0.2f, alturaPiso, 2f), materialPared, escalera);
    }

    static void GenerarTecho(Transform raiz)
    {
        Transform techo = CrearCarpeta("Techo", raiz);
        float baseY = cantidadPisos * alturaPiso;

        for (int columna = 0; columna < 6; columna++)
        {
            for (int fila = 0; fila < 3; fila++)
            {
                Piso("Techo", 3 + columna * 6, 3 + fila * 6, baseY, techo);
            }
        }
    }

    // ---------- Ayudantes ----------

    static Transform CrearCarpeta(string nombre, Transform padre)
    {
        Transform carpeta = new GameObject(nombre).transform;
        carpeta.SetParent(padre, false);
        return carpeta;
    }

    // El piso mide 0.2 de alto: con su centro 0.1 por debajo, su cara de arriba queda justo en baseY.
    static void Piso(string nombre, float x, float z, float baseY, Transform padre)
    {
        Colocar(prefabPiso, nombre, new Vector3(x, baseY - 0.1f, z), false, padre);
    }

    // La pared mide 3 de alto: con su centro a 1.5 va de baseY a baseY + 3.
    static void Pared(string nombre, float x, float z, bool girada, float baseY, Transform padre)
    {
        Colocar(prefabPared, nombre, new Vector3(x, baseY + 1.5f, z), girada, padre);
    }

    static void Puerta(string nombre, float x, float z, bool girada, float baseY, Transform padre)
    {
        Colocar(prefabPuerta, nombre, new Vector3(x, baseY + 1.5f, z), girada, padre);
    }

    // InstantiatePrefab (y no Instantiate) mantiene el enlace con el prefab.
    static void Colocar(GameObject prefab, string nombre, Vector3 posicion, bool girada, Transform padre)
    {
        GameObject objeto = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        objeto.name = nombre;
        objeto.transform.SetPositionAndRotation(posicion, Quaternion.Euler(0f, girada ? 90f : 0f, 0f));
    }

    // Cubo con BoxCollider (lo trae CreatePrimitive): sirve para escalones, losas y barandas.
    static void Cubo(string nombre, Vector3 centro, Vector3 tamano, Material material, Transform padre)
    {
        GameObject cubo = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cubo.name = nombre;
        cubo.transform.SetParent(padre, false);
        cubo.transform.position = centro;
        cubo.transform.localScale = tamano;
        cubo.GetComponent<MeshRenderer>().sharedMaterial = material;
    }
}
