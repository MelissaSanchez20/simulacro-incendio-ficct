using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramienta de editor para la etapa 14: genera la build de Windows con un clic.
// Menú FICCT > Build Windows. El ejecutable queda en Builds/Windows/SimulacroFICCT.exe
// (la carpeta Builds está en .gitignore: la build no se sube al repositorio).
public static class BuildWindows
{
    const string escena = "Assets/Scenes/Escenario.unity";
    const string rutaEjecutable = "Builds/Windows/SimulacroFICCT.exe";

    [MenuItem("FICCT/Build Windows")]
    static void Construir()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Build",
                "Detén el modo Play (botón ■ de arriba) y vuelve a usar el menú.", "Aceptar");
            return;
        }

        // La build usa la escena guardada en disco: si hay cambios sin guardar, se pregunta antes.
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        BuildPlayerOptions opciones = new BuildPlayerOptions
        {
            scenes = new[] { escena },
            locationPathName = rutaEjecutable,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };

        BuildReport reporte = BuildPipeline.BuildPlayer(opciones);
        BuildSummary resumen = reporte.summary;

        if (resumen.result == BuildResult.Succeeded)
        {
            float megas = resumen.totalSize / (1024f * 1024f);
            Debug.Log("Build lista: " + rutaEjecutable + " (" + megas.ToString("0") + " MB, " +
                resumen.totalTime.TotalSeconds.ToString("0") + " s).");
            // Abre la carpeta en el Explorador de Windows.
            EditorUtility.RevealInFinder(rutaEjecutable);
        }
        else
        {
            Debug.LogError("La build falló (" + resumen.result + ", " + resumen.totalErrors +
                " error(es)). Revisa los mensajes en rojo de la Console.");
        }
    }
}
