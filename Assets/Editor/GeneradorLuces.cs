using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramienta de editor: coloca las luces del edificio en los 4 pisos.
// Se usa una sola vez desde el menú FICCT > Generar luces y después se guarda la escena.
//
// - Luces normales (blancas): una por aula/laboratorio/zona de escalera y tres en el pasillo de cada piso.
//   Van dentro del objeto nuevo `LucesEdificio`, que las corta al iniciar la emergencia.
// - Luces de emergencia (rojas): pasillo y escalera de cada piso. Van dentro del `LucesAlarma`
//   que ya existe, que las enciende y las hace latir al iniciar la emergencia.
//
// Todas son focos (Spot) que apuntan hacia abajo desde el techo de cada piso: una luz puntual
// atravesaría la losa e iluminaría también el piso de arriba.
public static class GeneradorLuces
{
    const float alturaPiso = 3f;
    const int cantidadPisos = 4;
    const float alturaLuz = 2.8f;   // justo debajo de la losa del piso de arriba

    static readonly Color colorNormal = new Color(1f, 0.96f, 0.88f);       // blanco cálido
    static readonly Color colorEmergencia = new Color(1f, 0.118f, 0.118f); // el mismo rojo que LuzAlarma_1

    // Centro de cada recinto (x, z), igual en todos los pisos.
    static readonly Vector2[] recintos =
    {
        new Vector2(6, 3), new Vector2(18, 3), new Vector2(30, 3),     // Aula 1 | Aula 2 | Laboratorio
        new Vector2(6, 15), new Vector2(18, 15), new Vector2(30, 14),  // Aula 3 | Aula 4 | Zona escalera
    };
    static readonly string[] nombresRecintos = { "Aula1", "Aula2", "Laboratorio", "Aula3", "Aula4", "Escalera" };

    // Luces del pasillo (z 6..12).
    static readonly float[] pasilloX = { 6, 18, 30 };

    [MenuItem("FICCT/Generar luces")]
    static void Generar()
    {
        // Lo que se crea en modo Play se borra al detener el juego: solo se genera en modo edición.
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Luces",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        // Evita duplicar las luces si el menú se usa dos veces. Nunca borra nada.
        if (GameObject.Find("LucesEdificio") != null)
        {
            EditorUtility.DisplayDialog("Luces",
                "Ya existe un objeto LucesEdificio en la escena. No se generó nada.", "Aceptar");
            return;
        }

        GameObject lucesAlarma = GameObject.Find("LucesAlarma");
        if (lucesAlarma == null)
        {
            EditorUtility.DisplayDialog("Luces",
                "No se encontró el objeto LucesAlarma (dentro de Emergencia). No se generó nada.", "Aceptar");
            return;
        }

        // Luces normales: objeto nuevo con el componente que las corta.
        GameObject raiz = new GameObject("LucesEdificio");
        Undo.RegisterCreatedObjectUndo(raiz, "Generar luces");
        raiz.AddComponent<LucesEdificio>();

        for (int numero = 1; numero <= cantidadPisos; numero++)
        {
            float y = (numero - 1) * alturaPiso + alturaLuz;
            Transform piso = new GameObject("Piso_" + numero).transform;
            piso.SetParent(raiz.transform, false);

            for (int i = 0; i < recintos.Length; i++)
            {
                CrearFoco("Luz_" + nombresRecintos[i], new Vector3(recintos[i].x, y, recintos[i].y),
                    colorNormal, 10f, 8f, piso);
            }
            foreach (float x in pasilloX)
            {
                CrearFoco("Luz_Pasillo", new Vector3(x, y, 9f), colorNormal, 10f, 8f, piso);
            }
        }

        // Luces de emergencia: dentro de LucesAlarma, junto a LuzAlarma_1 y LuzAlarma_2.
        for (int numero = 1; numero <= cantidadPisos; numero++)
        {
            float y = (numero - 1) * alturaPiso + alturaLuz;
            Transform luz;
            luz = CrearFoco("LuzEmergencia_Piso" + numero + "_Pasillo", new Vector3(18f, y, 9f),
                colorEmergencia, 4f, 7f, lucesAlarma.transform);
            Undo.RegisterCreatedObjectUndo(luz.gameObject, "Generar luces");
            luz = CrearFoco("LuzEmergencia_Piso" + numero + "_Escalera", new Vector3(30f, y, 14f),
                colorEmergencia, 4f, 7f, lucesAlarma.transform);
            Undo.RegisterCreatedObjectUndo(luz.gameObject, "Generar luces");
        }

        // Marca la escena como modificada para que Unity pida guardarla.
        EditorSceneManager.MarkSceneDirty(raiz.scene);
        Selection.activeGameObject = raiz;
        Debug.Log("Luces generadas. Agrega LucesEdificio.Cortar al evento de GestorEmergencia y guarda (Ctrl+S).");
    }

    static Transform CrearFoco(string nombre, Vector3 posicion, Color color, float intensidad, float alcance,
        Transform padre)
    {
        GameObject objeto = new GameObject(nombre);
        objeto.transform.SetParent(padre, false);
        // Un foco ilumina hacia su eje Z: girarlo 90° en X lo hace mirar hacia abajo.
        objeto.transform.SetPositionAndRotation(posicion, Quaternion.Euler(90f, 0f, 0f));

        Light luz = objeto.AddComponent<Light>();
        luz.type = LightType.Spot;
        luz.spotAngle = 150f;
        luz.innerSpotAngle = 90f;
        luz.color = color;
        luz.intensity = intensidad;
        luz.range = alcance;
        luz.shadows = LightShadows.None;   // sin sombras: muchas luces con sombra bajan mucho los FPS
        return objeto.transform;
    }
}
