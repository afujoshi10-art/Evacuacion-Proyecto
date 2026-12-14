using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

public static class CrearPrefabPersona
{
    const string RutaPrefab = "Assets/Prefabs/Persona.prefab";

    [MenuItem("Evacuaciones/Crear Prefab Persona")]
    public static void Crear()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            AssetDatabase.CreateFolder("Assets", "Prefabs");

        GameObject raiz = new GameObject("Persona");
        try
        {
            raiz.AddComponent<NavMeshAgent>();
            raiz.AddComponent<PersonaEvacuando>();

            // Cápsula de referencia (PobladorPersonas la oculta y pone el modelo Minecraft)
            GameObject cuerpo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            cuerpo.name = "Cuerpo";
            cuerpo.transform.SetParent(raiz.transform, false);
            cuerpo.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            cuerpo.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(raiz, RutaPrefab, out bool ok);
            if (ok && prefab != null)
                Debug.Log($"[Evacuaciones] Prefab creado en {RutaPrefab}");
            else
                Debug.LogError($"[Evacuaciones] No se pudo guardar {RutaPrefab}");
        }
        finally
        {
            Object.DestroyImmediate(raiz);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }
}
