using TMPro;
using Unity.AI.Navigation;
using Unity.AI.Navigation.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;


public static class GeneradorOficinaDecano
{
    const string rutaPrefabs = "Assets/Prefabs/";
    const string nombreOficina = "OficinaDecano";
    const int capaEscenario = 6;   // la capa que lee el NavMesh (paredes, pisos, muebles)

    // Colores de piel y de ropa.
    static readonly Color pielMorena = new Color(0.36f, 0.22f, 0.13f);
    static readonly Color pielClara = new Color(0.96f, 0.8f, 0.69f);
    static readonly Color pielTriguena = new Color(0.9f, 0.71f, 0.57f);   // clara: solo el decano es moreno
    static readonly Color trajeDecano = new Color(0.13f, 0.15f, 0.24f);   // la silla de la oficina
    public static readonly Color camisaDecano = new Color(0.95f, 0.95f, 0.93f);
    public static readonly Color pantalonDecano = new Color(0.15f, 0.25f, 0.55f);
    static readonly Color camisaAzul = new Color(0.2f, 0.42f, 0.8f);
    static readonly Color camisaVerde = new Color(0.2f, 0.55f, 0.3f);
    static readonly Color rojoCorbata = new Color(0.7f, 0.08f, 0.1f);
    static readonly Color madera = new Color(0.42f, 0.26f, 0.14f);
    static readonly Color azulCartel = new Color(0.08f, 0.16f, 0.4f);

    // Datos de cada monigote nuevo.
    struct Monigote
    {
        public string nombreObjeto;
        public string nombreVisible;
        public int puntos;
        public bool herido;
        public Vector3 posicion;
        public Vector3[] rutina;
        public Color piel;
        public Color ropa;
        public bool corbata;
    }

