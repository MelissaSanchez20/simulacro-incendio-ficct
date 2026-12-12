using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;

// Herramienta de editor: prepara las señales de salida con el material del Shader Graph.
// Se usa desde el menú FICCT > Generar señales y después se guarda la escena.
//
// 0. Si no existe, crea el material Mat_SenalSalida con el Shader Graph SG_SenalSalida.
// 1. Al prefab Marcador_Salida le pone el material Mat_SenalSalida y el componente SenalSalida
//    (las 2 señales de la planta baja son copias del prefab: se actualizan solas).
// 2. Crea el objeto `SenalesEdificio` con señales nuevas en los 4 pisos:
//    - dentro de cada aula y del laboratorio, sobre la puerta (hay que salir al pasillo);
//    - pisos 2 a 4: en el pasillo, sobre la puerta de la escalera (hay que bajar);
//    - planta baja: en la zona de escalera, sobre la puerta al pasillo (el que baja sale por ahí).
// 3. Agrega SenalesEdificio.ActivarEmergencia al evento "Al Iniciar Emergencia".
// Se puede usar más de una vez: no duplica señales ni filas del evento.
public static class GeneradorSenales
{
    const string rutaPrefab = "Assets/Prefabs/Marcador_Salida.prefab";
    const string rutaMaterial = "Assets/Materiales/Mat_SenalSalida.mat";
    const string rutaShader = "Assets/Shaders/SG_SenalSalida.shadergraph";
    const float alturaPiso = 3f;
    const int cantidadPisos = 4;
    const float alturaSenal = 2.4f;   // la puerta mide 2.1 de alto: el cartel queda justo encima

    // La pared mide 0.2 de espesor y el cartel 0.05: a 0.125 del centro de la pared queda pegado a ella.
    const float separacionPared = 0.125f;

    // Puertas de aulas y laboratorio (x de la puerta, z de la pared).
    // Signo: -1 = el recinto está al sur de la pared, +1 = al norte.
    static readonly Vector3[] puertasRecintos =
    {
        new Vector3(9, 6, -1), new Vector3(15, 6, -1), new Vector3(27, 6, -1),   // Aula 1, Aula 2, Laboratorio
        new Vector3(9, 12, 1), new Vector3(15, 12, 1),                           // Aula 3, Aula 4
    };
    static readonly string[] nombresRecintos = { "Aula1", "Aula2", "Laboratorio", "Aula3", "Aula4" };

    const float puertaEscaleraX = 27f;
    const float puertaEscaleraZ = 12f;

    [MenuItem("FICCT/Generar señales")]
    static void Generar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Señales",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        Material material = ObtenerMaterial();
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
        if (material == null || prefab == null)
        {
            EditorUtility.DisplayDialog("Señales",
                "Falta " + rutaShader + " o " + rutaPrefab + ". No se cambió nada.", "Aceptar");
            return;
        }

        // Si el Reference de alguna propiedad del Shader Graph quedó con otro nombre,
        // el script no podría cambiarla: mejor avisar ahora que descubrirlo en Play.
        string[] propiedades = { "_ColorSenal", "_Intensidad", "_Parpadeo", "_VelocidadParpadeo" };
        foreach (string propiedad in propiedades)
        {
            if (!material.HasProperty(propiedad))
            {
                EditorUtility.DisplayDialog("Señales",
                    "El material no tiene la propiedad " + propiedad + ". Revisa el campo Reference de esa " +
                    "propiedad en el Shader Graph (Graph Inspector). No se cambió nada.", "Aceptar");
                return;
            }
        }

        GestorEmergencia gestor = Object.FindAnyObjectByType<GestorEmergencia>();
        if (gestor == null)
        {
            EditorUtility.DisplayDialog("Señales",
                "No se encontró GestorEmergencia en la escena. No se cambió nada.", "Aceptar");
            return;
        }

        PrepararPrefab(material);

        SenalesEdificio senales = Object.FindAnyObjectByType<SenalesEdificio>();
        bool creadas = false;
        if (senales == null)
        {
            senales = CrearSenales(prefab);
            creadas = true;
        }

        bool conectado = Conectar(gestor, senales);

        EditorSceneManager.MarkSceneDirty(senales.gameObject.scene);
        Selection.activeGameObject = senales.gameObject;

