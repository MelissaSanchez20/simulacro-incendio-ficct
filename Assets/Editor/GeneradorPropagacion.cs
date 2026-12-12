using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramienta de editor para la etapa 9 (propagación de fuego y humo + daño por humo).
// Se usa desde el menú FICCT > Generar propagación y después se guarda la escena.
//
// 1. Crea `Propagacion` dentro de Emergencia con 4 fuegos nuevos (apagados) y arma las cadenas:
//      Fuego_1 (Aula 1) → Fuego_Aula1_B → Fuego_Pasillo
//      Fuego_2 (Laboratorio) → Fuego_Laboratorio_B → Fuego_Laboratorio_Piso2 (el fuego sube)
//    Ningún fuego nuevo queda delante de una puerta (su NavMeshObstacle la taparía).
// 2. Crea las zonas de humo: Piso_1..4 y Escalera. El humo sube:
//      Piso_1 → Escalera → Piso_2 → Piso_3 → Piso_4
// 3. Agrega DanoPorHumo al Jugador.
// Se puede usar más de una vez: no duplica nada.
public static class GeneradorPropagacion
{
    const string rutaPrefabFuego = "Assets/Prefabs/Fuego.prefab";
    const float alturaPiso = 3f;

    [MenuItem("FICCT/Generar propagación")]
    static void Generar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Propagación",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        GameObject emergencia = GameObject.Find("Emergencia");
        GameObject jugador = GameObject.Find("Jugador");
        GameObject prefabFuego = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefabFuego);
        Fuego fuego1 = BuscarFuego("Fuego_1");
        Fuego fuego2 = BuscarFuego("Fuego_2");
        if (emergencia == null || jugador == null || prefabFuego == null || fuego1 == null || fuego2 == null)
        {
            EditorUtility.DisplayDialog("Propagación",
                "Falta Emergencia, Jugador, Fuego_1, Fuego_2 o " + rutaPrefabFuego + ". No se cambió nada.",
                "Aceptar");
            return;
        }

        Transform raiz = ObtenerHijo(emergencia.transform, "Propagacion");

        // ---------- Fuegos ----------
        Transform fuegos = ObtenerHijo(raiz, "Fuegos");
        Fuego aula1B = CrearFuego(prefabFuego, fuegos, "Fuego_Aula1_B", new Vector3(7.5f, 0f, 4f));
        Fuego pasillo = CrearFuego(prefabFuego, fuegos, "Fuego_Pasillo", new Vector3(4f, 0f, 10.8f));
        Fuego labB = CrearFuego(prefabFuego, fuegos, "Fuego_Laboratorio_B", new Vector3(33f, 0f, 4.5f));
        Fuego labPiso2 = CrearFuego(prefabFuego, fuegos, "Fuego_Laboratorio_Piso2",
            new Vector3(30f, alturaPiso, 3f));

        PonerVecinos(fuego1, 20f, aula1B);
        PonerVecinos(aula1B, 25f, pasillo);
        PonerVecinos(fuego2, 20f, labB);
        PonerVecinos(labB, 30f, labPiso2);

        // ---------- Humo ----------
        // Cada piso: x 0..36, z 0..18, desde 0.2 m bajo su suelo hasta 0.2 m bajo el suelo del de arriba
        // (así un fuego apoyado en el suelo del piso 2, y = 3, queda solo dentro de la zona del piso 2).
        Transform zonas = ObtenerHijo(raiz, "ZonasHumo");
        ZonaHumo[] pisos = new ZonaHumo[4];
        for (int i = 0; i < 4; i++)
        {
            float base_ = i * alturaPiso;
            bool plantaBaja = i == 0;
            pisos[i] = CrearZona(zonas, "Humo_Piso_" + (i + 1), new Vector3(18f, base_ + 1.3f, 9f),
                new Vector3(36f, 3f, 18f), plantaBaja ? 1f : 0.7f, plantaBaja ? 45f : 60f);
        }
        // Escalera: x 24..36, z 12..18, de la planta baja al techo (y 12).
        ZonaHumo escalera = CrearZona(zonas, "Humo_Escalera", new Vector3(30f, 5.9f, 15f),
            new Vector3(12f, 12.2f, 6f), 0.8f, 30f);

        PonerVecinas(pisos[0], escalera);
        PonerVecinas(escalera, pisos[1]);
        PonerVecinas(pisos[1], pisos[2]);
        PonerVecinas(pisos[2], pisos[3]);

        // ---------- Jugador ----------
        DanoPorHumo dano = jugador.GetComponent<DanoPorHumo>();
        if (dano == null)
        {
            dano = Undo.AddComponent<DanoPorHumo>(jugador);
        }
        SerializedObject datosDano = new SerializedObject(dano);
        datosDano.FindProperty("salud").objectReferenceValue = jugador.GetComponent<SaludJugador>();
        datosDano.FindProperty("controlador").objectReferenceValue = jugador.GetComponent<ControladorPrimeraPersona>();
        datosDano.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(emergencia.scene);
        Selection.activeGameObject = raiz.gameObject;
        Debug.Log("Propagación lista: 4 fuegos nuevos con sus vecinos, 5 zonas de humo y DanoPorHumo en el Jugador. " +
            "Guarda la escena (Ctrl+S).");
    }

    static Fuego BuscarFuego(string nombre)
    {
        GameObject objeto = GameObject.Find(nombre);
        return objeto != null ? objeto.GetComponent<Fuego>() : null;
    }

    static Transform ObtenerHijo(Transform padre, string nombre)
    {
        Transform hijo = padre.Find(nombre);
        if (hijo == null)
        {
            hijo = new GameObject(nombre).transform;
            Undo.RegisterCreatedObjectUndo(hijo.gameObject, "Generar propagación");
            hijo.SetParent(padre, false);
        }
        return hijo;
    }

    static Fuego CrearFuego(GameObject prefab, Transform padre, string nombre, Vector3 posicion)
    {
        Transform existente = padre.Find(nombre);
        if (existente != null)
        {
            return existente.GetComponent<Fuego>();
        }
        // InstantiatePrefab mantiene el enlace con el prefab Fuego.
        GameObject objeto = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        objeto.name = nombre;
        objeto.transform.position = posicion;
        return objeto.GetComponent<Fuego>();
    }

    // Campos privados [SerializeField]: se escriben con SerializedObject, como lo haría el Inspector.
    static void PonerVecinos(Fuego fuego, float segundos, params Fuego[] vecinos)
    {
        SerializedObject datos = new SerializedObject(fuego);
        SerializedProperty lista = datos.FindProperty("vecinos");
        lista.arraySize = vecinos.Length;
        for (int i = 0; i < vecinos.Length; i++)
        {
            lista.GetArrayElementAtIndex(i).objectReferenceValue = vecinos[i];
        }
        datos.FindProperty("segundosParaPropagar").floatValue = segundos;
        datos.ApplyModifiedProperties();
    }

    static ZonaHumo CrearZona(Transform padre, string nombre, Vector3 centro, Vector3 tamano,
        float densidadMaxima, float segundosHastaLleno)
    {
        Transform existente = padre.Find(nombre);
        if (existente != null)
        {
            return existente.GetComponent<ZonaHumo>();
        }
        GameObject objeto = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(objeto, "Generar propagación");
        objeto.transform.SetParent(padre, false);
        objeto.transform.position = centro;
        ZonaHumo zona = objeto.AddComponent<ZonaHumo>();

        SerializedObject datos = new SerializedObject(zona);
        datos.FindProperty("tamano").vector3Value = tamano;
        datos.FindProperty("densidadMaxima").floatValue = densidadMaxima;
        datos.FindProperty("segundosHastaLleno").floatValue = segundosHastaLleno;
        datos.ApplyModifiedProperties();
        return zona;
    }

    static void PonerVecinas(ZonaHumo zona, params ZonaHumo[] vecinas)
    {
        SerializedObject datos = new SerializedObject(zona);
        SerializedProperty lista = datos.FindProperty("vecinas");
        lista.arraySize = vecinas.Length;
        for (int i = 0; i < vecinas.Length; i++)
        {
            lista.GetArrayElementAtIndex(i).objectReferenceValue = vecinas[i];
        }
        datos.ApplyModifiedProperties();
    }
}
