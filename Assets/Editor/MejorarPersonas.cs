using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;


public static class MejorarPersonas
{
    // Solo tonos de piel claros: el único moreno es el decano (GeneradorOficinaDecano).
    public static readonly Color[] pieles =
    {
        new Color(0.96f, 0.8f, 0.69f), new Color(0.93f, 0.76f, 0.64f),
        new Color(0.9f, 0.71f, 0.57f), new Color(0.85f, 0.66f, 0.52f),
    };
    static readonly Color[] camisas =
    {
        new Color(0.75f, 0.2f, 0.2f), new Color(0.2f, 0.35f, 0.75f), new Color(0.25f, 0.6f, 0.3f),
        new Color(0.55f, 0.55f, 0.58f), new Color(0.5f, 0.3f, 0.65f), new Color(0.15f, 0.55f, 0.6f),
        new Color(0.9f, 0.9f, 0.88f), new Color(0.5f, 0.15f, 0.2f),
    };
    static readonly Color[] pantalones =
    {
        new Color(0.18f, 0.25f, 0.45f), new Color(0.1f, 0.1f, 0.12f),
        new Color(0.6f, 0.52f, 0.4f), new Color(0.3f, 0.3f, 0.32f),
    };
    static readonly Color[] pelos =
    {
        new Color(0.06f, 0.05f, 0.05f), new Color(0.3f, 0.18f, 0.1f),
        new Color(0.5f, 0.35f, 0.2f), new Color(0.8f, 0.65f, 0.35f),
    };

    [MenuItem("FICCT/Mejorar personas")]
    static void Mejorar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Mejorar personas",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        PersonaEvacuando[] personas = Object.FindObjectsByType<PersonaEvacuando>();
        if (personas.Length == 0)
        {
            EditorUtility.DisplayDialog("Mejorar personas",
                "No hay personas en la escena. Primero usa FICCT > Generar personas.", "Aceptar");
            return;
        }

        int comunes = 0;
        int especiales = 0;
        foreach (PersonaEvacuando persona in personas)
        {
            Transform cuerpo = ConstructorMonigote.Cuerpo(persona);
            if (cuerpo == null)
            {
                Debug.LogWarning(persona.name + " no tiene Cuerpo asignado: se dejó como estaba.");
                continue;
            }

            int semilla = Semilla(persona.name);
            Material pelo = Paleta("Mat_Pelo_", pelos, semilla / 7);
            Transform cabeza = cuerpo.Find("Cabeza");

            if (cabeza != null)
            {
                // Decano o docente: se respeta su piel y su ropa.
                Material piel = cabeza.GetComponent<Renderer>().sharedMaterial;
                bool deTraje = cuerpo.Find("Corbata") != null;
                Material pantalon = deTraje
                    ? ConstructorMonigote.ObtenerMaterial("Mat_Pantalon_Decano", GeneradorOficinaDecano.pantalonDecano)
                    : Paleta("Mat_Pantalon_", pantalones, semilla / 5);
                ConstructorMonigote.Armar(persona, null, piel, pelo, pantalon, null);
                especiales++;
            }
            else
            {
                ConstructorMonigote.Armar(persona,
                    Paleta("Mat_Camisa_", camisas, semilla),
                    Paleta("Mat_Piel_", pieles, semilla / 3),
                    pelo,
                    Paleta("Mat_Pantalon_", pantalones, semilla / 5),
                    null);
                comunes++;
            }
        }

        EditorSceneManager.MarkSceneDirty(personas[0].gameObject.scene);
        Debug.Log("Personas mejoradas: " + comunes + " comunes y " + especiales +
            " con aspecto propio (decano y docentes). Guarda la escena (Ctrl+S).");
    }

    // Material de la paleta según el índice: Mat_Camisa_1, Mat_Camisa_2...
    public static Material Paleta(string prefijo, Color[] colores, int indice)
    {
        int i = Mathf.Abs(indice) % colores.Length;
        return ConstructorMonigote.ObtenerMaterial(prefijo + (i + 1), colores[i]);
    }

    // Un número fijo a partir del nombre (string.GetHashCode puede cambiar entre ejecuciones).
    public static int Semilla(string nombre)
    {
        int valor = 17;
        foreach (char letra in nombre)
        {
            valor = unchecked(valor * 31 + letra);
        }
        return valor & 0x7fffffff;
    }
}
