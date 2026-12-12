using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramienta de editor para la etapa 10 (extintor).
// Se usa desde el menú FICCT > Generar extintor y después se guarda la escena.
//
// 1. Marca como grandes (no se apagan) los 3 fuegos del laboratorio: hay químicos.
//    Los del Aula 1 y el pasillo quedan pequeños: se apagan con el extintor.
// 2. Crea `Extintores` dentro de Emergencia con 2 extintores para recoger con E:
//    planta baja (pasillo, junto a la salida principal) y piso 3 (pasillo).
// 3. En la cámara del Jugador: el extintor en la mano (oculto hasta recogerlo) y el chorro de partículas.
// 4. Agrega Extintor al Jugador y crea en el HUD el texto TextoExtintor (abajo a la derecha).
// Se puede usar más de una vez: no duplica nada.
public static class GeneradorExtintor
{
    const string rutaMaterialRojo = "Assets/Materiales/Mat_Alarma.mat";
    const string rutaMaterialChorro = "Assets/Materiales/Mat_Humo.mat";

    static readonly string[] fuegosGrandes = { "Fuego_2", "Fuego_Laboratorio_B", "Fuego_Laboratorio_Piso2" };

    // Contra la pared sur del pasillo (z 6, espesor 0.2), en tramos de pared maciza.
    static readonly Vector3[] posicionesExtintores =
    {
        new Vector3(2.5f, 0.3f, 6.35f),   // planta baja, junto a la salida principal
        new Vector3(21f, 6.3f, 6.35f),    // piso 3
    };

    [MenuItem("FICCT/Generar extintor")]
    static void Generar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Extintor",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        GameObject emergencia = GameObject.Find("Emergencia");
        GameObject jugador = GameObject.Find("Jugador");
        GameObject hud = GameObject.Find("HUD");
        Material rojo = AssetDatabase.LoadAssetAtPath<Material>(rutaMaterialRojo);
        Material materialChorro = AssetDatabase.LoadAssetAtPath<Material>(rutaMaterialChorro);
        Camera camara = jugador != null ? jugador.GetComponentInChildren<Camera>() : null;
        if (emergencia == null || camara == null || hud == null || rojo == null || materialChorro == null)
        {
            EditorUtility.DisplayDialog("Extintor",
                "Falta Emergencia, el Jugador con su cámara, el HUD, " + rutaMaterialRojo + " o " +
                rutaMaterialChorro + ". No se cambió nada.", "Aceptar");
            return;
        }

        int grandes = MarcarFuegosGrandes();

        // ---------- Extintores para recoger ----------
        Transform raiz = emergencia.transform.Find("Extintores");
        if (raiz == null)
        {
            raiz = new GameObject("Extintores").transform;
            Undo.RegisterCreatedObjectUndo(raiz.gameObject, "Generar extintor");
            raiz.SetParent(emergencia.transform, false);
            for (int i = 0; i < posicionesExtintores.Length; i++)
            {
                GameObject extintor = CrearCilindro("Extintor_" + (i + 1), raiz, rojo);
                extintor.transform.position = posicionesExtintores[i];
                extintor.transform.localScale = new Vector3(0.25f, 0.3f, 0.25f);   // 0.6 m de alto
                extintor.AddComponent<ExtintorRecogible>();
            }
        }

        // ---------- En la mano del jugador ----------
        Transform modelo = camara.transform.Find("ExtintorEnMano");
        if (modelo == null)
        {
            GameObject objeto = CrearCilindro("ExtintorEnMano", camara.transform, rojo);
            modelo = objeto.transform;
            // Abajo a la derecha de la vista, inclinado hacia adelante.
            modelo.localPosition = new Vector3(0.3f, -0.35f, 0.55f);
            modelo.localRotation = Quaternion.Euler(70f, 0f, 0f);
            modelo.localScale = new Vector3(0.12f, 0.18f, 0.12f);
            objeto.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            objeto.SetActive(false);
        }

        Transform chorro = camara.transform.Find("ChorroExtintor");
        if (chorro == null)
        {
            chorro = CrearChorro(camara.transform, materialChorro).transform;
        }

        // ---------- Componente y texto ----------
        Extintor componente = jugador.GetComponent<Extintor>();
        if (componente == null)
        {
            componente = Undo.AddComponent<Extintor>(jugador);
        }
        TMP_Text texto = CrearTexto(hud.transform);

