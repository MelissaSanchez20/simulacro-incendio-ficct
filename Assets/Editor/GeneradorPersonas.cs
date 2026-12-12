using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;

// Herramienta de editor: puebla el edificio con personas y les arma la rutina previa.
// Se usa desde el menú FICCT > Generar personas y después se guarda la escena.
//
// 1. Crea `SalidasEvacuacion` con un punto afuera de cada salida (principal al oeste, emergencia al este).
// 2. Crea `PersonasEdificio` con 20 personas nuevas repartidas en los 4 pisos (24 con las 4 que ya había).
//    Hay dos tipos de rutina:
//    - En clase: se mueve entre 3 puntos de su aula (o laboratorio) y se queda un buen rato en cada uno.
//    - Caminante: va por el pasillo, entra a un aula, vuelve al pasillo y entra a otra (en orden).
// 3. A TODAS las personas de la escena (también a las 4 viejas) les asigna punto de encuentro y salidas,
//    y les arma la rutina si no tienen una (según el aula o el pasillo donde están).
// 4. Quita del evento de GestorEmergencia las filas "Evacuar": ahora el gestor avisa a cada persona solo.
// Se puede usar más de una vez: no duplica personas, salidas ni rutinas.
public static class GeneradorPersonas
{
    const string rutaPrefab = "Assets/Prefabs/Persona.prefab";
    const float alturaPiso = 3f;
    const float margenPared = 1.2f;       // los puntos quedan lejos de las paredes
    const float distanciaFuego = 1.8f;    // ni cerca de un fuego (su NavMeshObstacle corta el NavMesh)

    // Recintos: centro (x, z) en la grilla de 6 m. El centro de la zona de escalera no se usa.
    static readonly Vector2[] centrosRecintos =
    {
        new Vector2(6, 3), new Vector2(18, 3), new Vector2(30, 3),   // Aula 1 | Aula 2 | Laboratorio
        new Vector2(6, 15), new Vector2(18, 15),                     // Aula 3 | Aula 4
    };
    static readonly string[] nombresRecintos = { "Aula1", "Aula2", "Laboratorio", "Aula3", "Aula4" };
    const int aula1 = 0, aula2 = 1, laboratorio = 2, aula3 = 3, aula4 = 4;

    // Pasillo: x 0..36, z 6..12.
    const float pasilloMinX = 2f, pasilloMaxX = 34f, pasilloMinZ = 7.5f, pasilloMaxZ = 10.5f;

    // Puntos afuera de cada salida, sobre la explanada (oeste) y el patio (este).
    static readonly Vector3 posicionSalidaPrincipal = new Vector3(-2f, 0f, 9f);
    static readonly Vector3 posicionSalidaEmergencia = new Vector3(38f, 0f, 9f);

    // Personas nuevas por piso: (recinto, en clase) o (-1, caminante).
    // Piso 1 ya tiene 4 personas en el Aula 1.
    static readonly int[][] personasPorPiso =
    {
        new[] { aula4, -1 },                                   // piso 1:  2 nuevas (+4 viejas)
        new[] { aula2, aula2, laboratorio, aula3, -1, -1 },    // piso 2:  6
        new[] { aula1, aula1, aula4, laboratorio, -1, -1 },    // piso 3:  6
        new[] { aula3, aula3, aula2, laboratorio, -1, -1 },    // piso 4:  6
    };

    // Siempre la misma semilla: si se vuelve a generar, las personas quedan en los mismos lugares.
    static System.Random azar;
    static List<Vector3> posicionesFuego;

    [MenuItem("FICCT/Generar personas")]
    static void Generar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Personas",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
        GameObject puntoEncuentro = GameObject.Find("PuntoEncuentro");
        GestorEmergencia gestor = Object.FindAnyObjectByType<GestorEmergencia>();
        if (prefab == null || puntoEncuentro == null || gestor == null)
        {
            EditorUtility.DisplayDialog("Personas",
                "Falta " + rutaPrefab + ", el objeto PuntoEncuentro o GestorEmergencia. No se cambió nada.",
                "Aceptar");
            return;
        }

        azar = new System.Random(2026);
        posicionesFuego = new List<Vector3>();
        foreach (Fuego fuego in Object.FindObjectsByType<Fuego>())
        {
            posicionesFuego.Add(fuego.transform.position);
        }

        Transform[] salidas = CrearSalidas();

        int creadas = 0;
        if (GameObject.Find("PersonasEdificio") == null)
        {
            creadas = CrearPersonas(prefab);
        }

