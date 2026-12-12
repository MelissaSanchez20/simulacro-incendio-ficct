using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramienta de editor para la etapa 13 (balance).
// Junta en un solo lugar los valores que deciden qué tan difícil es la partida y los aplica
// a los objetos de la escena (como si se cambiaran a mano en el Inspector).
// Para probar otro balance: cambiar las constantes de abajo, usar el menú y guardar la escena.
public static class AplicarBalance
{
    // Daño por humo de pie con el humo al máximo (agachado se recibe la cuarta parte).
    const float danoHumoPorSegundo = 3.5f;
    // Velocidad de las personas heridas cuando siguen al jugador (m/s).
    const float velocidadHerida = 2.6f;
    // Tiempo para terminar el simulacro desde que suena la alarma (s).
    const float tiempoLimite = 360f;

    [MenuItem("FICCT/Aplicar balance")]
    static void Aplicar()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Balance",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        int cambios = 0;

        foreach (DanoPorHumo dano in Object.FindObjectsByType<DanoPorHumo>())
        {
            cambios += Escribir(dano, "danoPorSegundo", danoHumoPorSegundo);
        }

        foreach (PersonaEvacuando persona in Object.FindObjectsByType<PersonaEvacuando>())
        {
            if (persona.EsHerida)
            {
                cambios += Escribir(persona, "velocidadHerida", velocidadHerida);
            }
        }

        foreach (PantallaResultados pantalla in Object.FindObjectsByType<PantallaResultados>())
        {
            cambios += Escribir(pantalla, "tiempoLimite", tiempoLimite);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Balance aplicado en " + cambios + " componente(s): humo " + danoHumoPorSegundo + "/s, heridas " +
            velocidadHerida + " m/s, límite " + tiempoLimite + " s. Guarda la escena (Ctrl+S).");
    }

    // Campos privados [SerializeField]: se escriben con SerializedObject, como lo haría el Inspector.
    static int Escribir(Object componente, string campo, float valor)
    {
        SerializedObject datos = new SerializedObject(componente);
        datos.FindProperty(campo).floatValue = valor;
        datos.ApplyModifiedProperties();
        return 1;
    }
}
