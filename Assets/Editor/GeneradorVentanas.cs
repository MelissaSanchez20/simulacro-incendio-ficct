using System.Collections.Generic;
using Unity.AI.Navigation;
using Unity.AI.Navigation.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;


public static class GeneradorVentanas
{
    const string rutaPrefabPared = "Assets/Prefabs/Pared_6m.prefab";
    const string rutaVidrio = "Assets/Materiales/Mat_Vidrio.mat";
    const string rutaMarco = "Assets/Materiales/Mat_MarcoVentana.mat";
    const int capaEscenario = 6;

    // Medidas de la pared (6 x 3 x 0.2, centrada en su pivote) y de las ventanas, en metros.
    const float largoPared = 6f;
    const float altoPared = 3f;
    const float espesor = 0.2f;
    const float anchoVentana = 1.6f;
    const float baseVentana = 0.9f;    // altura del antepecho
    const float altoVentana = 1.4f;
    static readonly float[] centrosVentanas = { -1.3f, 1.3f };   // a lo largo de la pared

    static Material materialPared;
    static Material materialVidrio;
    static Material materialMarco;

    [MenuItem("FICCT/Generar ventanas")]
    static void Generar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Ventanas",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        GameObject prefabPared = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefabPared);
        NavMeshSurface navegacion = Object.FindAnyObjectByType<NavMeshSurface>();
        if (prefabPared == null || GameObject.Find("PlantaBaja") == null)
        {
            EditorUtility.DisplayDialog("Ventanas",
                "Falta " + rutaPrefabPared + " o el objeto PlantaBaja. No se cambió nada.", "Aceptar");
            return;
        }

        materialPared = prefabPared.GetComponentInChildren<Renderer>().sharedMaterial;
        materialVidrio = ObtenerVidrio();
        materialMarco = ObtenerMarco();

        List<Vector3> colgados = ObjetosColgados();
        int reemplazadas = 0;
        int saltadas = 0;
        foreach (string nombreRaiz in new[] { "PlantaBaja", "PisosSuperiores", "OficinaDecano" })
        {
            GameObject raiz = GameObject.Find(nombreRaiz);
            if (raiz == null)
            {
                continue;
            }
            bool esOficina = nombreRaiz == "OficinaDecano";
            // GetComponentsInChildren devuelve un array armado antes del bucle: las piezas nuevas no entran.
            foreach (Transform pared in raiz.GetComponentsInChildren<Transform>(false))
            {
                if (!EsParedExterior(pared, prefabPared, esOficina))
                {
                    continue;
                }
                if (TieneAlgoColgado(pared, colgados))
                {
                    saltadas++;
                    continue;
                }
                Reemplazar(pared);
                reemplazadas++;
            }
        }

        if (reemplazadas == 0)
        {
            Debug.Log("Ventanas: no había paredes exteriores sin ventanas. No se cambió nada.");
            return;
        }