        int configuradas = 0;
        foreach (PersonaEvacuando persona in Object.FindObjectsByType<PersonaEvacuando>())
        {
            if (Configurar(persona, puntoEncuentro.transform, salidas))
            {
                configuradas++;
            }
        }

        int filasQuitadas = QuitarFilasEvacuar(gestor);

        EditorSceneManager.MarkSceneDirty(gestor.gameObject.scene);

        int total = Object.FindObjectsByType<PersonaEvacuando>().Length;
        Debug.Log("Personas: " + creadas + " nuevas, " + total + " en total, " + configuradas +
            " con rutina nueva. Filas Evacuar quitadas del evento: " + filasQuitadas + ". Guarda la escena (Ctrl+S).");
    }

    // ---------- Salidas ----------

    static Transform[] CrearSalidas()
    {
        GameObject raiz = GameObject.Find("SalidasEvacuacion");
        if (raiz == null)
        {
            raiz = new GameObject("SalidasEvacuacion");
            Undo.RegisterCreatedObjectUndo(raiz, "Generar personas");
        }

        return new[]
        {
            ObtenerHijo(raiz.transform, "Salida_Principal", posicionSalidaPrincipal),
            ObtenerHijo(raiz.transform, "Salida_Emergencia", posicionSalidaEmergencia),
        };
    }

    static Transform ObtenerHijo(Transform padre, string nombre, Vector3 posicion)
    {
        Transform hijo = padre.Find(nombre);
        if (hijo == null)
        {
            hijo = new GameObject(nombre).transform;
            hijo.SetParent(padre, false);
            hijo.position = posicion;
            Undo.RegisterCreatedObjectUndo(hijo.gameObject, "Generar personas");
        }
        return hijo;
    }

    // ---------- Personas nuevas ----------

    static int CrearPersonas(GameObject prefab)
    {
        GameObject raiz = new GameObject("PersonasEdificio");
        Undo.RegisterCreatedObjectUndo(raiz, "Generar personas");

        int creadas = 0;
        for (int indicePiso = 0; indicePiso < personasPorPiso.Length; indicePiso++)
        {
            int numeroPiso = indicePiso + 1;
            float y = indicePiso * alturaPiso;
            Transform piso = new GameObject("Piso_" + numeroPiso).transform;
            piso.SetParent(raiz.transform, false);

            int numero = 1;
            foreach (int recinto in personasPorPiso[indicePiso])
            {
                Vector3[] rutina = recinto >= 0 ? RutinaEnClase(recinto, y) : RutinaCaminante(y);
                string tipo = recinto >= 0 ? nombresRecintos[recinto] : "Pasillo";

                // InstantiatePrefab mantiene el enlace con el prefab Persona.
                GameObject persona = (GameObject)PrefabUtility.InstantiatePrefab(prefab, piso);
                persona.name = "Persona_P" + numeroPiso + "_" + numero + "_" + tipo;
                persona.transform.position = rutina[0];
                numero++;
                creadas++;
            }
        }
        return creadas;
    }

    // ---------- Configuración de cada persona ----------

    // Devuelve true si le armó una rutina nueva.
    static bool Configurar(PersonaEvacuando persona, Transform puntoEncuentro, Transform[] salidas)
    {
        // SerializedObject permite escribir los campos privados [SerializeField], como el Inspector.
        SerializedObject datos = new SerializedObject(persona);
        datos.FindProperty("puntoEncuentro").objectReferenceValue = puntoEncuentro;

        SerializedProperty listaSalidas = datos.FindProperty("salidas");
        listaSalidas.arraySize = salidas.Length;
        for (int i = 0; i < salidas.Length; i++)
        {
            listaSalidas.GetArrayElementAtIndex(i).objectReferenceValue = salidas[i];
        }

        bool rutinaNueva = false;
        SerializedProperty puntos = datos.FindProperty("puntosRutina");
        if (puntos.arraySize == 0)
        {
            Vector3 posicion = persona.transform.position;
            float y = Mathf.Round(posicion.y / alturaPiso) * alturaPiso;
            int recinto = RecintoEn(posicion);
            Vector3[] rutina = recinto >= 0 ? RutinaEnClase(recinto, y) : RutinaCaminante(y);

            puntos.arraySize = rutina.Length;
            for (int i = 0; i < rutina.Length; i++)
            {
                puntos.GetArrayElementAtIndex(i).vector3Value = rutina[i];
            }

            // En clase: se queda bastante en cada punto y los elige al azar.
            // Caminante: recorre los puntos en orden y se detiene poco.
            bool enClase = recinto >= 0;
            datos.FindProperty("rutinaAlAzar").boolValue = enClase;
            datos.FindProperty("esperaMinima").floatValue = enClase ? 4f : 1f;
            datos.FindProperty("esperaMaxima").floatValue = enClase ? 10f : 3f;
            rutinaNueva = true;
        }

        datos.ApplyModifiedProperties();
        return rutinaNueva;
    }

    // Recinto que contiene esa posición, o -1 si está en el pasillo (o en otro lado).
    static int RecintoEn(Vector3 posicion)
    {
        for (int i = 0; i < centrosRecintos.Length; i++)
        {
            Vector2 centro = centrosRecintos[i];
            if (Mathf.Abs(posicion.x - centro.x) <= 3f && Mathf.Abs(posicion.z - centro.y) <= 3f)
            {
                return i;
            }
        }
        return -1;
    }

    // ---------- Rutinas ----------

    static Vector3[] RutinaEnClase(int recinto, float y)
    {
        return new[] { PuntoEnRecinto(recinto, y), PuntoEnRecinto(recinto, y), PuntoEnRecinto(recinto, y) };
    }

    // Pasillo → un aula → pasillo → otra aula (dos recintos distintos del mismo piso).
    static Vector3[] RutinaCaminante(float y)
    {
        int primero = azar.Next(centrosRecintos.Length);
        int segundo = (primero + 1 + azar.Next(centrosRecintos.Length - 1)) % centrosRecintos.Length;
        return new[]
        {
            PuntoEnPasillo(y), PuntoEnRecinto(primero, y),
            PuntoEnPasillo(y), PuntoEnRecinto(segundo, y),
        };
    }

    static Vector3 PuntoEnRecinto(int recinto, float y)
    {
        Vector2 centro = centrosRecintos[recinto];
        float mitad = 3f - margenPared;
        return PuntoLejosDelFuego(centro.x - mitad, centro.x + mitad, centro.y - mitad, centro.y + mitad, y);
    }

    static Vector3 PuntoEnPasillo(float y)
    {
        return PuntoLejosDelFuego(pasilloMinX, pasilloMaxX, pasilloMinZ, pasilloMaxZ, y);
    }

    // Prueba varias veces un punto al azar dentro del rectángulo hasta que quede lejos de los fuegos.
    static Vector3 PuntoLejosDelFuego(float minX, float maxX, float minZ, float maxZ, float y)
    {
        Vector3 punto = Vector3.zero;
        for (int intento = 0; intento < 20; intento++)
        {
            punto = new Vector3(Rango(minX, maxX), y, Rango(minZ, maxZ));
            if (LejosDelFuego(punto))
            {
                break;
            }
        }
        // Redondeado a 0.1 para que se lea fácil en el Inspector.
        return new Vector3(Mathf.Round(punto.x * 10f) / 10f, y, Mathf.Round(punto.z * 10f) / 10f);
    }

    static bool LejosDelFuego(Vector3 punto)
    {
        foreach (Vector3 fuego in posicionesFuego)
        {
            bool mismoPiso = Mathf.Abs(fuego.y - punto.y) < 1.5f;
            Vector2 distancia = new Vector2(fuego.x - punto.x, fuego.z - punto.z);
            if (mismoPiso && distancia.magnitude < distanciaFuego)
            {
                return false;
            }
        }
        return true;
    }

    static float Rango(float minimo, float maximo)
    {
        return minimo + (float)azar.NextDouble() * (maximo - minimo);
    }

    // ---------- Evento ----------

    // Las 4 personas viejas tenían una fila "Evacuar" en el evento. Ya no hacen falta:
    // el gestor llama a Evacuar en cada persona registrada.
    static int QuitarFilasEvacuar(GestorEmergencia gestor)
    {
        FieldInfo campo = typeof(GestorEmergencia).GetField("alIniciarEmergencia",
            BindingFlags.NonPublic | BindingFlags.Instance);
        UnityEvent evento = (UnityEvent)campo.GetValue(gestor);

        Undo.RecordObject(gestor, "Generar personas");
        int quitadas = 0;
        // De atrás hacia adelante: borrar una fila no cambia el índice de las que faltan revisar.
        for (int i = evento.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            if (evento.GetPersistentTarget(i) is PersonaEvacuando)
            {
                UnityEventTools.RemovePersistentListener(evento, i);
                quitadas++;
            }
        }
        EditorUtility.SetDirty(gestor);
        return quitadas;
    }
}