    [MenuItem("FICCT/Generar oficina del decano")]
    static void Generar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Oficina del decano",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        GameObject plantaBaja = GameObject.Find("PlantaBaja");
        GameObject personasEdificio = GameObject.Find("PersonasEdificio");
        GameObject prefabPersona = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefabs + "Persona.prefab");
        GameObject prefabPiso = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefabs + "Piso_6x6.prefab");
        GameObject prefabPared = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefabs + "Pared_6m.prefab");
        GameObject prefabPuerta = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefabs + "Pared_Puerta_6m.prefab");
        NavMeshSurface navegacion = Object.FindAnyObjectByType<NavMeshSurface>();
        if (plantaBaja == null || personasEdificio == null || prefabPersona == null || prefabPiso == null ||
            prefabPared == null || prefabPuerta == null || navegacion == null)
        {
            EditorUtility.DisplayDialog("Oficina del decano",
                "Falta PlantaBaja, PersonasEdificio, Navegacion o algún prefab de " + rutaPrefabs +
                ". No se cambió nada.", "Aceptar");
            return;
        }

        bool oficinaNueva = GameObject.Find(nombreOficina) == null;
        if (oficinaNueva)
        {
            ConstruirOficina(plantaBaja.transform, prefabPiso, prefabPared, prefabPuerta);
        }
        AgregarLuz();
        AgregarLuzEmergencia();
        AgregarZonaHumo();
        AgrandarLimites();

        int creados = CrearMonigotes(personasEdificio.transform, prefabPersona);
        int estudiantes = PuntuarEstudiantes();
        AgrandarResultados();

        EditorSceneManager.MarkSceneDirty(plantaBaja.scene);

        // El mismo Bake que el botón del Inspector de NavMeshSurface: corre en segundo plano unos segundos.
        NavMeshAssetManager.instance.StartBakingSurfaces(new Object[] { navegacion });

        Debug.Log("Oficina del decano " + (oficinaNueva ? "creada" : "ya existía") + "; monigotes nuevos: " +
            creados + "; estudiantes con puntaje: " + estudiantes + ". Haciendo Bake del NavMesh: " +
            "cuando termine (barra de abajo a la derecha) guarda la escena (Ctrl+S).");
    }

    // ---------- Oficina ----------

    static void ConstruirOficina(Transform plantaBaja, GameObject prefabPiso, GameObject prefabPared,
        GameObject prefabPuerta)
    {
        GameObject raiz = new GameObject(nombreOficina);
        Undo.RegisterCreatedObjectUndo(raiz, "Generar oficina del decano");
        Transform oficina = raiz.transform;

        // Piso y techo: el prefab de piso mide 0.2 de alto (en y = -0.1 su cara de arriba queda en 0).
        Colocar(prefabPiso, "Piso_Oficina", new Vector3(3f, -0.1f, 21f), false, oficina);
        Colocar(prefabPiso, "Techo_Oficina", new Vector3(3f, 2.9f, 21f), false, oficina);

        // Paredes: oeste, este y norte. La sur es la fachada del edificio, con puerta.
        Colocar(prefabPared, "Pared_Oeste_Oficina", new Vector3(0f, 1.5f, 21f), true, oficina);
        Colocar(prefabPared, "Pared_Este_Oficina", new Vector3(6f, 1.5f, 21f), true, oficina);
        Colocar(prefabPared, "Pared_Norte_Oficina", new Vector3(3f, 1.5f, 24f), false, oficina);

        // El tramo de fachada norte del Aula 3 (x 0..6) se desactiva (no se borra) y en su lugar va una puerta.
        Transform fachada = BuscarFachada(plantaBaja);
        if (fachada != null)
        {
            Undo.RecordObject(fachada.gameObject, "Generar oficina del decano");
            fachada.gameObject.SetActive(false);
        }
        else
        {
            Debug.LogWarning("No se encontró la fachada norte en x = 3 de la planta baja: revisa la puerta.");
        }
        Colocar(prefabPuerta, "Puerta_Decanato", new Vector3(3f, 1.5f, 18f), false, oficina);

        // Muebles en la capa Escenario: el NavMesh los esquiva (las personas no los atraviesan).
        Transform muebles = new GameObject("Muebles").transform;
        muebles.SetParent(oficina, false);
        Mueble("Escritorio", new Vector3(3f, 0.375f, 22.6f), new Vector3(2f, 0.75f, 0.9f), madera, muebles);
        Mueble("Silla", new Vector3(3f, 0.25f, 23.5f), new Vector3(0.6f, 0.5f, 0.6f), trajeDecano, muebles);
        Mueble("Estante", new Vector3(5.65f, 1f, 21f), new Vector3(0.5f, 2f, 1.8f), madera, muebles);

        CrearCartel(oficina);
    }

    static Transform BuscarFachada(Transform plantaBaja)
    {
        foreach (Transform hijo in plantaBaja.GetComponentsInChildren<Transform>(true))
        {
            Vector3 p = hijo.position;
            if (hijo.name == "Pared_FachadaNorte" && Mathf.Abs(p.x - 3f) < 0.5f && Mathf.Abs(p.z - 18f) < 0.5f)
            {
                return hijo;
            }
        }
        return null;
    }

    static void Mueble(string nombre, Vector3 posicion, Vector3 tamano, Color color, Transform padre)
    {
        GameObject mueble = GameObject.CreatePrimitive(PrimitiveType.Cube);
        mueble.name = nombre;
        mueble.layer = capaEscenario;
        mueble.transform.SetParent(padre, false);
        mueble.transform.position = posicion;
        mueble.transform.localScale = tamano;
        mueble.GetComponent<Renderer>().sharedMaterial =
            ConstructorMonigote.ObtenerMaterial("Mat_" + nombre, color);
        // El BoxCollider queda: el jugador choca con los muebles.
    }

    // Cartel "DECANATO" sobre la puerta, del lado del Aula 3 (se lee al mirar hacia el norte).
    static void CrearCartel(Transform oficina)
    {
        GameObject placa = GameObject.CreatePrimitive(PrimitiveType.Cube);
        placa.name = "Cartel_Decanato";
        placa.transform.SetParent(oficina, false);
        placa.transform.position = new Vector3(3f, 2.6f, 17.83f);
        placa.transform.localScale = new Vector3(2.2f, 0.4f, 0.04f);
        placa.GetComponent<Renderer>().sharedMaterial =
            ConstructorMonigote.ObtenerMaterial("Mat_Cartel", azulCartel);
        Object.DestroyImmediate(placa.GetComponent<Collider>());

        GameObject objetoTexto = new GameObject("Texto_Decanato", typeof(RectTransform));
        objetoTexto.transform.SetParent(oficina, false);
        // Sin rotación: el texto 3D se lee desde -Z, es decir, desde adentro del Aula 3.
        objetoTexto.transform.position = new Vector3(3f, 2.6f, 17.8f);
        TextMeshPro texto = objetoTexto.AddComponent<TextMeshPro>();
        texto.text = "DECANATO";
        texto.fontSize = 3f;
        texto.fontStyle = FontStyles.Bold;
        texto.alignment = TextAlignmentOptions.Center;
        texto.color = Color.white;
        texto.rectTransform.sizeDelta = new Vector2(2.2f, 0.4f);
    }

    static void AgregarLuz()
    {
        GameObject luces = GameObject.Find("LucesEdificio");
        if (luces == null)
        {
            Debug.LogWarning("No hay LucesEdificio: la oficina queda sin luz propia.");
            return;
        }
        Transform piso = luces.transform.Find("Piso_1");
        Transform padre = piso != null ? piso : luces.transform;
        if (padre.Find("Luz_Decanato") != null)
        {
            return;
        }

        // Igual que las demás luces normales (GeneradorLuces): un foco que mira hacia abajo.
        // Al ser hija de LucesEdificio, se corta junto con las otras al empezar la emergencia.
        GameObject objeto = new GameObject("Luz_Decanato");
        Undo.RegisterCreatedObjectUndo(objeto, "Generar oficina del decano");
        objeto.transform.SetParent(padre, false);
        objeto.transform.SetPositionAndRotation(new Vector3(3f, 2.8f, 21f), Quaternion.Euler(90f, 0f, 0f));
        Light luz = objeto.AddComponent<Light>();
        luz.type = LightType.Spot;
        luz.spotAngle = 150f;
        luz.innerSpotAngle = 90f;
        luz.color = new Color(1f, 0.96f, 0.88f);
        luz.intensity = 10f;
        luz.range = 8f;
        luz.shadows = LightShadows.None;
    }

    // Luz roja de emergencia: hija de LucesAlarma, que la enciende y la hace latir con las demás.
    static void AgregarLuzEmergencia()
    {
        GameObject alarma = GameObject.Find("LucesAlarma");
        if (alarma == null || alarma.transform.Find("LuzEmergencia_Decanato") != null)
        {
            return;
        }
        GameObject objeto = new GameObject("LuzEmergencia_Decanato");
        Undo.RegisterCreatedObjectUndo(objeto, "Generar oficina del decano");
        objeto.transform.SetParent(alarma.transform, false);
        objeto.transform.SetPositionAndRotation(new Vector3(3f, 2.8f, 21f), Quaternion.Euler(90f, 0f, 0f));
        Light luz = objeto.AddComponent<Light>();
        luz.type = LightType.Spot;
        luz.spotAngle = 150f;
        luz.innerSpotAngle = 90f;
        luz.color = new Color(1f, 0.118f, 0.118f);
        luz.intensity = 4f;
        luz.range = 7f;
        luz.shadows = LightShadows.None;
        luz.enabled = false;
    }

    // El humo de la planta baja entra también a la oficina (vecina de Humo_Piso_1).
    static void AgregarZonaHumo()
    {
        GameObject pisoUno = GameObject.Find("Humo_Piso_1");
        if (pisoUno == null)
        {
            Debug.LogWarning("No hay Humo_Piso_1: la oficina queda sin humo.");
            return;
        }
        Transform zonas = pisoUno.transform.parent;
        if (zonas.Find("Humo_Decanato") != null)
        {
            return;
        }

        GameObject objeto = new GameObject("Humo_Decanato");
        Undo.RegisterCreatedObjectUndo(objeto, "Generar oficina del decano");
        objeto.transform.SetParent(zonas, false);
        objeto.transform.position = new Vector3(3f, 1.3f, 21f);
        ZonaHumo zona = objeto.AddComponent<ZonaHumo>();
        SerializedObject datos = new SerializedObject(zona);
        datos.FindProperty("tamano").vector3Value = new Vector3(6f, 3f, 6f);
        datos.FindProperty("densidadMaxima").floatValue = 1f;
        datos.FindProperty("segundosHastaLleno").floatValue = 45f;
        datos.ApplyModifiedProperties();

        // Se agrega al final de las vecinas de la planta baja (sin quitar la escalera).
        SerializedObject datosPiso = new SerializedObject(pisoUno.GetComponent<ZonaHumo>());
        SerializedProperty vecinas = datosPiso.FindProperty("vecinas");
        vecinas.arraySize++;
        vecinas.GetArrayElementAtIndex(vecinas.arraySize - 1).objectReferenceValue = zona;
        datosPiso.ApplyModifiedProperties();
    }

    // Si el jugador sale de los límites vuelve al inicio: la oficina (hasta z 24) tiene que quedar adentro.
    static void AgrandarLimites()
    {
        foreach (LimiteEscenario limite in Object.FindObjectsByType<LimiteEscenario>())
        {
            SerializedObject datos = new SerializedObject(limite);
            SerializedProperty propiedad = datos.FindProperty("limites");
            Bounds limites = propiedad.boundsValue;
            limites.Encapsulate(new Vector3(-1f, 0f, 26f));
            propiedad.boundsValue = limites;
            datos.ApplyModifiedProperties();
        }
    }

    // ---------- Monigotes ----------

    static int CrearMonigotes(Transform personasEdificio, GameObject prefabPersona)
    {
        Transform especiales = personasEdificio.Find("Especiales");
        if (especiales == null)
        {
            especiales = new GameObject("Especiales").transform;
            Undo.RegisterCreatedObjectUndo(especiales.gameObject, "Generar oficina del decano");
            especiales.SetParent(personasEdificio, false);
        }

        Monigote[] monigotes =
        {
            new Monigote
            {
                nombreObjeto = "Decano", nombreVisible = "Decano", puntos = 100, herido = false,
                posicion = new Vector3(3f, 0f, 20f),
                rutina = new[] { new Vector3(3f, 0f, 20f), new Vector3(1.2f, 0f, 22.8f), new Vector3(4.5f, 0f, 19.5f) },
                piel = pielMorena, ropa = camisaDecano, corbata = true,
            },
            new Monigote
            {
                nombreObjeto = "Docente_P3_Aula2", nombreVisible = "Docente", puntos = 50, herido = false,
                posicion = new Vector3(19f, 6f, 2.5f),
                rutina = new[] { new Vector3(19f, 6f, 2.5f), new Vector3(16f, 6f, 2f), new Vector3(20f, 6f, 4.2f) },
                piel = pielClara, ropa = camisaAzul, corbata = false,
            },
            new Monigote
            {
                nombreObjeto = "Docente_P4_Aula3", nombreVisible = "Docente", puntos = 50, herido = true,
                posicion = new Vector3(5f, 9f, 15.5f),
                rutina = new[] { new Vector3(5f, 9f, 15.5f) },
                piel = pielTriguena, ropa = camisaVerde, corbata = false,
            },
        };

        Transform[] salidas = BuscarSalidas();
        GameObject puntoEncuentro = GameObject.Find("PuntoEncuentro");
        float velocidadHerida = VelocidadHeridaActual();

        int creados = 0;
        foreach (Monigote datos in monigotes)
        {
            if (especiales.Find(datos.nombreObjeto) != null)
            {
                continue;
            }
            GameObject persona = (GameObject)PrefabUtility.InstantiatePrefab(prefabPersona, especiales);
            Undo.RegisterCreatedObjectUndo(persona, "Generar oficina del decano");
            persona.name = datos.nombreObjeto;
            persona.transform.position = datos.posicion;

            Configurar(persona.GetComponent<PersonaEvacuando>(), datos, salidas, puntoEncuentro, velocidadHerida);
            Vestir(persona.GetComponent<PersonaEvacuando>(), datos);
            AgregarEtiqueta(persona.transform);
            creados++;
        }
        return creados;
    }

    static void Configurar(PersonaEvacuando persona, Monigote monigote, Transform[] salidas,
        GameObject puntoEncuentro, float velocidadHerida)
    {
        SerializedObject datos = new SerializedObject(persona);
        datos.FindProperty("nombreVisible").stringValue = monigote.nombreVisible;
        datos.FindProperty("puntos").intValue = monigote.puntos;
        datos.FindProperty("herida").boolValue = monigote.herido;
        datos.FindProperty("desorientada").boolValue = !monigote.herido;
        if (velocidadHerida > 0f)
        {
            datos.FindProperty("velocidadHerida").floatValue = velocidadHerida;
        }
        if (puntoEncuentro != null)
        {
            datos.FindProperty("puntoEncuentro").objectReferenceValue = puntoEncuentro.transform;
        }

        SerializedProperty lista = datos.FindProperty("salidas");
        lista.arraySize = salidas.Length;
        for (int i = 0; i < salidas.Length; i++)
        {
            lista.GetArrayElementAtIndex(i).objectReferenceValue = salidas[i];
        }

        // Rutina en su lugar de trabajo: se mueve despacio entre unos pocos puntos.
        SerializedProperty puntos = datos.FindProperty("puntosRutina");
        puntos.arraySize = monigote.rutina.Length;
        for (int i = 0; i < monigote.rutina.Length; i++)
        {
            puntos.GetArrayElementAtIndex(i).vector3Value = monigote.rutina[i];
        }
        datos.FindProperty("rutinaAlAzar").boolValue = true;
        datos.FindProperty("esperaMinima").floatValue = 4f;
        datos.FindProperty("esperaMaxima").floatValue = 10f;
        datos.ApplyModifiedProperties();
    }

    static Transform[] BuscarSalidas()
    {
        GameObject raiz = GameObject.Find("SalidasEvacuacion");
        if (raiz == null)
        {
            Debug.LogWarning("No hay SalidasEvacuacion: los monigotes irán directo al punto de encuentro.");
            return new Transform[0];
        }
        Transform[] salidas = new Transform[raiz.transform.childCount];
        for (int i = 0; i < salidas.Length; i++)
        {
            salidas[i] = raiz.transform.GetChild(i);
        }
        return salidas;
    }

    // La misma velocidad de herida que dejó FICCT > Aplicar balance en las demás personas.
    static float VelocidadHeridaActual()
    {
        foreach (PersonaEvacuando persona in Object.FindObjectsByType<PersonaEvacuando>())
        {
            if (persona.EsHerida)
            {
                return new SerializedObject(persona).FindProperty("velocidadHerida").floatValue;
            }
        }
        return 0f;
    }

    // Aspecto del monigote (ConstructorMonigote): ropa, piel, pelo negro, pantalón y, el decano, corbata.
    static void Vestir(PersonaEvacuando persona, Monigote monigote)
    {
        Material ropa = ConstructorMonigote.ObtenerMaterial("Mat_Ropa_" + monigote.nombreObjeto, monigote.ropa);
        Material piel = ConstructorMonigote.ObtenerMaterial("Mat_Piel_" + monigote.nombreObjeto, monigote.piel);
        Material pelo = ConstructorMonigote.ObtenerMaterial("Mat_Pelo_Negro", new Color(0.06f, 0.05f, 0.05f));
        // El decano lleva camisa blanca y pantalón azul; los docentes, un pantalón oscuro.
        Material pantalon = monigote.corbata
            ? ConstructorMonigote.ObtenerMaterial("Mat_Pantalon_Decano", pantalonDecano)
            : ConstructorMonigote.ObtenerMaterial("Mat_Pantalon_Docente", new Color(0.2f, 0.2f, 0.25f));
        Material corbata = monigote.corbata ? ConstructorMonigote.ObtenerMaterial("Mat_Corbata", rojoCorbata) : null;
        ConstructorMonigote.Armar(persona, ropa, piel, pelo, pantalon, corbata);
    }

    static void AgregarEtiqueta(Transform persona)
    {
        if (persona.Find("Etiqueta") != null)
        {
            return;
        }
        GameObject objeto = new GameObject("Etiqueta", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(objeto, "Generar oficina del decano");
        objeto.transform.SetParent(persona, false);
        objeto.transform.localPosition = new Vector3(0f, 2.3f, 0f);

        TextMeshPro texto = objeto.AddComponent<TextMeshPro>();
        texto.fontSize = 2.5f;
        texto.fontStyle = FontStyles.Bold;
        texto.alignment = TextAlignmentOptions.Center;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.rectTransform.sizeDelta = new Vector2(3f, 1f);
        PersonaEvacuando datos = persona.GetComponent<PersonaEvacuando>();
        texto.text = datos.NombreVisible + "\n<size=70%>" + datos.Puntos + " pts</size>";
        texto.color = new Color(1f, 0.9f, 0.3f);

        EtiquetaPersona etiqueta = objeto.AddComponent<EtiquetaPersona>();
        SerializedObject datosEtiqueta = new SerializedObject(etiqueta);
        datosEtiqueta.FindProperty("persona").objectReferenceValue = datos;
        datosEtiqueta.FindProperty("texto").objectReferenceValue = texto;
        datosEtiqueta.ApplyModifiedProperties();
    }

    // Las personas heridas o desorientadas que ya había (estudiantes) valen 25 pts.
    static int PuntuarEstudiantes()
    {
        int cantidad = 0;
        foreach (PersonaEvacuando persona in Object.FindObjectsByType<PersonaEvacuando>())
        {
            bool necesitaRescate = persona.EsHerida || persona.EsDesorientada;
            if (!necesitaRescate || persona.Puntos > 0)
            {
                continue;
            }
            SerializedObject datos = new SerializedObject(persona);
            datos.FindProperty("nombreVisible").stringValue = "Estudiante";
            datos.FindProperty("puntos").intValue = 25;
            datos.ApplyModifiedProperties();
            AgregarEtiqueta(persona.transform);
            cantidad++;
        }
        return cantidad;
    }

    // La pantalla de resultados ahora tiene más líneas (puntaje): el texto se achica solo si no entra.
    static void AgrandarResultados()
    {
        foreach (PantallaResultados pantalla in Object.FindObjectsByType<PantallaResultados>(FindObjectsInactive.Include))
        {
            TMP_Text detalle = new SerializedObject(pantalla).FindProperty("detalle").objectReferenceValue as TMP_Text;
            if (detalle == null)
            {
                continue;
            }
            Undo.RecordObject(detalle, "Generar oficina del decano");
            Undo.RecordObject(detalle.rectTransform, "Generar oficina del decano");
            detalle.enableAutoSizing = true;
            detalle.fontSizeMin = 16f;
            detalle.fontSizeMax = 28f;
            detalle.rectTransform.sizeDelta = new Vector2(1000f, 600f);
            EditorUtility.SetDirty(detalle);
        }
    }

    // ---------- Ayudantes ----------

    static void Colocar(GameObject prefab, string nombre, Vector3 posicion, bool girada, Transform padre)
    {
        GameObject objeto = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        objeto.name = nombre;
        objeto.transform.SetPositionAndRotation(posicion, Quaternion.Euler(0f, girada ? 90f : 0f, 0f));
    }
}