        SerializedObject datos = new SerializedObject(componente);
        datos.FindProperty("camara").objectReferenceValue = camara.transform;
        datos.FindProperty("controlador").objectReferenceValue = jugador.GetComponent<ControladorPrimeraPersona>();
        datos.FindProperty("modeloEnMano").objectReferenceValue = modelo.gameObject;
        datos.FindProperty("chorro").objectReferenceValue = chorro.GetComponent<ParticleSystem>();
        datos.FindProperty("textoEstado").objectReferenceValue = texto;
        datos.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(emergencia.scene);
        Selection.activeGameObject = raiz.gameObject;
        Debug.Log("Extintor listo: " + grandes + " fuego(s) grande(s), 2 extintores para recoger, " +
            "extintor en la mano y chorro. Guarda la escena (Ctrl+S).");
    }

    static int MarcarFuegosGrandes()
    {
        int marcados = 0;
        foreach (string nombre in fuegosGrandes)
        {
            GameObject objeto = GameObject.Find(nombre);
            Fuego fuego = objeto != null ? objeto.GetComponent<Fuego>() : null;
            if (fuego == null)
            {
                Debug.LogWarning("No se encontró " + nombre + ": no se marcó como grande.");
                continue;
            }
            // Campo privado [SerializeField]: se escribe con SerializedObject, como lo haría el Inspector.
            SerializedObject datos = new SerializedObject(fuego);
            datos.FindProperty("grande").boolValue = true;
            datos.ApplyModifiedProperties();
            marcados++;
        }
        return marcados;
    }

    // Cilindro sin collider: el jugador no se tropieza con él y no frena el chorro.
    static GameObject CrearCilindro(string nombre, Transform padre, Material material)
    {
        GameObject objeto = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Undo.RegisterCreatedObjectUndo(objeto, "Generar extintor");
        objeto.name = nombre;
        objeto.transform.SetParent(padre, false);
        Object.DestroyImmediate(objeto.GetComponent<Collider>());
        objeto.GetComponent<MeshRenderer>().sharedMaterial = material;
        return objeto;
    }

    // Sistema de partículas del chorro: un cono angosto de "espuma" blanca que sale hacia adelante.
    static GameObject CrearChorro(Transform camara, Material material)
    {
        GameObject objeto = new GameObject("ChorroExtintor");
        Undo.RegisterCreatedObjectUndo(objeto, "Generar extintor");
        objeto.transform.SetParent(camara, false);
        // La forma Cone emite hacia el eje Z local: sin girar, sale hacia donde mira la cámara.
        objeto.transform.localPosition = new Vector3(0.25f, -0.25f, 0.8f);

        ParticleSystem sistema = objeto.AddComponent<ParticleSystem>();
        // Los módulos se cambian a través de una copia que apunta al sistema real.
        ParticleSystem.MainModule principal = sistema.main;
        principal.playOnAwake = false;
        principal.loop = true;
        principal.startLifetime = 0.6f;
        principal.startSpeed = 7f;
        principal.startSize = 0.2f;
        principal.startColor = new Color(0.95f, 0.95f, 0.95f, 0.6f);
        principal.gravityModifier = 0.3f;
        principal.maxParticles = 300;
        // World: las partículas ya lanzadas no siguen a la cámara cuando el jugador gira.
        principal.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emision = sistema.emission;
        emision.rateOverTime = 90f;

        ParticleSystem.ShapeModule forma = sistema.shape;
        forma.shapeType = ParticleSystemShapeType.Cone;
        forma.angle = 8f;
        forma.radius = 0.03f;

        // Crece y se desvanece al alejarse, como una nube de polvo químico.
        ParticleSystem.SizeOverLifetimeModule tamano = sistema.sizeOverLifetime;
        tamano.enabled = true;
        tamano.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 3f));

        ParticleSystem.ColorOverLifetimeModule color = sistema.colorOverLifetime;
        color.enabled = true;
        Gradient degradado = new Gradient();
        degradado.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = degradado;

        ParticleSystemRenderer render = objeto.GetComponent<ParticleSystemRenderer>();
        render.sharedMaterial = material;
        return objeto;
    }

    static TMP_Text CrearTexto(Transform hud)
    {
        Transform existente = hud.Find("TextoExtintor");
        if (existente != null)
        {
            return existente.GetComponent<TMP_Text>();
        }

        GameObject objeto = new GameObject("TextoExtintor", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(objeto, "Generar extintor");
        objeto.layer = hud.gameObject.layer;
        objeto.transform.SetParent(hud, false);

        // Anclado abajo a la derecha de la pantalla.
        RectTransform rect = (RectTransform)objeto.transform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-20f, 20f);
        rect.sizeDelta = new Vector2(800f, 50f);

        TextMeshProUGUI texto = objeto.AddComponent<TextMeshProUGUI>();
        texto.text = "";
        texto.fontSize = 24f;
        texto.alignment = TextAlignmentOptions.BottomRight;
        texto.color = Color.white;
        texto.raycastTarget = false;
        return texto;
    }
}
