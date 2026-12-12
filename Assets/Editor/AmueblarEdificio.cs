using System.Collections.Generic;
using TMPro;
using Unity.AI.Navigation;
using Unity.AI.Navigation.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;


public static class AmueblarEdificio
{
    const string nombreRaiz = "Interior";
    const string rutaMateriales = "Assets/Materiales/Interior";
    const string rutaMaterialBase = "Assets/Materiales/Mat_Piso.mat";
    const int capaEscenario = 6;        // la capa que lee el NavMesh
    const int areaNoCaminable = 1;      // área "Not Walkable" del NavMesh
    const float alturaPiso = 3f;
    const int cantidadPisos = 4;
    const float alturaCielo = 2.78f;    // justo debajo de la losa de arriba (que empieza en 2.8)

    // Un recinto con muebles: esquina (xMin, zMin) de 12 x 6 m, pared de la pizarra y puerta al pasillo.
    struct Recinto
    {
        public string nombre;
        public float xMin;
        public float zMin;
        public float xPizarra;
        public Vector2 puerta;
        public bool laboratorio;
    }

    static readonly Recinto[] recintos =
    {
        new Recinto { nombre = "Aula1", xMin = 0f, zMin = 0f, xPizarra = 12f, puerta = new Vector2(9f, 6f) },
        new Recinto { nombre = "Aula2", xMin = 12f, zMin = 0f, xPizarra = 24f, puerta = new Vector2(15f, 6f) },
        new Recinto { nombre = "Laboratorio", xMin = 24f, zMin = 0f, xPizarra = 24f, puerta = new Vector2(27f, 6f),
            laboratorio = true },
        new Recinto { nombre = "Aula3", xMin = 0f, zMin = 12f, xPizarra = 12f, puerta = new Vector2(9f, 12f) },
        new Recinto { nombre = "Aula4", xMin = 12f, zMin = 12f, xPizarra = 24f, puerta = new Vector2(15f, 12f) },
    };

    // Lugares que tienen que quedar libres (personas, fuegos, extintores...) y a qué distancia.
    struct Reserva
    {
        public Vector3 punto;
        public float radio;
    }

    static List<Reserva> reservas;
    static int omitidos;

    // Materiales
    static Material pizarra, marcoPizarra, maderaClara, metal, plasticoSilla, meson, estante, plafon, cielo;
    static Material pisoAula, pisoPasillo, pisoLaboratorio, pisoOficina, planta, maceta, archivador, pantalla, cartel;

    [MenuItem("FICCT/Amueblar interior")]
    static void Amueblar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Amueblar interior",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }
        if (GameObject.Find(nombreRaiz) != null)
        {
            EditorUtility.DisplayDialog("Amueblar interior",
                "Ya existe un objeto Interior en la escena. No se generó nada.", "Aceptar");
            return;
        }
        NavMeshSurface navegacion = Object.FindAnyObjectByType<NavMeshSurface>();
        if (navegacion == null || GameObject.Find("PlantaBaja") == null)
        {
            EditorUtility.DisplayDialog("Amueblar interior",
                "Falta PlantaBaja o Navegacion en la escena. No se generó nada.", "Aceptar");
            return;
        }

        CrearMateriales();
        ReunirReservas();
        omitidos = 0;

        GameObject raiz = new GameObject(nombreRaiz);
        Undo.RegisterCreatedObjectUndo(raiz, "Amueblar interior");

        for (int numero = 1; numero <= cantidadPisos; numero++)
        {
            float baseY = (numero - 1) * alturaPiso;
            Transform piso = Carpeta("Piso_" + numero, raiz.transform);
            foreach (Recinto recinto in recintos)
            {
                // El Aula 3 de la planta baja da al decanato: es la secretaría, no un aula.
                bool oficina = EsSecretaria(recinto, numero);
                Transform carpeta = Carpeta(oficina ? nombreSecretaria : recinto.nombre, piso);
                if (oficina)
                {
                    AmueblarSecretaria(baseY, carpeta);
                }
                else if (recinto.laboratorio)
                {
                    AmueblarLaboratorio(recinto, baseY, carpeta);
                }
                else
                {
                    AmueblarAula(recinto, baseY, carpeta);
                }
            }
        }

