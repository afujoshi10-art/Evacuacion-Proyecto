using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;

public static class PoblarPersonasEdificioActual
{
    const string NombreRaiz = "Edificio_4Pisos";
    const string NombreGrupo = "Personas_Edificio";
    const string RutaPrefab = "Assets/Prefabs/Persona.prefab";

    [MenuItem("Evacuaciones/Poblar Personas en Edificio_4Pisos Actual")]
    public static void Ejecutar()
    {
        GameObject raizGo = GameObject.Find(NombreRaiz);
        if (raizGo == null)
        {
            EditorUtility.DisplayDialog("Evacuaciones", "No existe Edificio_4Pisos en la escena activa.", "Entendido");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefab) == null)
        {
            EditorUtility.DisplayDialog("Evacuaciones", "Falta " + RutaPrefab + ". Ejecuta primero Evacuaciones > Crear Prefab Persona.", "Entendido");
            return;
        }

        Transform raiz = raizGo.transform;
        Transform punto = raiz.Find("PuntoEncuentro");
        if (punto == null)
        {
            EditorUtility.DisplayDialog("Evacuaciones", "No se encontró Edificio_4Pisos/PuntoEncuentro. No puedo poblar sin el punto de encuentro.", "Entendido");
            return;
        }

        ControladorPrimeraPersona jugador = Object.FindAnyObjectByType<ControladorPrimeraPersona>();
        Transform jugadorTf = jugador != null ? jugador.transform : null;

        Undo.RegisterFullObjectHierarchyUndo(raiz.gameObject, "Poblar personas");

        Transform viejo = raiz.Find(NombreGrupo);
        if (viejo != null) Undo.DestroyObjectImmediate(viejo.gameObject);

        List<PersonaEvacuando> personas = PobladorPersonas.PoblarPersonas(raiz, punto, jugadorTf);
        if (personas.Count == 0)
        {
            EditorUtility.DisplayDialog("Evacuaciones", "No se creó ninguna persona. Revisa la consola.", "Entendido");
            return;
        }

        PobladorPersonas.ConfigurarYHornearNavMesh(raiz);
        ConectarPersonasAlarma(personas);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[Evacuaciones] " + personas.Count + " personas pobladas en Edificio_4Pisos.");
        EditorUtility.DisplayDialog("Evacuaciones", "Se crearon " + personas.Count + " personas con NavMesh, se horneó el NavMesh y se conectaron a la alarma. Guarda la escena (Ctrl+S).", "Entendido");
    }

    static void ConectarPersonasAlarma(List<PersonaEvacuando> personas)
    {
        GestorEmergencia gestor = Object.FindAnyObjectByType<GestorEmergencia>();
        if (gestor == null) return;

        SerializedObject so = new SerializedObject(gestor);
        SerializedProperty propEvento = so.FindProperty("alIniciarEmergencia");
        SerializedProperty calls = propEvento != null ? propEvento.FindPropertyRelative("m_PersistentCalls.m_Calls") : null;
        if (calls != null)
        {
            for (int i = calls.arraySize - 1; i >= 0; i--)
            {
                Object t = calls.GetArrayElementAtIndex(i).FindPropertyRelative("m_Target")?.objectReferenceValue;
                if (t == null || t is PersonaEvacuando) calls.DeleteArrayElementAtIndex(i);
            }
            so.ApplyModifiedProperties();
        }

        FieldInfo field = typeof(GestorEmergencia).GetField("alIniciarEmergencia", BindingFlags.NonPublic | BindingFlags.Instance);
        if (field != null && field.GetValue(gestor) is UnityEvent evento)
        {
            foreach (PersonaEvacuando p in personas) UnityEventTools.AddVoidPersistentListener(evento, p.Evacuar);
            EditorUtility.SetDirty(gestor);
        }
    }
}
