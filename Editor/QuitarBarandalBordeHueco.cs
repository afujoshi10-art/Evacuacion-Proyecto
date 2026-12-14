using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Borra Barandal_P4_BordeHueco (y sus postes, barra media y pasamanos) de la escena abierta.
public static class QuitarBarandalBordeHueco
{
    const string Nombre = "Barandal_P4_BordeHueco";

    [MenuItem("Evacuaciones/Quitar Barandal_P4_BordeHueco de la escena")]
    public static void Ejecutar()
    {
        int borrados = 0;
        Transform[] todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Transform t in todos)
        {
            if (t == null || t.name != Nombre) continue;
            GameObject go = t.gameObject;
            if (PrefabUtility.IsPartOfPrefabInstance(go))
            {
                GameObject raiz = PrefabUtility.GetOutermostPrefabInstanceRoot(go);
                PrefabUtility.UnpackPrefabInstance(raiz, PrefabUnpackMode.Completely, InteractionMode.UserAction);
            }
            Undo.DestroyObjectImmediate(go);
            borrados++;
        }

        if (borrados > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        string msg = borrados > 0
            ? $"Se eliminó {Nombre} ({borrados}). Guarda la escena (Ctrl+S)."
            : $"No se encontró {Nombre} en la escena abierta.";
        Debug.Log("[Evacuaciones] " + msg);
        EditorUtility.DisplayDialog("Evacuaciones", msg, "Entendido");
    }
}