        string mensaje = "Prefab Marcador_Salida con material y SenalSalida.";
        mensaje += creadas ? " Señales de los 4 pisos creadas." : " SenalesEdificio ya existía: no se crearon señales.";
        mensaje += conectado ? " ActivarEmergencia conectado al evento." : " ActivarEmergencia ya estaba conectado.";
        Debug.Log(mensaje + " Guarda la escena (Ctrl+S).");
    }

    // Usa Mat_SenalSalida si ya existe; si no, lo crea a partir del Shader Graph
    // (es lo mismo que clic derecho en el Shader Graph > Create > Material).
    static Material ObtenerMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(rutaMaterial);
        if (material != null)
        {
            return material;
        }

        Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(rutaShader);
        if (shader == null)
        {
            return null;
        }

        material = new Material(shader);
        AssetDatabase.CreateAsset(material, rutaMaterial);
        AssetDatabase.SaveAssets();
        return material;
    }

    // Abre el prefab "en memoria", lo cambia y lo guarda: es lo mismo que editarlo en Prefab Mode.
    static void PrepararPrefab(Material material)
    {
        GameObject contenido = PrefabUtility.LoadPrefabContents(rutaPrefab);

        contenido.GetComponent<Renderer>().sharedMaterial = material;
        if (contenido.GetComponent<SenalSalida>() == null)
        {
            contenido.AddComponent<SenalSalida>();
        }

        PrefabUtility.SaveAsPrefabAsset(contenido, rutaPrefab);
        PrefabUtility.UnloadPrefabContents(contenido);
    }

    static SenalesEdificio CrearSenales(GameObject prefab)
    {
        GameObject raiz = new GameObject("SenalesEdificio");
        Undo.RegisterCreatedObjectUndo(raiz, "Generar señales");
        SenalesEdificio senales = raiz.AddComponent<SenalesEdificio>();

        for (int numero = 1; numero <= cantidadPisos; numero++)
        {
            float y = (numero - 1) * alturaPiso + alturaSenal;
            Transform piso = new GameObject("Piso_" + numero).transform;
            piso.SetParent(raiz.transform, false);

            // Dentro de cada recinto, sobre su puerta al pasillo.
            for (int i = 0; i < puertasRecintos.Length; i++)
            {
                Vector3 puerta = puertasRecintos[i];
                float z = puerta.y + puerta.z * separacionPared;
                Colocar(prefab, "Senal_" + nombresRecintos[i], new Vector3(puerta.x, y, z), piso);
            }

            if (numero == 1)
            {
                // Planta baja: del lado de la escalera, para el que viene bajando.
                Colocar(prefab, "Senal_Escalera_HaciaPasillo",
                    new Vector3(puertaEscaleraX, y, puertaEscaleraZ + separacionPared), piso);
            }
            else
            {
                // Pisos de arriba: del lado del pasillo, la salida es bajar por la escalera.
                Colocar(prefab, "Senal_Pasillo_HaciaEscalera",
                    new Vector3(puertaEscaleraX, y, puertaEscaleraZ - separacionPared), piso);
            }
        }
        return senales;
    }

    // InstantiatePrefab (y no Instantiate) mantiene el enlace con el prefab.
    // Sin girar: el cartel ya es ancho en X y delgado en Z, como las paredes del pasillo.
    static void Colocar(GameObject prefab, string nombre, Vector3 posicion, Transform padre)
    {
        GameObject objeto = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        objeto.name = nombre;
        objeto.transform.SetPositionAndRotation(posicion, Quaternion.identity);
    }

    // Igual que ConectarCorteDeLuz: el evento es privado y se lee con reflexión.
    static bool Conectar(GestorEmergencia gestor, SenalesEdificio senales)
    {
        FieldInfo campo = typeof(GestorEmergencia).GetField("alIniciarEmergencia",
            BindingFlags.NonPublic | BindingFlags.Instance);
        UnityEvent evento = (UnityEvent)campo.GetValue(gestor);

        for (int i = 0; i < evento.GetPersistentEventCount(); i++)
        {
            if (evento.GetPersistentTarget(i) == senales && evento.GetPersistentMethodName(i) == "ActivarEmergencia")
            {
                return false;
            }
        }

        Undo.RecordObject(gestor, "Conectar señales");
        UnityEventTools.AddVoidPersistentListener(evento, senales.ActivarEmergencia);
        EditorUtility.SetDirty(gestor);
        return true;
    }
}