        EditorSceneManager.MarkSceneDirty(GameObject.Find("PlantaBaja").scene);
        if (navegacion != null)
        {
            NavMeshAssetManager.instance.StartBakingSurfaces(new Object[] { navegacion });
        }
        Debug.Log("Ventanas: " + reemplazadas + " paredes con ventanas (" + saltadas +
            " saltadas porque tienen algo colgado). Haciendo Bake del NavMesh: cuando termine guarda (Ctrl+S).");
    }

    // ---------- Qué paredes ----------

    static bool EsParedExterior(Transform pared, GameObject prefabPared, bool esOficina)
    {
        // Solo copias del prefab de pared lisa (no puertas), y la raíz de cada copia (no sus hijos).
        if (PrefabUtility.GetNearestPrefabInstanceRoot(pared.gameObject) != pared.gameObject)
        {
            return false;
        }
        if (PrefabUtility.GetCorrespondingObjectFromSource(pared.gameObject) != prefabPared)
        {
            return false;
        }
        if (esOficina)
        {
            return true;   // las 3 paredes de la oficina dan al exterior
        }

        // Perímetro del edificio: x 0..36, z 0..18.
        Vector3 p = pared.position;
        bool fachadaNorteOSur = (Cerca(p.z, 0f) || Cerca(p.z, 18f)) && p.x > 0f && p.x < 36f;
        bool ladoOesteOEste = (Cerca(p.x, 0f) || Cerca(p.x, 36f)) && p.z > 0f && p.z < 18f;
        return fachadaNorteOSur || ladoOesteOEste;
    }

    static bool Cerca(float valor, float objetivo)
    {
        return Mathf.Abs(valor - objetivo) < 0.3f;
    }

    // Posiciones de las cosas que van pegadas a una pared: no se les puede abrir un hueco detrás.
    static List<Vector3> ObjetosColgados()
    {
        List<Vector3> posiciones = new List<Vector3>();
        foreach (SenalSalida senal in Object.FindObjectsByType<SenalSalida>())
        {
            posiciones.Add(senal.transform.position);
        }
        foreach (ExtintorRecogible extintor in Object.FindObjectsByType<ExtintorRecogible>())
        {
            posiciones.Add(extintor.transform.position);
        }
        foreach (PulsadorAlarma pulsador in Object.FindObjectsByType<PulsadorAlarma>())
        {
            posiciones.Add(pulsador.transform.position);
        }
        return posiciones;
    }

    static bool TieneAlgoColgado(Transform pared, List<Vector3> colgados)
    {
        foreach (Vector3 posicion in colgados)
        {
            // En el espacio de la pared: x a lo largo, y hacia arriba, z a través del espesor.
            Vector3 local = pared.InverseTransformPoint(posicion);
            if (Mathf.Abs(local.x) < largoPared / 2f && Mathf.Abs(local.y) < altoPared / 2f &&
                Mathf.Abs(local.z) < 0.6f)
            {
                return true;
            }
        }
        return false;
    }

    // ---------- Pared con ventanas ----------

    static void Reemplazar(Transform pared)
    {
        GameObject grupo = new GameObject(pared.name + "_Ventanas");
        Undo.RegisterCreatedObjectUndo(grupo, "Generar ventanas");
        grupo.transform.SetParent(pared.parent, false);
        grupo.transform.SetPositionAndRotation(pared.position, pared.rotation);
        Transform t = grupo.transform;

        // Coordenadas locales: el centro de la pared es (0, 0, 0); va de y -1.5 (suelo) a y 1.5 (techo).
        float abajo = -altoPared / 2f;
        float inicioVentana = abajo + baseVentana;          // -0.6
        float finVentana = inicioVentana + altoVentana;     //  0.8
        float mitad = largoPared / 2f;

        // Antepecho y dintel: todo el largo de la pared.
        Bloque("Antepecho", t, new Vector3(0f, (abajo + inicioVentana) / 2f, 0f),
            new Vector3(largoPared, baseVentana, espesor), materialPared, true);
        Bloque("Dintel", t, new Vector3(0f, (finVentana + altoPared / 2f) / 2f, 0f),
            new Vector3(largoPared, altoPared / 2f - finVentana, espesor), materialPared, true);

        // Columnas entre las ventanas (a la altura de las ventanas).
        float centroY = (inicioVentana + finVentana) / 2f;
        float bordeIzquierdo = -mitad;
        int numero = 1;
        foreach (float centro in centrosVentanas)
        {
            float inicio = centro - anchoVentana / 2f;
            Columna("Columna_" + numero, t, bordeIzquierdo, inicio, centroY);
            bordeIzquierdo = centro + anchoVentana / 2f;
            Ventana("Ventana_" + numero, t, centro, centroY);
            numero++;
        }
        Columna("Columna_" + numero, t, bordeIzquierdo, mitad, centroY);

        Undo.RecordObject(pared.gameObject, "Generar ventanas");
        pared.gameObject.SetActive(false);
    }

    static void Columna(string nombre, Transform grupo, float desde, float hasta, float centroY)
    {
        Bloque(nombre, grupo, new Vector3((desde + hasta) / 2f, centroY, 0f),
            new Vector3(hasta - desde, altoVentana, espesor), materialPared, true);
    }

    static void Ventana(string nombre, Transform grupo, float centroX, float centroY)
    {
        // Vidrio fino en el medio del espesor de la pared.
        GameObject vidrio = Bloque(nombre + "_Vidrio", grupo, new Vector3(centroX, centroY, 0f),
            new Vector3(anchoVentana, altoVentana, 0.04f), materialVidrio, true);
        vidrio.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

        // Marco: 4 listones finos que sobresalen un poco de la pared; el de abajo (alféizar) más.
        float liston = 0.06f;
        float mitadAncho = anchoVentana / 2f;
        float mitadAlto = altoVentana / 2f;
        Bloque(nombre + "_Alfeizar", grupo, new Vector3(centroX, centroY - mitadAlto + liston / 2f, 0f),
            new Vector3(anchoVentana + 0.15f, liston, espesor + 0.16f), materialMarco, false);
        Bloque(nombre + "_MarcoArriba", grupo, new Vector3(centroX, centroY + mitadAlto - liston / 2f, 0f),
            new Vector3(anchoVentana, liston, espesor + 0.04f), materialMarco, false);
        Bloque(nombre + "_MarcoIzquierdo", grupo, new Vector3(centroX - mitadAncho + liston / 2f, centroY, 0f),
            new Vector3(liston, altoVentana, espesor + 0.04f), materialMarco, false);
        Bloque(nombre + "_MarcoDerecho", grupo, new Vector3(centroX + mitadAncho - liston / 2f, centroY, 0f),
            new Vector3(liston, altoVentana, espesor + 0.04f), materialMarco, false);
    }

    // Un cubo dentro del grupo, en la capa Escenario. conCollider = false para las piezas decorativas.
    static GameObject Bloque(string nombre, Transform grupo, Vector3 posicion, Vector3 tamano, Material material,
        bool conCollider)
    {
        GameObject bloque = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bloque.name = nombre;
        bloque.layer = capaEscenario;
        if (!conCollider)
        {
            Object.DestroyImmediate(bloque.GetComponent<Collider>());
        }
        bloque.GetComponent<Renderer>().sharedMaterial = material;
        bloque.transform.SetParent(grupo, false);
        bloque.transform.localPosition = posicion;
        bloque.transform.localScale = tamano;
        // Static: Unity puede agrupar (batching) los miles de cubos del edificio en pocas llamadas de dibujo.
        GameObjectUtility.SetStaticEditorFlags(bloque, StaticEditorFlags.BatchingStatic);
        return bloque;
    }

    // ---------- Materiales ----------

    // Vidrio celeste semitransparente: material URP Lit en modo Transparent.
    static Material ObtenerVidrio()
    {
        Material vidrio = AssetDatabase.LoadAssetAtPath<Material>(rutaVidrio);
        if (vidrio != null)
        {
            return vidrio;
        }
        vidrio = new Material(materialPared.shader);
        // Lo que en el Inspector es "Surface Type: Transparent": mezcla con lo de atrás y no escribe profundidad.
        vidrio.SetFloat("_Surface", 1f);
        vidrio.SetFloat("_Blend", 0f);
        vidrio.SetOverrideTag("RenderType", "Transparent");
        vidrio.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        vidrio.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        vidrio.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        vidrio.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        vidrio.SetFloat("_ZWrite", 0f);
        vidrio.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        vidrio.renderQueue = (int)RenderQueue.Transparent;
        vidrio.SetShaderPassEnabled("ShadowCaster", false);
        vidrio.SetColor("_BaseColor", new Color(0.55f, 0.78f, 0.9f, 0.25f));
        vidrio.SetFloat("_Smoothness", 0.95f);
        AssetDatabase.CreateAsset(vidrio, rutaVidrio);
        return vidrio;
    }

    static Material ObtenerMarco()
    {
        Material marco = AssetDatabase.LoadAssetAtPath<Material>(rutaMarco);
        if (marco != null)
        {
            return marco;
        }
        marco = new Material(materialPared);
        marco.SetColor("_BaseColor", new Color(0.22f, 0.22f, 0.25f));
        AssetDatabase.CreateAsset(marco, rutaMarco);
        return marco;
    }
}
