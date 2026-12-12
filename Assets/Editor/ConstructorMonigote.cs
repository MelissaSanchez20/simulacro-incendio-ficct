using UnityEditor;
using UnityEngine;


public static class ConstructorMonigote
{
    const string rutaMateriales = "Assets/Materiales/Monigotes";
    const string rutaMaterialBase = "Assets/Materiales/Mat_Persona.mat";

    public static Transform Cuerpo(PersonaEvacuando persona)
    {
        return new SerializedObject(persona).FindProperty("cuerpo").objectReferenceValue as Transform;
    }

    // ropa, pantalon o corbata en null = no se cambian / no se agregan.
    public static void Armar(PersonaEvacuando persona, Material ropa, Material piel, Material pelo,
        Material pantalon, Material corbata)
    {
        Transform cuerpo = Cuerpo(persona);
        if (cuerpo == null)
        {
            return;
        }
        Transform raiz = persona.transform;

        // Cuerpo más bajo (1.5 m): con la cabeza la persona mide 1.8 m, como antes.
        Undo.RecordObject(cuerpo, "Armar monigote");
        cuerpo.localPosition = new Vector3(0f, 0.75f, 0f);
        cuerpo.localScale = new Vector3(0.5f, 0.75f, 0.5f);
        if (ropa != null)
        {
            Renderer render = cuerpo.GetComponent<Renderer>();
            Undo.RecordObject(render, "Armar monigote");
            render.sharedMaterial = ropa;
        }

        // Medidas en metros desde los pies de la persona (y hacia arriba, z hacia adelante).
        Transform cabeza = Pieza("Cabeza", PrimitiveType.Sphere, cuerpo, raiz,
            new Vector3(0f, 1.6f, 0f), new Vector3(0.4f, 0.4f, 0.4f), piel);
        Material ojos = ObtenerMaterial("Mat_Ojos", new Color(0.05f, 0.05f, 0.05f));
        Pieza("Ojo_Izquierdo", PrimitiveType.Sphere, cabeza, raiz,
            new Vector3(-0.07f, 1.65f, 0.17f), new Vector3(0.06f, 0.06f, 0.06f), ojos);
        Pieza("Ojo_Derecho", PrimitiveType.Sphere, cabeza, raiz,
            new Vector3(0.07f, 1.65f, 0.17f), new Vector3(0.06f, 0.06f, 0.06f), ojos);
        if (pelo != null)
        {
            // Esfera aplastada sobre la cabeza, un poco hacia atrás para no tapar los ojos.
            Pieza("Pelo", PrimitiveType.Sphere, cabeza, raiz,
                new Vector3(0f, 1.71f, -0.02f), new Vector3(0.43f, 0.25f, 0.43f), pelo);
        }

        // Brazos del color de la ropa (el material del cuerpo) y manos del color de la piel.
        Material materialRopa = cuerpo.GetComponent<Renderer>().sharedMaterial;
        Pieza("Brazo_Izquierdo", PrimitiveType.Capsule, cuerpo, raiz,
            new Vector3(-0.32f, 1f, 0f), new Vector3(0.13f, 0.31f, 0.13f), materialRopa);
        Pieza("Brazo_Derecho", PrimitiveType.Capsule, cuerpo, raiz,
            new Vector3(0.32f, 1f, 0f), new Vector3(0.13f, 0.31f, 0.13f), materialRopa);
        Pieza("Mano_Izquierda", PrimitiveType.Sphere, cuerpo, raiz,
            new Vector3(-0.32f, 0.68f, 0f), new Vector3(0.11f, 0.11f, 0.11f), piel);
        Pieza("Mano_Derecha", PrimitiveType.Sphere, cuerpo, raiz,
            new Vector3(0.32f, 0.68f, 0f), new Vector3(0.11f, 0.11f, 0.11f), piel);

        if (pantalon != null)
        {
            // Un poco más ancho que el cuerpo (0.52 contra 0.5) para que lo tape.
            Pieza("Pantalon", PrimitiveType.Cylinder, cuerpo, raiz,
                new Vector3(0f, 0.38f, 0f), new Vector3(0.52f, 0.38f, 0.52f), pantalon);
        }
        if (corbata != null)
        {
            Pieza("Corbata", PrimitiveType.Cube, cuerpo, raiz,
                new Vector3(0f, 1.2f, 0.255f), new Vector3(0.08f, 0.4f, 0.03f), corbata);
        }
    }

    // Crea una pieza (o devuelve la que ya existe con ese nombre). posicion y tamano van en metros,
    // medidos desde la base de la persona: se pasan al espacio del padre compensando su escala.
    public static Transform Pieza(string nombre, PrimitiveType tipo, Transform padre, Transform raiz,
        Vector3 posicion, Vector3 tamano, Material material)
    {
        Transform existente = padre.Find(nombre);
        if (existente != null)
        {
            return existente;
        }

        GameObject pieza = GameObject.CreatePrimitive(tipo);
        pieza.name = nombre;
        Object.DestroyImmediate(pieza.GetComponent<Collider>());   // decorativa: no debe chocar con nada
        pieza.GetComponent<Renderer>().sharedMaterial = material;
        pieza.transform.SetParent(padre, false);
        pieza.transform.position = raiz.TransformPoint(posicion);
        // lossyScale del padre: compensa la escala no uniforme del cuerpo para que la esfera sea redonda.
        Vector3 escalaPadre = padre.lossyScale;
        pieza.transform.localScale = new Vector3(tamano.x / escalaPadre.x, tamano.y / escalaPadre.y,
            tamano.z / escalaPadre.z);
        Undo.RegisterCreatedObjectUndo(pieza, "Armar monigote");
        return pieza.transform;
    }

    // Busca el material en Assets/Materiales/Monigotes o lo crea (copia de Mat_Persona con otro color).
    public static Material ObtenerMaterial(string nombre, Color color)
    {
        string ruta = rutaMateriales + "/" + nombre + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (material != null)
        {
            // Si el color del código cambió, el material que ya existía se actualiza.
            if (material.GetColor("_BaseColor") != color)
            {
                Undo.RecordObject(material, "Color de material");
                material.SetColor("_BaseColor", color);
                EditorUtility.SetDirty(material);
            }
            return material;
        }
        if (!AssetDatabase.IsValidFolder(rutaMateriales))
        {
            AssetDatabase.CreateFolder("Assets/Materiales", "Monigotes");
        }
        Material materialBase = AssetDatabase.LoadAssetAtPath<Material>(rutaMaterialBase);
        material = materialBase != null
            ? new Material(materialBase)
            : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, ruta);
        return material;
    }
}