        int baldosas = PintarPisosYCielo(raiz.transform);
        int plafones = CrearPlafones(raiz.transform);

        EditorSceneManager.MarkSceneDirty(raiz.scene);
        Selection.activeGameObject = raiz;
        NavMeshAssetManager.instance.StartBakingSurfaces(new Object[] { navegacion });
        Debug.Log("Interior amueblado: " + baldosas + " pisos pintados con cielo raso, " + plafones +
            " plafones; " + omitidos + " muebles no se pusieron para dejar libres personas, fuegos, extintores " +
            "y puertas. Haciendo Bake del NavMesh: cuando termine, guarda la escena (Ctrl+S).");
    }

    // ---------- Secretaría del decanato ----------

    const string nombreSecretaria = "Secretaria";

    static bool EsSecretaria(Recinto recinto, int numeroPiso)
    {
        return numeroPiso == 1 && recinto.nombre == "Aula3";
    }

    // Para una escena que ya tiene Interior: cambia los muebles del Aula 3 de la planta baja por los de la secretaría.
    [MenuItem("FICCT/Convertir Aula 3 en secretaria")]
    static void ConvertirAula3()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Secretaría",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }
        GameObject raiz = GameObject.Find(nombreRaiz);
        Transform piso = raiz != null ? raiz.transform.Find("Piso_1") : null;
        NavMeshSurface navegacion = Object.FindAnyObjectByType<NavMeshSurface>();
        if (piso == null || navegacion == null)
        {
            EditorUtility.DisplayDialog("Secretaría",
                "No hay Interior/Piso_1 o Navegacion. Usa FICCT > Amueblar interior (ya trae la secretaría).",
                "Aceptar");
            return;
        }
        if (piso.Find(nombreSecretaria) != null)
        {
            EditorUtility.DisplayDialog("Secretaría", "La secretaría ya existe. No se cambió nada.", "Aceptar");
            return;
        }

        int grupoUndo = Undo.GetCurrentGroup();
        Transform carpeta = piso.Find("Aula3");
        if (carpeta == null)
        {
            carpeta = Carpeta(nombreSecretaria, piso);
            Undo.RegisterCreatedObjectUndo(carpeta.gameObject, "Convertir Aula 3 en secretaría");
        }
        else
        {
            // Se quitan los pupitres, la pizarra y el escritorio del aula (los generó Amueblar interior).
            for (int i = carpeta.childCount - 1; i >= 0; i--)
            {
                Undo.DestroyObjectImmediate(carpeta.GetChild(i).gameObject);
            }
            Undo.RecordObject(carpeta.gameObject, "Convertir Aula 3 en secretaría");
            carpeta.name = nombreSecretaria;
        }

        CrearMateriales();
        ReunirReservas();
        omitidos = 0;
        AmueblarSecretaria(0f, carpeta);
        foreach (Transform hijo in carpeta)
        {
            Undo.RegisterCreatedObjectUndo(hijo.gameObject, "Convertir Aula 3 en secretaría");
        }

        foreach (Transform baldosa in BaldosasSecretaria())
        {
            MeshRenderer render = baldosa.GetComponentInChildren<MeshRenderer>();
            if (render != null)
            {
                Undo.RecordObject(render, "Convertir Aula 3 en secretaría");
                render.sharedMaterial = pisoOficina;
            }
        }

        Undo.CollapseUndoOperations(grupoUndo);   // un solo Ctrl+Z deshace toda la conversión
        EditorSceneManager.MarkSceneDirty(raiz.scene);
        Selection.activeGameObject = carpeta.gameObject;
        NavMeshAssetManager.instance.StartBakingSurfaces(new Object[] { navegacion });
        Debug.Log("Aula 3 de la planta baja convertida en secretaría (" + omitidos + " muebles omitidos para dejar " +
            "libres personas y puertas). Haciendo Bake del NavMesh: cuando termine, guarda la escena (Ctrl+S).");
    }

    // Sala de 12 x 6 (x 0..12, z 12..18): puerta al pasillo en x 9 y al decanato en x 3 (pared norte).
    static void AmueblarSecretaria(float baseY, Transform padre)
    {
        // Escritorio de la secretaria en el centro: ella se sienta del lado norte, mirando hacia el pasillo.
        Vector3 escritorio = new Vector3(6.5f, baseY, 15.6f);
        if (Libre(escritorio + new Vector3(0f, 0f, 0.2f), 1f, 0.75f))
        {
            Transform grupo = Grupo("Escritorio_Secretaria", escritorio, Quaternion.identity, padre);
            Pieza(grupo, new Vector3(0f, 0.74f, 0f), new Vector3(1.8f, 0.04f, 0.8f), maderaClara);
            Pieza(grupo, new Vector3(-0.88f, 0.36f, 0f), new Vector3(0.04f, 0.72f, 0.76f), maderaClara);
            Pieza(grupo, new Vector3(0.88f, 0.36f, 0f), new Vector3(0.04f, 0.72f, 0.76f), maderaClara);
            Pieza(grupo, new Vector3(0f, 0.45f, -0.38f), new Vector3(1.72f, 0.5f, 0.03f), maderaClara);
            // Computadora: monitor, base y teclado.
            Pieza(grupo, new Vector3(0.3f, 1.02f, -0.15f), new Vector3(0.55f, 0.34f, 0.04f), pantalla);
            Pieza(grupo, new Vector3(0.3f, 0.81f, -0.13f), new Vector3(0.18f, 0.1f, 0.12f), pantalla);
            Pieza(grupo, new Vector3(0.3f, 0.77f, 0.12f), new Vector3(0.45f, 0.02f, 0.15f), pantalla);
            // Papeles a un costado.
            Pieza(grupo, new Vector3(-0.5f, 0.77f, 0.05f), new Vector3(0.3f, 0.03f, 0.22f), meson, false);
            Silla(grupo, new Vector3(0f, 0f, 0.6f), Quaternion.Euler(0f, 180f, 0f));
            Bloqueo(grupo, new Vector3(0f, 0f, 0.2f), new Vector3(1.9f, 1.5f));
        }
        else
        {
            omitidos++;
        }

        // Sala de espera: 4 sillas contra el tabique este, mirando hacia el oeste.
        Vector3 espera = new Vector3(11.5f, baseY, 15f);
        if (Libre(espera, 0.4f, 1.4f))
        {
            Transform grupo = Grupo("Sillas_Espera", espera, Quaternion.LookRotation(Vector3.left), padre);
            foreach (float x in new[] { -1.05f, -0.35f, 0.35f, 1.05f })
            {
                Silla(grupo, new Vector3(x, 0f, 0f), Quaternion.identity);
            }
            Bloqueo(grupo, Vector3.zero, new Vector3(2.6f, 0.7f));
        }
        else
        {
            omitidos++;
        }

        // Archivadores contra la pared del pasillo (es interior: no tapan ventanas).
        Vector3 archivo = new Vector3(2.5f, baseY, 12.37f);
        if (Libre(archivo, 1.45f, 0.25f))
        {
            Transform grupo = Grupo("Archivadores", archivo, Quaternion.identity, padre);
            foreach (float x in new[] { -0.95f, 0f, 0.95f })
            {
                Pieza(grupo, new Vector3(x, 0.65f, 0f), new Vector3(0.9f, 1.3f, 0.5f), archivador);
                foreach (float y in new[] { 0.3f, 0.72f, 1.1f })
                {
                    Pieza(grupo, new Vector3(x, y, 0.26f), new Vector3(0.3f, 0.04f, 0.03f), metal, false);
                }
            }
            Bloqueo(grupo, Vector3.zero, new Vector3(2.9f, 0.5f));
        }
        else
        {
            omitidos++;
        }

        Planta(new Vector3(0.7f, baseY, 17.3f), padre);
        Planta(new Vector3(11.4f, baseY, 17.3f), padre);
        CartelSecretaria(baseY, padre);
    }

    static void Planta(Vector3 posicion, Transform padre)
    {
        if (!Libre(posicion, 0.3f, 0.3f))
        {
            omitidos++;
            return;
        }
        Transform grupo = Grupo("Planta", posicion, Quaternion.identity, padre);
        Pieza(grupo, new Vector3(0f, 0.25f, 0f), new Vector3(0.4f, 0.25f, 0.4f), maceta, true, true,
            PrimitiveType.Cylinder);
        Pieza(grupo, new Vector3(0f, 0.95f, 0f), new Vector3(0.7f, 0.9f, 0.7f), planta, false, true,
            PrimitiveType.Sphere);
        Bloqueo(grupo, Vector3.zero, new Vector3(0.5f, 0.5f));
    }

    // Cartel "SECRETARÍA" sobre la puerta, del lado del pasillo (como el de DECANATO).
    static void CartelSecretaria(float baseY, Transform padre)
    {
        Transform placa = Pieza(padre, Vector3.zero, new Vector3(2.2f, 0.4f, 0.04f), cartel, false, false);
        placa.name = "Cartel_Secretaria";
        placa.position = new Vector3(9f, baseY + 2.45f, 11.87f);

        GameObject objetoTexto = new GameObject("Texto_Secretaria", typeof(RectTransform));
        objetoTexto.transform.SetParent(padre, false);
        // Sin rotación: el texto 3D se lee desde -Z, es decir, desde el pasillo.
        objetoTexto.transform.position = new Vector3(9f, baseY + 2.45f, 11.84f);
        TextMeshPro texto = objetoTexto.AddComponent<TextMeshPro>();
        texto.text = "SECRETARÍA";
        texto.fontSize = 3f;
        texto.fontStyle = FontStyles.Bold;
        texto.alignment = TextAlignmentOptions.Center;
        texto.color = Color.white;
        texto.rectTransform.sizeDelta = new Vector2(2.2f, 0.4f);
    }

    static List<Transform> BaldosasSecretaria()
    {
        List<Transform> baldosas = new List<Transform>();
        Buscar(GameObject.Find("PlantaBaja").transform, "Piso_Edificio", baldosas);
        baldosas.RemoveAll(b => !EsPisoSecretaria(b.position));
        return baldosas;
    }

    static bool EsPisoSecretaria(Vector3 p)
    {
        return p.y < 1f && p.x < 12f && Mathf.Abs(p.z - 15f) < 1f;
    }

    // ---------- Aulas ----------

    static void AmueblarAula(Recinto recinto, float baseY, Transform padre)
    {
        // u: distancia desde la pared de la pizarra hacia el fondo del aula; v: a lo ancho (z).
        float sentido = recinto.xPizarra > recinto.xMin + 6f ? -1f : 1f;
        Quaternion haciaPizarra = Quaternion.LookRotation(new Vector3(-sentido, 0f, 0f));
        Quaternion haciaAlumnos = Quaternion.LookRotation(new Vector3(sentido, 0f, 0f));

        CrearPizarra(recinto, sentido, baseY, padre);

        // Escritorio del docente frente a la pizarra; el docente se sienta mirando a los alumnos.
        Vector3 escritorio = PuntoAula(recinto, sentido, 1.4f, 3f, baseY);
        if (Libre(escritorio, 0.9f, 0.9f))
        {
            Transform grupo = Grupo("Escritorio_Docente", escritorio, haciaAlumnos, padre);
            Pieza(grupo, new Vector3(0f, 0.74f, 0f), new Vector3(1.4f, 0.04f, 0.7f), maderaClara);
            Pieza(grupo, new Vector3(-0.68f, 0.36f, 0f), new Vector3(0.04f, 0.72f, 0.66f), maderaClara);
            Pieza(grupo, new Vector3(0.68f, 0.36f, 0f), new Vector3(0.04f, 0.72f, 0.66f), maderaClara);
            Pieza(grupo, new Vector3(0f, 0.45f, 0.33f), new Vector3(1.32f, 0.5f, 0.03f), maderaClara);
            Silla(grupo, new Vector3(0f, 0f, -0.6f), Quaternion.identity);
            Bloqueo(grupo, new Vector3(0f, 0f, -0.2f), new Vector3(1.5f, 1.4f));
        }
        else
        {
            omitidos++;
        }

        // 4 filas de pupitres en 2 bloques, con un pasillo central y pasillos entre filas.
        float[] filas = { 3f, 5f, 7f, 9f };
        float[] columnas = { 1f, 1.9f, 4.1f, 5f };
        int numero = 1;
        foreach (float u in filas)
        {
            foreach (float v in columnas)
            {
                Vector3 punto = PuntoAula(recinto, sentido, u, v, baseY);
                // La silla queda detrás de la mesa: el centro del conjunto está 0.24 m más al fondo.
                Vector3 centro = punto + new Vector3(sentido * 0.24f, 0f, 0f);
                if (!Libre(centro, 0.5f, 0.35f))
                {
                    omitidos++;
                    continue;
                }
                Transform grupo = Grupo("Pupitre_" + numero++, punto, haciaPizarra, padre);
                Pieza(grupo, new Vector3(0f, 0.76f, 0f), new Vector3(0.65f, 0.04f, 0.45f), maderaClara);
                Pieza(grupo, new Vector3(-0.3f, 0.37f, 0f), new Vector3(0.04f, 0.74f, 0.4f), metal);
                Pieza(grupo, new Vector3(0.3f, 0.37f, 0f), new Vector3(0.04f, 0.74f, 0.4f), metal);
                Silla(grupo, new Vector3(0f, 0f, -0.5f), Quaternion.identity);
                Bloqueo(grupo, new Vector3(0f, 0f, -0.24f), new Vector3(0.7f, 1f));
            }
        }
    }

    static Vector3 PuntoAula(Recinto recinto, float sentido, float u, float v, float baseY)
    {
        return new Vector3(recinto.xPizarra + sentido * u, baseY, recinto.zMin + v);
    }

    // Pizarra verde con marco, colgada del tabique (no de la fachada, que tiene ventanas).
    static void CrearPizarra(Recinto recinto, float sentido, float baseY, Transform padre)
    {
        Vector3 centro = new Vector3(recinto.xPizarra + sentido * 0.125f, baseY + 1.55f, recinto.zMin + 3f);
        Transform grupo = new GameObject("Pizarra").transform;
        grupo.SetParent(padre, false);
        grupo.SetPositionAndRotation(centro, Quaternion.LookRotation(new Vector3(sentido, 0f, 0f)));
        Pieza(grupo, new Vector3(0f, 0f, -0.01f), new Vector3(3.2f, 1.3f, 0.02f), marcoPizarra, false, false);
        Pieza(grupo, new Vector3(0f, 0f, 0.005f), new Vector3(3f, 1.1f, 0.02f), pizarra, false, false);
        // Bandeja para las tizas, debajo de la pizarra.
        Pieza(grupo, new Vector3(0f, -0.62f, 0.03f), new Vector3(3f, 0.03f, 0.07f), marcoPizarra, false, false);
    }

    static void Silla(Transform grupo, Vector3 posicion, Quaternion giro)
    {
        Transform silla = new GameObject("Silla").transform;
        silla.SetParent(grupo, false);
        silla.localPosition = posicion;
        silla.localRotation = giro;
        Pieza(silla, new Vector3(0f, 0.45f, 0f), new Vector3(0.42f, 0.04f, 0.4f), plasticoSilla);
        Pieza(silla, new Vector3(0f, 0.72f, -0.19f), new Vector3(0.42f, 0.45f, 0.03f), plasticoSilla);
        Pieza(silla, new Vector3(-0.19f, 0.22f, 0f), new Vector3(0.03f, 0.44f, 0.36f), metal);
        Pieza(silla, new Vector3(0.19f, 0.22f, 0f), new Vector3(0.03f, 0.44f, 0.36f), metal);
    }

    // ---------- Laboratorio ----------

    static void AmueblarLaboratorio(Recinto recinto, float baseY, Transform padre)
    {
        // Dos filas de mesones blancos (en tramos de 2 m) con taburetes de un solo lado.
        float[] filas = { 1.6f, 3.8f };
        float[] tramos = { 3.2f, 5.4f, 7.6f, 9.8f };
        int numero = 1;
        foreach (float z in filas)
        {
            foreach (float x in tramos)
            {
                Vector3 punto = new Vector3(recinto.xMin + x, baseY, recinto.zMin + z);
                Vector3 centro = punto + new Vector3(0f, 0f, 0.2f);
                if (!Libre(centro, 1f, 0.6f))
                {
                    omitidos++;
                    continue;
                }
                Transform grupo = Grupo("Meson_" + numero++, punto, Quaternion.identity, padre);
                Pieza(grupo, new Vector3(0f, 0.88f, 0f), new Vector3(2f, 0.05f, 0.8f), meson);
                Pieza(grupo, new Vector3(0f, 0.43f, 0f), new Vector3(1.9f, 0.86f, 0.7f), metal);
                foreach (float lado in new[] { -0.5f, 0.5f })
                {
                    Pieza(grupo, new Vector3(lado, 0.6f, 0.65f), new Vector3(0.32f, 0.04f, 0.32f), plasticoSilla);
                    Pieza(grupo, new Vector3(lado, 0.3f, 0.65f), new Vector3(0.05f, 0.6f, 0.05f), metal);
                }
                Bloqueo(grupo, new Vector3(0f, 0f, 0.2f), new Vector3(2f, 1.2f));
            }
        }

        // Estante contra el tabique oeste.
        Vector3 estantePunto = new Vector3(recinto.xMin + 0.35f, baseY, recinto.zMin + 3f);
        if (Libre(estantePunto, 0.25f, 0.9f))
        {
            Transform grupo = Grupo("Estante", estantePunto, Quaternion.identity, padre);
            Pieza(grupo, new Vector3(0f, 1f, 0f), new Vector3(0.45f, 2f, 1.8f), estante);
            Bloqueo(grupo, Vector3.zero, new Vector3(0.45f, 1.8f));
        }
        else
        {
            omitidos++;
        }
    }

    // ---------- Pisos, cielo raso y plafones ----------

    // Pisos de 6 x 6 del edificio: material por objeto (el prefab no cambia) y una placa blanca de cielo raso
    // debajo de la losa de arriba (la cara de abajo de la losa es del mismo material que el piso).
    static int PintarPisosYCielo(Transform raiz)
    {
        Transform carpetaCielo = Carpeta("CieloRaso", raiz);
        int cantidad = 0;
        List<Transform> baldosas = new List<Transform>();
        Buscar(GameObject.Find("PlantaBaja").transform, "Piso_Edificio", baldosas);
        GameObject superiores = GameObject.Find("PisosSuperiores");
        if (superiores != null)
        {
            Buscar(superiores.transform, "Losa", baldosas);
        }

        foreach (Transform baldosa in baldosas)
        {
            Vector3 p = baldosa.position;
            float baseY = Mathf.Round((p.y + 0.1f) / alturaPiso) * alturaPiso;
            bool pasillo = Mathf.Abs(p.z - 9f) < 1f;
            bool escalera = p.x > 24f && Mathf.Abs(p.z - 15f) < 1f;
            bool laboratorio = p.x > 24f && Mathf.Abs(p.z - 3f) < 1f;
            Material material = pasillo || escalera ? pisoPasillo : laboratorio ? pisoLaboratorio
                : EsPisoSecretaria(p) ? pisoOficina : pisoAula;

            MeshRenderer render = baldosa.GetComponentInChildren<MeshRenderer>();
            if (render != null)
            {
                Undo.RecordObject(render, "Amueblar interior");
                render.sharedMaterial = material;
            }

            // Sobre la escalera no va cielo raso: ahí está el hueco de los tramos.
            if (!escalera)
            {
                Transform placa = Pieza(carpetaCielo, Vector3.zero, new Vector3(6f, 0.02f, 6f), cielo, false, false);
                placa.name = "Cielo";
                placa.position = new Vector3(p.x, baseY + alturaCielo, p.z);
            }
            cantidad++;
        }
        return cantidad;
    }

    static void Buscar(Transform raiz, string nombre, List<Transform> lista)
    {
        foreach (Transform hijo in raiz.GetComponentsInChildren<Transform>(true))
        {
            if (hijo.name == nombre && hijo.gameObject.activeInHierarchy)
            {
                lista.Add(hijo);
            }
        }
    }

    // Un plafón (panel de luz) debajo de cada foco de LucesEdificio. Sin collider ni sombras.
    static int CrearPlafones(Transform raiz)
    {
        GameObject luces = GameObject.Find("LucesEdificio");
        if (luces == null)
        {
            return 0;
        }
        Transform carpeta = Carpeta("Plafones", raiz);
        int cantidad = 0;
        foreach (Light luz in luces.GetComponentsInChildren<Light>(true))
        {
            Vector3 p = luz.transform.position;
            // Los focos están a 2.8 m sobre su piso (GeneradorLuces).
            float baseY = Mathf.Round((p.y - 2.8f) / alturaPiso) * alturaPiso;
            Transform panel = Pieza(carpeta, Vector3.zero, new Vector3(1.2f, 0.03f, 0.6f), plafon, false, false);
            panel.name = "Plafon";
            panel.position = new Vector3(p.x, baseY + alturaCielo - 0.025f, p.z);
            cantidad++;
        }
        return cantidad;
    }

    // ---------- Reservas (lo que no se puede tapar) ----------

    static void ReunirReservas()
    {
        reservas = new List<Reserva>();
        foreach (PersonaEvacuando persona in Object.FindObjectsByType<PersonaEvacuando>())
        {
            Reservar(persona.transform.position, 0.7f);
            SerializedProperty rutina = new SerializedObject(persona).FindProperty("puntosRutina");
            for (int i = 0; rutina != null && i < rutina.arraySize; i++)
            {
                Reservar(rutina.GetArrayElementAtIndex(i).vector3Value, 0.7f);
            }
        }
        foreach (Fuego fuego in Object.FindObjectsByType<Fuego>(FindObjectsInactive.Include))
        {
            Reservar(fuego.transform.position, 1.3f);
        }
        foreach (ExtintorRecogible extintor in Object.FindObjectsByType<ExtintorRecogible>(FindObjectsInactive.Include))
        {
            Reservar(extintor.transform.position, 1f);
        }
        foreach (PulsadorAlarma pulsador in Object.FindObjectsByType<PulsadorAlarma>(FindObjectsInactive.Include))
        {
            Reservar(pulsador.transform.position, 1f);
        }
        GameObject jugador = GameObject.Find("Jugador");
        if (jugador != null)
        {
            Reservar(jugador.transform.position, 1.3f);
        }

        // Puertas al pasillo en todos los pisos y la del decanato (planta baja, fachada norte del Aula 3).
        for (int numero = 1; numero <= cantidadPisos; numero++)
        {
            float baseY = (numero - 1) * alturaPiso;
            foreach (Recinto recinto in recintos)
            {
                Reservar(new Vector3(recinto.puerta.x, baseY, recinto.puerta.y), 1.3f);
            }
        }
        Reservar(new Vector3(3f, 0f, 18f), 1.5f);
    }

    static void Reservar(Vector3 punto, float radio)
    {
        reservas.Add(new Reserva { punto = punto, radio = radio });
    }

    // ¿El rectángulo (centro, medio ancho en x y en z) queda lejos de todo lo reservado del mismo piso?
    static bool Libre(Vector3 centro, float medioX, float medioZ)
    {
        foreach (Reserva reserva in reservas)
        {
            if (Mathf.Abs(reserva.punto.y - centro.y) > 1.5f)
            {
                continue;
            }
            float dx = Mathf.Max(Mathf.Abs(reserva.punto.x - centro.x) - medioX, 0f);
            float dz = Mathf.Max(Mathf.Abs(reserva.punto.z - centro.z) - medioZ, 0f);
            if (dx * dx + dz * dz < reserva.radio * reserva.radio)
            {
                return false;
            }
        }
        return true;
    }

    // ---------- Ayudantes ----------

    static Transform Carpeta(string nombre, Transform padre)
    {
        Transform carpeta = new GameObject(nombre).transform;
        carpeta.SetParent(padre, false);
        return carpeta;
    }

    static Transform Grupo(string nombre, Vector3 posicion, Quaternion giro, Transform padre)
    {
        Transform grupo = new GameObject(nombre).transform;
        grupo.SetParent(padre, false);
        grupo.SetPositionAndRotation(posicion, giro);
        return grupo;
    }

    // Cubo decorativo. Los muebles conservan su BoxCollider (el jugador choca con ellos); la pizarra, el cielo
    // raso y los plafones no. Ninguno va en la capa del NavMesh: de eso se encarga Bloqueo.
    static Transform Pieza(Transform padre, Vector3 posicion, Vector3 tamano, Material material,
        bool conCollider = true, bool sombras = true, PrimitiveType tipo = PrimitiveType.Cube)
    {
        GameObject cubo = GameObject.CreatePrimitive(tipo);
        cubo.transform.SetParent(padre, false);
        cubo.transform.localPosition = posicion;
        cubo.transform.localScale = tamano;
        MeshRenderer render = cubo.GetComponent<MeshRenderer>();
        render.sharedMaterial = material;
        if (!sombras)
        {
            render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        if (!conCollider)
        {
            Object.DestroyImmediate(cubo.GetComponent<Collider>());
        }
        return cubo.transform;
    }

    // Volumen "no caminable" del NavMesh que cubre el mueble más el radio de las personas (0.3 m por lado).
    // Así no caminan por encima de mesas y sillas bajas (el NavMesh sube escalones de hasta 0.75 m).
    static void Bloqueo(Transform grupo, Vector3 centro, Vector2 tamano)
    {
        GameObject objeto = new GameObject("Bloqueo_NavMesh");
        objeto.layer = capaEscenario;
        objeto.transform.SetParent(grupo, false);
        NavMeshModifierVolume volumen = objeto.AddComponent<NavMeshModifierVolume>();
        volumen.center = centro + new Vector3(0f, 1f, 0f);
        volumen.size = new Vector3(tamano.x + 0.6f, 2f, tamano.y + 0.6f);
        volumen.area = areaNoCaminable;
    }

    static void CrearMateriales()
    {
        pizarra = Material_("Mat_Pizarra", new Color(0.12f, 0.28f, 0.2f), 0.2f);
        marcoPizarra = Material_("Mat_MarcoPizarra", new Color(0.75f, 0.76f, 0.78f), 0.6f);
        maderaClara = Material_("Mat_MaderaPupitre", new Color(0.72f, 0.55f, 0.36f), 0.3f);
        metal = Material_("Mat_MetalMueble", new Color(0.25f, 0.26f, 0.28f), 0.5f);
        plasticoSilla = Material_("Mat_PlasticoSilla", new Color(0.16f, 0.3f, 0.55f), 0.35f);
        meson = Material_("Mat_Meson", new Color(0.92f, 0.92f, 0.9f), 0.5f);
        estante = Material_("Mat_Estante", new Color(0.55f, 0.4f, 0.25f), 0.25f);
        plafon = Material_("Mat_Plafon", new Color(0.97f, 0.97f, 0.95f), 0.4f);
        cielo = Material_("Mat_CieloRaso", new Color(0.9f, 0.9f, 0.88f), 0.1f);
        pisoAula = Material_("Mat_Piso_Aula", new Color(0.62f, 0.47f, 0.32f), 0.35f);
        pisoPasillo = Material_("Mat_Piso_Pasillo", new Color(0.78f, 0.76f, 0.7f), 0.45f);
        pisoLaboratorio = Material_("Mat_Piso_Laboratorio", new Color(0.82f, 0.84f, 0.85f), 0.5f);
        pisoOficina = Material_("Mat_Piso_Oficina", new Color(0.4f, 0.45f, 0.52f), 0.1f);
        planta = Material_("Mat_Planta", new Color(0.2f, 0.5f, 0.22f), 0.2f);
        maceta = Material_("Mat_Maceta", new Color(0.6f, 0.32f, 0.2f), 0.2f);
        archivador = Material_("Mat_Archivador", new Color(0.62f, 0.64f, 0.66f), 0.45f);
        pantalla = Material_("Mat_Computadora", new Color(0.07f, 0.07f, 0.08f), 0.6f);
        cartel = Material_("Mat_CartelSecretaria", new Color(0.08f, 0.16f, 0.4f), 0.3f);
        AssetDatabase.SaveAssets();
    }

    // Busca el material en Assets/Materiales/Interior o lo crea (copia de Mat_Piso con otro color y brillo).
    static Material Material_(string nombre, Color color, float brillo)
    {
        string ruta = rutaMateriales + "/" + nombre + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (material != null)
        {
            return material;
        }
        if (!AssetDatabase.IsValidFolder(rutaMateriales))
        {
            AssetDatabase.CreateFolder("Assets/Materiales", "Interior");
        }
        Material materialBase = AssetDatabase.LoadAssetAtPath<Material>(rutaMaterialBase);
        material = materialBase != null
            ? new Material(materialBase)
            : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", brillo);
        AssetDatabase.CreateAsset(material, ruta);
        return material;
    }
}
