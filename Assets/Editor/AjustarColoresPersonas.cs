using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;


public static class AjustarColoresPersonas
{
    [MenuItem("FICCT/Ajustar colores de personas")]
    static void Ajustar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Colores de personas",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        PersonaEvacuando[] personas = Object.FindObjectsByType<PersonaEvacuando>();
        if (personas.Length == 0)
        {
            EditorUtility.DisplayDialog("Colores de personas",
                "No hay personas en la escena. No se cambió nada.", "Aceptar");
            return;
        }

        // Los materiales de la paleta ya existen: ObtenerMaterial les pone los colores nuevos.
        for (int i = 0; i < MejorarPersonas.pieles.Length; i++)
        {
            MejorarPersonas.Paleta("Mat_Piel_", MejorarPersonas.pieles, i);
        }

        Material camisaDecano = ConstructorMonigote.ObtenerMaterial("Mat_Ropa_Decano", GeneradorOficinaDecano.camisaDecano);
        Material pantalonDecano = ConstructorMonigote.ObtenerMaterial("Mat_Pantalon_Decano",
            GeneradorOficinaDecano.pantalonDecano);

        int cambiadas = 0;
        foreach (PersonaEvacuando persona in personas)
        {
            Transform cuerpo = ConstructorMonigote.Cuerpo(persona);
            if (cuerpo == null)
            {
                continue;
            }

            if (persona.name == "Decano")
            {
                // Piel morena (la de su cabeza y manos no se toca), camisa blanca y pantalón azul.
                Pintar(cuerpo, camisaDecano);
                Pintar(cuerpo.Find("Brazo_Izquierdo"), camisaDecano);
                Pintar(cuerpo.Find("Brazo_Derecho"), camisaDecano);
                Pintar(cuerpo.Find("Pantalon"), pantalonDecano);
            }
            else
            {
                // Misma elección que FICCT > Mejorar personas, ahora solo entre tonos claros.
                Material piel = MejorarPersonas.Paleta("Mat_Piel_", MejorarPersonas.pieles,
                    MejorarPersonas.Semilla(persona.name) / 3);
                Pintar(cuerpo.Find("Cabeza"), piel);
                Pintar(cuerpo.Find("Mano_Izquierda"), piel);
                Pintar(cuerpo.Find("Mano_Derecha"), piel);
            }
            cambiadas++;
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(personas[0].gameObject.scene);
        Debug.Log("Colores ajustados en " + cambiadas + " personas: piel clara y el decano moreno con camisa " +
            "blanca y pantalón azul. Guarda la escena (Ctrl+S).");
    }

    // Cambia el material de una pieza del monigote (si existe), con Undo.
    static void Pintar(Transform pieza, Material material)
    {
        if (pieza == null)
        {
            return;
        }
        Renderer render = pieza.GetComponent<Renderer>();
        if (render == null || render.sharedMaterial == material)
        {
            return;
        }
        Undo.RecordObject(render, "Ajustar colores de personas");
        render.sharedMaterial = material;
    }
}
