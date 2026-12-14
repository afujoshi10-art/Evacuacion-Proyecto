using System.Collections.Generic;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Crea el punto de encuentro exterior, configura el NavMeshSurface del edificio completo
/// y reparte 24 personas con NavMesh en los 5 niveles (Planta Baja + 4 pisos),
/// con rutinas previas por aulas/pasillos, velocidades/rutas variadas y personas desorientadas.
/// </summary>
public static class PobladorPersonas
{
    const float PasoPiso = 3.70f;
    const string RutaPrefabPersona = "Assets/Prefabs/Persona.prefab";

    public enum TipoSkinMinecraft
    {
        Normal,
        VegetaMorado,
        DinoVerde,
        HotDog
    }

    struct ConfigPersona
    {
        public string nombre;
        public Vector3 posInicial;
        public Vector3[] rutina;
        public PersonaEvacuando.ComportamientoAlarma comportamiento;
        public float velRutina;
        public float velEvacuacion;
        public Vector3[] rutaAlterna;
        public Color color;
        public TipoSkinMinecraft skin;
        public bool sentado;
    }

    public static Transform CrearZonaEncuentro(Transform raizEdificio, Material matPatio)
    {
        // Patio exterior Sur (Z: -10..0, X: 0..82) para que el NavMesh cubra hasta el punto de encuentro
        GameObject piso = GameObject.CreatePrimitive(PrimitiveType.Cube);
        piso.name = "Patio_Encuentro_Exterior";
        piso.transform.SetParent(raizEdificio, false);
        piso.transform.localPosition = new Vector3(41.0f, -0.10f, -5.0f);
        piso.transform.localScale = new Vector3(82.6f, 0.20f, 10.0f);
        if (matPatio != null && piso.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = matPatio;

        GameObject punto = new GameObject("PuntoEncuentro");
        punto.transform.SetParent(raizEdificio, false);
        punto.transform.localPosition = new Vector3(38.0f, 0.0f, -6.5f);

        // Señalización visual del Punto de Encuentro (disco verde en el suelo + letrero)
        GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pad.name = "Marcador_Zona_Segura";
        pad.transform.SetParent(punto.transform, false);
        pad.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        pad.transform.localScale = new Vector3(5.5f, 0.02f, 5.5f);
        if (pad.TryGetComponent<Collider>(out var c)) Object.DestroyImmediate(c);
        Material matVerde = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materiales/Mat_Salida.mat");
        if (matVerde != null && pad.TryGetComponent<Renderer>(out var rp)) rp.sharedMaterial = matVerde;

        GameObject poste = GameObject.CreatePrimitive(PrimitiveType.Cube);
        poste.name = "Poste_PuntoEncuentro";
        poste.transform.SetParent(punto.transform, false);
        poste.transform.localPosition = new Vector3(0f, 1.35f, -2.5f);
        poste.transform.localScale = new Vector3(0.14f, 2.7f, 0.14f);

        GameObject lbl = new GameObject("Letrero_PuntoEncuentro");
        lbl.transform.SetParent(punto.transform, false);
        lbl.transform.localPosition = new Vector3(0f, 2.85f, -2.5f);
        TextMeshPro tmp = lbl.AddComponent<TextMeshPro>();
        tmp.text = "PUNTO DE ENCUENTRO";
        tmp.fontSize = 4.2f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.10f, 0.72f, 0.28f);
        tmp.rectTransform.sizeDelta = new Vector2(8f, 1.8f);

        return punto.transform;
    }

    public static NavMeshSurface ConfigurarYHornearNavMesh(Transform raizEdificio)
    {
        GameObject navObj = GameObject.Find("Navegacion");
        if (navObj == null)
        {
            navObj = new GameObject("Navegacion");
            Undo.RegisterCreatedObjectUndo(navObj, "Crear Navegacion");
        }
        navObj.transform.SetParent(raizEdificio, false);
        navObj.transform.localPosition = Vector3.zero;

        NavMeshSurface surface = navObj.GetComponent<NavMeshSurface>();
        if (surface == null) surface = navObj.AddComponent<NavMeshSurface>();

        surface.agentTypeID = 0;
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        EditorUtility.SetDirty(surface);
        return surface;
    }

    public static List<PersonaEvacuando> PoblarPersonas(Transform raizEdificio, Transform puntoEncuentro, Transform jugador)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaPrefabPersona);
        List<PersonaEvacuando> creadas = new List<PersonaEvacuando>();
        if (prefab == null)
        {
            Debug.LogWarning($"[Evacuaciones] No se encontró {RutaPrefabPersona}");
            return creadas;
        }

        GameObject grupo = new GameObject("Personas_Edificio");
        grupo.transform.SetParent(raizEdificio, false);

        // Excluir las cápsulas de las personas al hornear el NavMesh para no perforar el suelo
        NavMeshModifier mod = grupo.AddComponent<NavMeshModifier>();
        mod.overrideArea = false;
        mod.ignoreFromBuild = true;
        mod.applyToChildren = true;

        ConfigPersona[] lista = AgregarAlumnosExamen(Definir24Personas());
        for (int i = 0; i < lista.Length; i++)
        {
            ConfigPersona cfg = lista[i];
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, grupo.transform);
            inst.name = cfg.nombre;
            inst.transform.localPosition = cfg.posInicial;

            PersonaEvacuando comp = inst.GetComponent<PersonaEvacuando>();
            if (comp == null) continue;

            // Apariencia estilo Minecraft (bloques, cabeza con cara, brazos y piernas articulados)
            Transform modeloMc = ConstruirModeloHumano(inst.transform, cfg.color, i);

            // Variar ligeramente la inclinación/escala en el offset del punto de encuentro
            float ang = (i / (float)lista.Length) * Mathf.PI * 2f;
            float rad = 1.6f + (i % 3) * 1.1f;
            Vector3 offset = new Vector3(Mathf.Cos(ang) * rad, 0f, Mathf.Sin(ang) * rad);

            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("cuerpo").objectReferenceValue = modeloMc;
            so.FindProperty("puntoEncuentro").objectReferenceValue = puntoEncuentro;
            if (jugador != null) so.FindProperty("jugador").objectReferenceValue = jugador;
            so.FindProperty("velocidadRutina").floatValue = cfg.velRutina;
            so.FindProperty("velocidadEvacuacion").floatValue = cfg.velEvacuacion;
            so.FindProperty("comportamientoAlarma").enumValueIndex = (int)cfg.comportamiento;
            so.FindProperty("offsetEncuentro").vector3Value = offset;
            so.FindProperty("tiempoEsperaMin").floatValue = 0.6f + (i % 3) * 0.4f;
            so.FindProperty("tiempoEsperaMax").floatValue = 1.8f + (i % 4) * 0.5f;
            so.FindProperty("usarColorPersonalizado").boolValue = true;
            so.FindProperty("colorPersona").colorValue = cfg.color;
            SerializedProperty pSentado = so.FindProperty("sentadoExamen");
            if (pSentado != null) pSentado.boolValue = cfg.sentado;

            SerializedProperty pRutina = so.FindProperty("puntosRutina");
            pRutina.arraySize = cfg.rutina.Length;
            for (int r = 0; r < cfg.rutina.Length; r++)
                pRutina.GetArrayElementAtIndex(r).vector3Value = cfg.rutina[r];

            SerializedProperty pAlt = so.FindProperty("puntosEvacuacionIntermedios");
            if (cfg.rutaAlterna != null && cfg.rutaAlterna.Length > 0)
            {
                pAlt.arraySize = cfg.rutaAlterna.Length;
                for (int a = 0; a < cfg.rutaAlterna.Length; a++)
                    pAlt.GetArrayElementAtIndex(a).vector3Value = cfg.rutaAlterna[a];
            }
            else
            {
                pAlt.arraySize = 0;
            }
            so.ApplyModifiedProperties();

            if (inst.TryGetComponent<NavMeshAgent>(out var agente))
            {
                SerializedObject soAg = new SerializedObject(agente);
                soAg.FindProperty("avoidancePriority").intValue = 30 + (i % 40);
                soAg.ApplyModifiedProperties();
            }

            creadas.Add(comp);
        }

        return creadas;
    }

    // =========================================================================
    // PERSONAJES ESTILO MINECRAFT (proporciones 1px = 0.05625 m, altura total 1.8 m)
    // =========================================================================
    static readonly Color[] pielesMc =
    {
        new Color(0.96f, 0.76f, 0.58f), new Color(0.88f, 0.66f, 0.47f),
        new Color(0.72f, 0.50f, 0.34f), new Color(0.55f, 0.37f, 0.25f)
    };
    static readonly Color[] pelosMc =
    {
        new Color(0.25f, 0.15f, 0.09f), new Color(0.08f, 0.07f, 0.07f),
        new Color(0.85f, 0.68f, 0.30f), new Color(0.62f, 0.25f, 0.12f), new Color(0.38f, 0.24f, 0.14f)
    };
    static readonly Color[] pantalonesMc =
    {
        new Color(0.20f, 0.24f, 0.55f), new Color(0.18f, 0.18f, 0.22f),
        new Color(0.35f, 0.28f, 0.20f), new Color(0.28f, 0.30f, 0.34f)
    };

    static Material MaterialMc(Color c, float emision = 0f)
    {
        const string carpeta = "Assets/Materiales/Personas";
        if (!AssetDatabase.IsValidFolder(carpeta))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materiales")) AssetDatabase.CreateFolder("Assets", "Materiales");
            AssetDatabase.CreateFolder("Assets/Materiales", "Personas");
        }
        string ruta = $"{carpeta}/Mc_{ColorUtility.ToHtmlStringRGB(c)}{(emision > 0f ? "_E" : "")}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat != null) return mat;

        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        mat = new Material(sh);
        mat.color = c;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
        if (emision > 0f && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", c * emision);
        }
        AssetDatabase.CreateAsset(mat, ruta);
        return mat;
    }

    static GameObject BloqueMc(string nombre, Transform padre, Vector3 pos, Vector3 tam, Color color, float emision = 0f)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = tam;
        Collider col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        go.GetComponent<Renderer>().sharedMaterial = MaterialMc(color, emision);
        return go;
    }

    static Transform PivoteMc(string nombre, Transform padre, Vector3 pos)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(padre, false);
        g.transform.localPosition = pos;
        return g.transform;
    }

    static Transform ConstruirModeloMinecraft(Transform persona, Color traje, int indice, TipoSkinMinecraft skin)
    {
        // Oculta la cápsula original (se conserva su collider)
        Transform capsula = persona.Find("Cuerpo");
        if (capsula != null && capsula.TryGetComponent<MeshRenderer>(out var mr)) mr.enabled = false;

        Transform antiguo = persona.Find("Modelo_Minecraft");
        if (antiguo != null) Object.DestroyImmediate(antiguo.gameObject);

        bool esMorado = skin == TipoSkinMinecraft.VegetaMorado || (skin == TipoSkinMinecraft.Normal && traje.b > 0.65f && traje.r > 0.4f && traje.g < 0.4f);
        if (esMorado) skin = TipoSkinMinecraft.VegetaMorado;

        const float p = 0.05625f;
        Transform modelo = PivoteMc("Modelo_Minecraft", persona, Vector3.zero);
        Transform piernaIzq = PivoteMc("Pierna_Izq", modelo, new Vector3(-0.1125f, 12 * p, 0f));
        Transform piernaDer = PivoteMc("Pierna_Der", modelo, new Vector3(0.1125f, 12 * p, 0f));
        Transform brazoIzq = PivoteMc("Brazo_Izq", modelo, new Vector3(-6 * p, 24 * p, 0f));
        Transform brazoDer = PivoteMc("Brazo_Der", modelo, new Vector3(6 * p, 24 * p, 0f));
        Transform cabeza = PivoteMc("Cabeza", modelo, new Vector3(0f, 28 * p, 0f));

        switch (skin)
        {
            case TipoSkinMinecraft.VegetaMorado:
                ConstruirSkinVegetaMorado(modelo, cabeza, brazoIzq, brazoDer, piernaIzq, piernaDer, p);
                break;
            case TipoSkinMinecraft.DinoVerde:
                ConstruirSkinDinoVerde(modelo, cabeza, brazoIzq, brazoDer, piernaIzq, piernaDer, p, indice);
                break;
            case TipoSkinMinecraft.HotDog:
                ConstruirSkinHotDog(modelo, cabeza, brazoIzq, brazoDer, piernaIzq, piernaDer, p);
                break;
            default:
                ConstruirSkinNormal(modelo, cabeza, brazoIzq, brazoDer, piernaIzq, piernaDer, p, traje, indice);
                break;
        }

        AnimacionMinecraft anim = modelo.gameObject.AddComponent<AnimacionMinecraft>();
        SerializedObject soAnim = new SerializedObject(anim);
        soAnim.FindProperty("brazoIzq").objectReferenceValue = brazoIzq;
        soAnim.FindProperty("brazoDer").objectReferenceValue = brazoDer;
        soAnim.FindProperty("piernaIzq").objectReferenceValue = piernaIzq;
        soAnim.FindProperty("piernaDer").objectReferenceValue = piernaDer;
        soAnim.ApplyModifiedPropertiesWithoutUndo();

        return modelo;
    }

    // =========================================================================
    // PERSONAS REALISTAS (formas redondeadas: cápsulas y esferas, ~1.75 m)
    // Muslo + pantorrilla + zapato, pelvis, torso, hombros, cuello, cabeza con
    // cara (ojos, nariz, boca, orejas), pelo variado, brazos con manos y mochila.
    // Las extremidades cuelgan de pivotes animados por AnimacionMinecraft.
    // =========================================================================
    static GameObject ParteHumana(PrimitiveType tipo, string nombre, Transform padre, Vector3 pos, Vector3 escala, Color color, Vector3 rot = default)
    {
        GameObject go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(rot);
        go.transform.localScale = escala;
        Collider col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        go.GetComponent<Renderer>().sharedMaterial = MaterialMc(color);
        return go;
    }

    static Transform ConstruirModeloHumano(Transform persona, Color camisa, int indice)
    {
        Transform capsula = persona.Find("Cuerpo");
        if (capsula != null && capsula.TryGetComponent<MeshRenderer>(out var mr)) mr.enabled = false;
        foreach (string viejo in new[] { "Modelo_Minecraft", "Modelo_Humano" })
        {
            Transform t = persona.Find(viejo);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        Color piel = pielesMc[indice % pielesMc.Length];
        Color pelo = pelosMc[(indice * 3 + 1) % pelosMc.Length];
        Color pantalon = pantalonesMc[(indice + 2) % pantalonesMc.Length];
        Color zapato = indice % 3 == 0 ? new Color(0.92f, 0.92f, 0.94f) : new Color(0.12f, 0.11f, 0.11f);
        Color camisaOsc = Color.Lerp(camisa, Color.black, 0.25f);
        Color pielOsc = Color.Lerp(piel, Color.black, 0.12f);
        bool mangaLarga = indice % 2 == 0;
        int estiloPelo = indice % 4; // 0 corto, 1 largo, 2 moño, 3 rapado
        float escala = 0.94f + (indice % 5) * 0.03f; // estaturas variadas

        Transform modelo = PivoteMc("Modelo_Humano", persona, Vector3.zero);
        modelo.localScale = Vector3.one * escala;

        // Piernas
        Transform piernaIzq = PivoteMc("Pierna_Izq", modelo, new Vector3(-0.1f, 0.92f, 0f));
        Transform piernaDer = PivoteMc("Pierna_Der", modelo, new Vector3(0.1f, 0.92f, 0f));
        foreach (Transform pierna in new[] { piernaIzq, piernaDer })
        {
            ParteHumana(PrimitiveType.Capsule, "Muslo", pierna, new Vector3(0f, -0.22f, 0f), new Vector3(0.15f, 0.23f, 0.15f), pantalon);
            ParteHumana(PrimitiveType.Capsule, "Pantorrilla", pierna, new Vector3(0f, -0.62f, 0f), new Vector3(0.12f, 0.21f, 0.12f), pantalon);
            ParteHumana(PrimitiveType.Sphere, "Zapato", pierna, new Vector3(0f, -0.87f, 0.05f), new Vector3(0.12f, 0.08f, 0.26f), zapato);
        }

        // Tronco
        ParteHumana(PrimitiveType.Sphere, "Pelvis", modelo, new Vector3(0f, 0.95f, 0f), new Vector3(0.34f, 0.16f, 0.21f), pantalon);
        ParteHumana(PrimitiveType.Cylinder, "Cinturon", modelo, new Vector3(0f, 1.0f, 0f), new Vector3(0.33f, 0.018f, 0.21f), new Color(0.15f, 0.1f, 0.07f));
        ParteHumana(PrimitiveType.Capsule, "Torso", modelo, new Vector3(0f, 1.23f, 0f), new Vector3(0.35f, 0.29f, 0.22f), camisa);
        ParteHumana(PrimitiveType.Sphere, "Hombros", modelo, new Vector3(0f, 1.41f, 0f), new Vector3(0.45f, 0.14f, 0.22f), camisa);
        ParteHumana(PrimitiveType.Capsule, "Cuello", modelo, new Vector3(0f, 1.54f, 0f), new Vector3(0.09f, 0.06f, 0.09f), piel);
        if (indice % 3 != 2)
        {
            ParteHumana(PrimitiveType.Cube, "Mochila", modelo, new Vector3(0f, 1.24f, -0.16f), new Vector3(0.27f, 0.34f, 0.12f), camisaOsc);
            ParteHumana(PrimitiveType.Capsule, "Mochila_Tapa", modelo, new Vector3(0f, 1.41f, -0.16f), new Vector3(0.27f, 0.05f, 0.12f), camisaOsc, new Vector3(0f, 0f, 90f));
        }

        // Brazos
        Transform brazoIzq = PivoteMc("Brazo_Izq", modelo, new Vector3(-0.23f, 1.43f, 0f));
        Transform brazoDer = PivoteMc("Brazo_Der", modelo, new Vector3(0.23f, 1.43f, 0f));
        foreach (Transform brazo in new[] { brazoIzq, brazoDer })
        {
            ParteHumana(PrimitiveType.Capsule, "Brazo_Superior", brazo, new Vector3(0f, -0.15f, 0f), new Vector3(0.1f, 0.16f, 0.1f), camisa);
            ParteHumana(PrimitiveType.Capsule, "Antebrazo", brazo, new Vector3(0f, -0.43f, 0.01f), new Vector3(0.085f, 0.14f, 0.085f), mangaLarga ? camisa : piel);
            ParteHumana(PrimitiveType.Sphere, "Mano", brazo, new Vector3(0f, -0.6f, 0.01f), new Vector3(0.075f, 0.1f, 0.055f), piel);
        }

        // Cabeza y cara (mirando a +Z)
        Transform cabeza = PivoteMc("Cabeza", modelo, new Vector3(0f, 1.6f, 0f));
        ParteHumana(PrimitiveType.Sphere, "Craneo", cabeza, new Vector3(0f, 0.12f, 0f), new Vector3(0.2f, 0.25f, 0.23f), piel);
        ParteHumana(PrimitiveType.Sphere, "Menton", cabeza, new Vector3(0f, 0.04f, 0.04f), new Vector3(0.14f, 0.1f, 0.13f), piel);
        ParteHumana(PrimitiveType.Sphere, "Oreja_Izq", cabeza, new Vector3(-0.1f, 0.12f, 0f), new Vector3(0.03f, 0.06f, 0.045f), pielOsc);
        ParteHumana(PrimitiveType.Sphere, "Oreja_Der", cabeza, new Vector3(0.1f, 0.12f, 0f), new Vector3(0.03f, 0.06f, 0.045f), pielOsc);
        foreach (float sx in new[] { -1f, 1f })
        {
            ParteHumana(PrimitiveType.Sphere, sx < 0 ? "Ojo_Izq" : "Ojo_Der", cabeza, new Vector3(sx * 0.042f, 0.145f, 0.1f), new Vector3(0.036f, 0.026f, 0.02f), Color.white);
            ParteHumana(PrimitiveType.Sphere, sx < 0 ? "Pupila_Izq" : "Pupila_Der", cabeza, new Vector3(sx * 0.042f, 0.145f, 0.11f), new Vector3(0.016f, 0.016f, 0.008f), new Color(0.18f, 0.11f, 0.06f));
            ParteHumana(PrimitiveType.Capsule, sx < 0 ? "Ceja_Izq" : "Ceja_Der", cabeza, new Vector3(sx * 0.044f, 0.175f, 0.106f), new Vector3(0.008f, 0.02f, 0.006f), pelo, new Vector3(0f, 0f, 90f));
        }
        ParteHumana(PrimitiveType.Sphere, "Nariz", cabeza, new Vector3(0f, 0.11f, 0.117f), new Vector3(0.028f, 0.045f, 0.035f), pielOsc);
        ParteHumana(PrimitiveType.Capsule, "Boca", cabeza, new Vector3(0f, 0.06f, 0.104f), new Vector3(0.011f, 0.024f, 0.008f), new Color(0.6f, 0.28f, 0.26f), new Vector3(0f, 0f, 90f));

        // Pelo
        if (estiloPelo == 3)
            ParteHumana(PrimitiveType.Sphere, "Pelo_Rapado", cabeza, new Vector3(0f, 0.17f, -0.015f), new Vector3(0.205f, 0.19f, 0.225f), pelo);
        else
            ParteHumana(PrimitiveType.Sphere, "Pelo", cabeza, new Vector3(0f, 0.175f, -0.02f), new Vector3(0.222f, 0.2f, 0.235f), pelo);
        if (estiloPelo == 1)
            ParteHumana(PrimitiveType.Capsule, "Pelo_Largo", cabeza, new Vector3(0f, 0.02f, -0.075f), new Vector3(0.2f, 0.15f, 0.09f), pelo);
        else if (estiloPelo == 2)
            ParteHumana(PrimitiveType.Sphere, "Pelo_Mono", cabeza, new Vector3(0f, 0.25f, -0.1f), new Vector3(0.09f, 0.09f, 0.09f), pelo);

        AnimacionMinecraft anim = modelo.gameObject.AddComponent<AnimacionMinecraft>();
        SerializedObject soAnim = new SerializedObject(anim);
        soAnim.FindProperty("brazoIzq").objectReferenceValue = brazoIzq;
        soAnim.FindProperty("brazoDer").objectReferenceValue = brazoDer;
        soAnim.FindProperty("piernaIzq").objectReferenceValue = piernaIzq;
        soAnim.FindProperty("piernaDer").objectReferenceValue = piernaDer;
        soAnim.FindProperty("amplitud").floatValue = 28f;
        soAnim.ApplyModifiedPropertiesWithoutUndo();
        return modelo;
    }

    static void ConstruirCaraHumana(Transform cabeza, Color piel, Color colorOjo, float p, float zOffset = 0f, bool sonrisaBlanca = false)
    {
        float zc = (4.08f * p) + zOffset;
        BloqueMc("Ojo_Blanco_Izq", cabeza, new Vector3(-1.9f * p, 0.4f * p, zc), new Vector3(1.8f * p, 1.2f * p, 0.25f * p), Color.white);
        BloqueMc("Ojo_Blanco_Der", cabeza, new Vector3(1.9f * p, 0.4f * p, zc), new Vector3(1.8f * p, 1.2f * p, 0.25f * p), Color.white);
        BloqueMc("Pupila_Izq", cabeza, new Vector3(-1.4f * p, 0.4f * p, zc + 0.01f), new Vector3(0.95f * p, 1.2f * p, 0.25f * p), colorOjo);
        BloqueMc("Pupila_Der", cabeza, new Vector3(1.4f * p, 0.4f * p, zc + 0.01f), new Vector3(0.95f * p, 1.2f * p, 0.25f * p), colorOjo);
        if (!sonrisaBlanca)
            BloqueMc("Nariz", cabeza, new Vector3(0f, -0.9f * p, zc), new Vector3(1.0f * p, 1.0f * p, 0.25f * p), Color.Lerp(piel, Color.black, 0.18f));
        Color cBoca = sonrisaBlanca ? new Color(0.96f, 0.96f, 0.98f) : new Color(0.45f, 0.18f, 0.16f);
        BloqueMc("Boca", cabeza, new Vector3(0f, -2.5f * p, zc), new Vector3(2.8f * p, 0.8f * p, 0.25f * p), cBoca);
    }

    static void ConstruirSkinNormal(Transform modelo, Transform cabeza, Transform brazoIzq, Transform brazoDer, Transform piernaIzq, Transform piernaDer, float p, Color traje, int indice)
    {
        Color piel = pielesMc[indice % pielesMc.Length];
        Color pelo = pelosMc[(indice * 3 + 1) % pelosMc.Length];
        Color pantalon = pantalonesMc[(indice * 2) % pantalonesMc.Length];
        Color trajeOscuro = Color.Lerp(traje, Color.black, 0.28f);
        Color acento = Color.Lerp(traje, Color.white, 0.55f);
        Color zapatos = new Color(0.20f, 0.17f, 0.15f);

        foreach (Transform pierna in new[] { piernaIzq, piernaDer })
        {
            BloqueMc("Pantalon", pierna, new Vector3(0f, -6 * p, 0f), new Vector3(4 * p, 12 * p, 4 * p), pantalon);
            BloqueMc("Zapato", pierna, new Vector3(0f, -10.5f * p, 0.004f), new Vector3(4.1f * p, 3 * p, 4.2f * p), zapatos);
        }

        BloqueMc("Torso", modelo, new Vector3(0f, 18 * p, 0f), new Vector3(8 * p, 12 * p, 4 * p), traje);
        BloqueMc("Panel_Pecho", modelo, new Vector3(0f, 19.5f * p, 2.05f * p), new Vector3(4.5f * p, 8 * p, 0.3f * p), acento);
        BloqueMc("Cinturon", modelo, new Vector3(0f, 12.8f * p, 0f), new Vector3(8.3f * p, 1.4f * p, 4.3f * p), trajeOscuro);

        foreach (Transform brazo in new[] { brazoIzq, brazoDer })
        {
            BloqueMc("Manga", brazo, new Vector3(0f, -4.5f * p, 0f), new Vector3(4 * p, 9 * p, 4 * p), traje);
            BloqueMc("Mano", brazo, new Vector3(0f, -10.5f * p, 0f), new Vector3(4.1f * p, 3 * p, 4.1f * p), piel);
        }

        BloqueMc("Craneo", cabeza, Vector3.zero, new Vector3(8 * p, 8 * p, 8 * p), piel);
        BloqueMc("Pelo_Superior", cabeza, new Vector3(0f, 4.3f * p, 0f), new Vector3(8.6f * p, 1.8f * p, 8.6f * p), pelo);
        BloqueMc("Pelo_Trasero", cabeza, new Vector3(0f, 0.6f * p, -4.1f * p), new Vector3(8.6f * p, 7.4f * p, 1.0f * p), pelo);
        BloqueMc("Pelo_Lado_Izq", cabeza, new Vector3(-4.1f * p, 1.8f * p, 0f), new Vector3(1.0f * p, 5.0f * p, 8.6f * p), pelo);
        BloqueMc("Pelo_Lado_Der", cabeza, new Vector3(4.1f * p, 1.8f * p, 0f), new Vector3(1.0f * p, 5.0f * p, 8.6f * p), pelo);
        BloqueMc("Flequillo", cabeza, new Vector3(0f, 3.0f * p, 4.1f * p), new Vector3(8.6f * p, 1.6f * p, 1.0f * p), pelo);
        ConstruirCaraHumana(cabeza, piel, new Color(0.15f, 0.20f, 0.55f), p);
    }

    // FOTO 1: Personaje morado tal cual la foto (armadura morada/blanca/dorada, scouter morado y espada de diamante)
    static void ConstruirSkinVegetaMorado(Transform modelo, Transform cabeza, Transform brazoIzq, Transform brazoDer, Transform piernaIzq, Transform piernaDer, float p)
    {
        Color morado = new Color(0.49f, 0.09f, 0.62f);
        Color moradoOscuro = new Color(0.32f, 0.05f, 0.44f);
        Color blanco = new Color(0.93f, 0.94f, 0.96f);
        Color grisArmadura = new Color(0.58f, 0.60f, 0.66f);
        Color dorado = new Color(0.96f, 0.67f, 0.16f);
        Color piel = new Color(0.98f, 0.77f, 0.56f);
        Color pelo = new Color(0.16f, 0.11f, 0.09f);
        Color scouter = new Color(0.46f, 0.05f, 0.48f);

        // Piernas: mallas moradas + botas blancas con detalle gris
        foreach (Transform pierna in new[] { piernaIzq, piernaDer })
        {
            BloqueMc("Malla_Morada", pierna, new Vector3(0f, -4.0f * p, 0f), new Vector3(4 * p, 8.0f * p, 4 * p), morado);
            BloqueMc("Bota_Borde", pierna, new Vector3(0f, -8.6f * p, 0f), new Vector3(4.1f * p, 1.2f * p, 4.1f * p), grisArmadura);
            BloqueMc("Bota_Blanca", pierna, new Vector3(0f, -10.5f * p, 0.004f), new Vector3(4.15f * p, 2.8f * p, 4.2f * p), blanco);
        }

        // Torso: traje morado + peto blanco + líneas grises + hombreras doradas + abdomen dorado
        BloqueMc("Torso_Morado", modelo, new Vector3(0f, 18 * p, 0f), new Vector3(8 * p, 12 * p, 4 * p), morado);
        // Peto blanco frontal y trasero
        BloqueMc("Peto_Blanco_Front", modelo, new Vector3(0f, 20.3f * p, 2.04f * p), new Vector3(5.0f * p, 6.2f * p, 0.22f * p), blanco);
        BloqueMc("Peto_Gris_Front", modelo, new Vector3(0f, 19.6f * p, 2.12f * p), new Vector3(3.4f * p, 4.2f * p, 0.12f * p), grisArmadura);
        BloqueMc("Peto_Centro_Front", modelo, new Vector3(0f, 19.5f * p, 2.17f * p), new Vector3(2.0f * p, 3.8f * p, 0.10f * p), blanco);
        BloqueMc("Peto_Blanco_Back", modelo, new Vector3(0f, 20.5f * p, -2.04f * p), new Vector3(5.2f * p, 6.2f * p, 0.22f * p), blanco);
        BloqueMc("Peto_Gris_Back", modelo, new Vector3(0f, 20.5f * p, -2.12f * p), new Vector3(2.8f * p, 5.0f * p, 0.12f * p), grisArmadura);

        // Hombreras doradas características arriba del pecho/hombros (como en la foto)
        BloqueMc("Hombrera_Izq", modelo, new Vector3(-3.3f * p, 23.2f * p, 0f), new Vector3(2.8f * p, 1.8f * p, 4.45f * p), dorado);
        BloqueMc("Hombrera_Der", modelo, new Vector3(3.3f * p, 23.2f * p, 0f), new Vector3(2.8f * p, 1.8f * p, 4.45f * p), dorado);
        // Placa abdominal/cintura dorada adelante y atrás + cinturón
        BloqueMc("Cinturon_Base", modelo, new Vector3(0f, 13.5f * p, 0f), new Vector3(8.2f * p, 2.0f * p, 4.2f * p), moradoOscuro);
        BloqueMc("Fajilla_Dorada_Front", modelo, new Vector3(0f, 14.5f * p, 2.08f * p), new Vector3(3.2f * p, 4.5f * p, 0.24f * p), dorado);
        BloqueMc("Fajilla_Dorada_Back", modelo, new Vector3(0f, 14.5f * p, -2.08f * p), new Vector3(3.0f * p, 4.5f * p, 0.24f * p), dorado);

        // Brazos: manga morada arriba + guantes blancos largos
        foreach (Transform brazo in new[] { brazoIzq, brazoDer })
        {
            BloqueMc("Manga_Morada", brazo, new Vector3(0f, -3.0f * p, 0f), new Vector3(4 * p, 6.0f * p, 4 * p), morado);
            BloqueMc("Guante_Borde", brazo, new Vector3(0f, -6.5f * p, 0f), new Vector3(4.12f * p, 1.2f * p, 4.12f * p), grisArmadura);
            BloqueMc("Guante_Blanco", brazo, new Vector3(0f, -9.5f * p, 0f), new Vector3(4.15f * p, 5.0f * p, 4.15f * p), blanco);
        }

        // Cabeza Vegeta: entradas en V, pelo en punta, scouter morado + oído blanco, sonrisa blanca
        BloqueMc("Craneo", cabeza, Vector3.zero, new Vector3(8 * p, 8 * p, 8 * p), piel);
        BloqueMc("Pelo_Top", cabeza, new Vector3(0f, 4.4f * p, -0.2f * p), new Vector3(8.5f * p, 1.8f * p, 8.5f * p), pelo);
        BloqueMc("Pelo_Pico_Izq", cabeza, new Vector3(-2.4f * p, 5.3f * p, -0.5f * p), new Vector3(2.6f * p, 1.4f * p, 5.0f * p), pelo);
        BloqueMc("Pelo_Pico_Der", cabeza, new Vector3(2.4f * p, 5.3f * p, -0.5f * p), new Vector3(2.6f * p, 1.4f * p, 5.0f * p), pelo);
        BloqueMc("Pelo_Trasero", cabeza, new Vector3(0f, 0.5f * p, -4.15f * p), new Vector3(8.6f * p, 7.6f * p, 1.0f * p), pelo);
        BloqueMc("Pelo_Lado_Izq", cabeza, new Vector3(-4.12f * p, 1.8f * p, -0.5f * p), new Vector3(0.95f * p, 5.4f * p, 7.6f * p), pelo);
        BloqueMc("Pelo_Lado_Der", cabeza, new Vector3(4.12f * p, 1.8f * p, -0.5f * p), new Vector3(0.95f * p, 5.4f * p, 7.6f * p), pelo);
        BloqueMc("Flequillo_Centro", cabeza, new Vector3(0f, 2.7f * p, 4.1f * p), new Vector3(2.2f * p, 2.4f * p, 0.9f * p), pelo);
        BloqueMc("Ceja_Izq", cabeza, new Vector3(-1.9f * p, 1.5f * p, 4.12f * p), new Vector3(2.2f * p, 0.6f * p, 0.25f * p), Color.black);
        BloqueMc("Ceja_Der", cabeza, new Vector3(1.9f * p, 1.5f * p, 4.12f * p), new Vector3(2.2f * p, 0.6f * p, 0.25f * p), Color.black);

        ConstruirCaraHumana(cabeza, piel, new Color(0.10f, 0.10f, 0.12f), p, 0f, true);

        // Scouter morado sobre el ojo derecho de Vegeta (izquierda al mirarlo de frente) + receptor en el lateral
        BloqueMc("Scouter_Visor", cabeza, new Vector3(-2.1f * p, 0.35f * p, 4.48f * p), new Vector3(3.4f * p, 1.9f * p, 0.30f * p), scouter, 0.22f);
        BloqueMc("Scouter_Oido", cabeza, new Vector3(-4.25f * p, 0.35f * p, 1.6f * p), new Vector3(0.55f * p, 2.1f * p, 4.6f * p), blanco);

        // Espada de diamante en la mano derecha (conservada tal cual)
        Transform espada = PivoteMc("Espada_Diamante", brazoDer, new Vector3(0f, -10.5f * p, 2.5f * p));
        espada.localRotation = Quaternion.Euler(-70f, 0f, 0f);
        Color diamante = new Color(0.20f, 0.85f, 0.80f);
        BloqueMc("Hoja", espada, new Vector3(0f, 0f, 0.30f), new Vector3(0.05f, 0.09f, 0.55f), diamante, 0.4f);
        BloqueMc("Guarda", espada, new Vector3(0f, 0f, -0.01f), new Vector3(0.05f, 0.22f, 0.05f), new Color(0.12f, 0.30f, 0.30f));
        BloqueMc("Mango", espada, new Vector3(0f, 0f, -0.10f), new Vector3(0.05f, 0.05f, 0.15f), new Color(0.42f, 0.27f, 0.12f));
    }

    // FOTO 2: Disfraz verde de dinosaurio/cocodrilo con cara humana visible dentro de la boca abierta
    static void ConstruirSkinDinoVerde(Transform modelo, Transform cabeza, Transform brazoIzq, Transform brazoDer, Transform piernaIzq, Transform piernaDer, float p, int indice)
    {
        Color verde = new Color(0.47f, 0.71f, 0.22f);
        Color verdeOsc = new Color(0.32f, 0.52f, 0.14f);
        Color crema = new Color(0.88f, 0.93f, 0.76f);
        Color rubor = new Color(0.92f, 0.36f, 0.28f);
        Color blanco = new Color(0.96f, 0.97f, 0.95f);
        Color piel = pielesMc[indice % pielesMc.Length];

        // Piernas verdes con rayas verde oscuro + garras blancas en los pies
        foreach (Transform pierna in new[] { piernaIzq, piernaDer })
        {
            BloqueMc("Pierna_Verde", pierna, new Vector3(0f, -6 * p, 0f), new Vector3(4 * p, 12 * p, 4 * p), verde);
            BloqueMc("Raya_P1", pierna, new Vector3(0f, -3.5f * p, 0f), new Vector3(4.1f * p, 1.3f * p, 4.1f * p), verdeOsc);
            BloqueMc("Raya_P2", pierna, new Vector3(0f, -7.5f * p, 0f), new Vector3(4.1f * p, 1.3f * p, 4.1f * p), verdeOsc);
            BloqueMc("Garra_1", pierna, new Vector3(-1.2f * p, -11.1f * p, 2.15f * p), new Vector3(0.9f * p, 1.8f * p, 0.5f * p), blanco);
            BloqueMc("Garra_2", pierna, new Vector3(1.2f * p, -11.1f * p, 2.15f * p), new Vector3(0.9f * p, 1.8f * p, 0.5f * p), blanco);
        }

        // Torso verde con panza rayada crema, espinas atrás y cola
        BloqueMc("Torso_Dino", modelo, new Vector3(0f, 18 * p, 0f), new Vector3(8 * p, 12 * p, 4 * p), verde);
        BloqueMc("Panza_Crema", modelo, new Vector3(0f, 17.8f * p, 2.04f * p), new Vector3(5.6f * p, 10.2f * p, 0.20f * p), crema);
        for (int r = 0; r < 4; r++)
        {
            BloqueMc($"Panza_Raya_{r}", modelo, new Vector3(0f, (14.2f + r * 2.4f) * p, 2.12f * p), new Vector3(5.6f * p, 0.65f * p, 0.14f * p), verdeOsc);
        }
        // Espinas dorsales blancas en la espalda + cola
        for (int e = 0; e < 3; e++)
        {
            BloqueMc($"Espina_Espalda_{e}", modelo, new Vector3(0f, (21.5f - e * 3.0f) * p, -2.5f * p), new Vector3(1.6f * p, 1.5f * p, 1.2f * p), crema);
        }
        BloqueMc("Cola_Base", modelo, new Vector3(0f, 12.6f * p, -3.5f * p), new Vector3(3.4f * p, 3.0f * p, 3.4f * p), verde);
        BloqueMc("Cola_Punta", modelo, new Vector3(0f, 11.4f * p, -5.8f * p), new Vector3(2.2f * p, 2.0f * p, 2.4f * p), verdeOsc);

        // Brazos verdes con franjas
        foreach (Transform brazo in new[] { brazoIzq, brazoDer })
        {
            BloqueMc("Brazo_Verde", brazo, new Vector3(0f, -6 * p, 0f), new Vector3(4 * p, 12 * p, 4 * p), verde);
            BloqueMc("Raya_B1", brazo, new Vector3(0f, -4.0f * p, 0f), new Vector3(4.1f * p, 1.2f * p, 4.1f * p), verdeOsc);
            BloqueMc("Raya_B2", brazo, new Vector3(0f, -8.0f * p, 0f), new Vector3(4.1f * p, 1.2f * p, 4.1f * p), verdeOsc);
        }

        // Cabeza: CARA DE PERSONA adentro + capucha de dinosaurio verde con dientes, ojos de dino, mejillas rojas y cresta
        BloqueMc("Craneo_Humano", cabeza, new Vector3(0f, -0.2f * p, -0.1f * p), new Vector3(7.6f * p, 7.6f * p, 7.6f * p), piel);
        ConstruirCaraHumana(cabeza, piel, new Color(0.16f, 0.22f, 0.50f), p, -0.25f * p);

        // Capucha verde rodeando atrás, lados y hocico arriba
        BloqueMc("Capucha_Nuca", cabeza, new Vector3(0f, 0f, -4.15f * p), new Vector3(8.8f * p, 8.8f * p, 1.2f * p), verde);
        BloqueMc("Capucha_Izq", cabeza, new Vector3(-4.15f * p, 0f, -0.3f * p), new Vector3(1.1f * p, 8.8f * p, 8.4f * p), verde);
        BloqueMc("Capucha_Der", cabeza, new Vector3(4.15f * p, 0f, -0.3f * p), new Vector3(1.1f * p, 8.8f * p, 8.4f * p), verde);
        BloqueMc("Capucha_Hocico_Sup", cabeza, new Vector3(0f, 3.6f * p, 0.8f * p), new Vector3(8.8f * p, 2.2f * p, 9.8f * p), verde);
        BloqueMc("Capucha_Menton", cabeza, new Vector3(0f, -3.7f * p, 1.2f * p), new Vector3(8.6f * p, 1.3f * p, 8.8f * p), verde);

        // Dientes blancos en mandíbula superior e inferior
        BloqueMc("Diente_Sup_I", cabeza, new Vector3(-2.6f * p, 2.1f * p, 5.15f * p), new Vector3(1.1f * p, 1.1f * p, 0.9f * p), blanco);
        BloqueMc("Diente_Sup_D", cabeza, new Vector3(2.6f * p, 2.1f * p, 5.15f * p), new Vector3(1.1f * p, 1.1f * p, 0.9f * p), blanco);
        BloqueMc("Diente_Inf_I", cabeza, new Vector3(-2.6f * p, -2.7f * p, 5.05f * p), new Vector3(1.1f * p, 0.9f * p, 0.9f * p), blanco);
        BloqueMc("Diente_Inf_D", cabeza, new Vector3(2.6f * p, -2.7f * p, 5.05f * p), new Vector3(1.1f * p, 0.9f * p, 0.9f * p), blanco);

        // Ojos de dinosaurio + mejillas rojas a los lados de la capucha (como en la foto 2)
        BloqueMc("Dino_Ojo_I", cabeza, new Vector3(-4.5f * p, 2.9f * p, 1.6f * p), new Vector3(0.7f * p, 1.8f * p, 1.8f * p), blanco);
        BloqueMc("Dino_Pup_I", cabeza, new Vector3(-4.65f * p, 2.9f * p, 1.8f * p), new Vector3(0.5f * p, 1.1f * p, 1.0f * p), new Color(0.08f, 0.14f, 0.08f));
        BloqueMc("Dino_Rubor_I", cabeza, new Vector3(-4.5f * p, 1.3f * p, 1.6f * p), new Vector3(0.6f * p, 1.0f * p, 1.6f * p), rubor);

        BloqueMc("Dino_Ojo_D", cabeza, new Vector3(4.5f * p, 2.9f * p, 1.6f * p), new Vector3(0.7f * p, 1.8f * p, 1.8f * p), blanco);
        BloqueMc("Dino_Pup_D", cabeza, new Vector3(4.65f * p, 2.9f * p, 1.8f * p), new Vector3(0.5f * p, 1.1f * p, 1.0f * p), new Color(0.08f, 0.14f, 0.08f));
        BloqueMc("Dino_Rubor_D", cabeza, new Vector3(4.5f * p, 1.3f * p, 1.6f * p), new Vector3(0.6f * p, 1.0f * p, 1.6f * p), rubor);

        // Cresta blanca sobre la capucha del dinosaurio
        BloqueMc("Dino_Cresta_Top", cabeza, new Vector3(0f, 5.1f * p, 0.2f * p), new Vector3(1.8f * p, 1.2f * p, 6.2f * p), crema);
        BloqueMc("Dino_Cresta_Nuca", cabeza, new Vector3(0f, 1.2f * p, -4.8f * p), new Vector3(1.6f * p, 5.0f * p, 1.1f * p), crema);
    }

    // FOTO 3: Skin Hot Dog exacta (pan beige, salchicha roja continua por cabeza/torso/piernas y zigzag de mostaza amarilla)
    static void ConstruirSkinHotDog(Transform modelo, Transform cabeza, Transform brazoIzq, Transform brazoDer, Transform piernaIzq, Transform piernaDer, float p)
    {
        Color pan = new Color(0.90f, 0.76f, 0.50f);
        Color panBorde = new Color(0.83f, 0.67f, 0.41f);
        Color salchicha = new Color(0.85f, 0.22f, 0.16f);
        Color salchichaOsc = new Color(0.73f, 0.16f, 0.11f);
        Color mostaza = new Color(0.97f, 0.86f, 0.14f);
        Color oscuro = new Color(0.11f, 0.15f, 0.21f);

        // Piernas color pan + salchicha continua al centro con gotas de mostaza
        BloqueMc("Pan_PI", piernaIzq, new Vector3(0f, -6 * p, 0f), new Vector3(4 * p, 12 * p, 4 * p), pan);
        BloqueMc("Pan_PD", piernaDer, new Vector3(0f, -6 * p, 0f), new Vector3(4 * p, 12 * p, 4 * p), pan);
        BloqueMc("Salchicha_PI", piernaIzq, new Vector3(0.9f * p, -5.5f * p, 2.04f * p), new Vector3(2.2f * p, 11.0f * p, 0.20f * p), salchicha);
        BloqueMc("Salchicha_PD", piernaDer, new Vector3(-0.9f * p, -5.5f * p, 2.04f * p), new Vector3(2.2f * p, 11.0f * p, 0.20f * p), salchicha);
        BloqueMc("Mostaza_PI_1", piernaIzq, new Vector3(1.1f * p, -2.5f * p, 2.15f * p), new Vector3(1.1f * p, 3.0f * p, 0.12f * p), mostaza);
        BloqueMc("Mostaza_PD_1", piernaDer, new Vector3(-1.1f * p, -6.5f * p, 2.15f * p), new Vector3(1.1f * p, 3.5f * p, 0.12f * p), mostaza);

        // Torso: pan beige + lomo pan tostado atrás + salchicha roja frontal + zigzag mostaza amarilla
        BloqueMc("Torso_Pan", modelo, new Vector3(0f, 18 * p, 0f), new Vector3(8 * p, 12 * p, 4 * p), pan);
        BloqueMc("Pan_Espalda", modelo, new Vector3(0f, 18 * p, -2.03f * p), new Vector3(5.0f * p, 12 * p, 0.14f * p), panBorde);
        BloqueMc("Salchicha_Torso", modelo, new Vector3(0f, 18 * p, 2.04f * p), new Vector3(4.6f * p, 12 * p, 0.22f * p), salchicha);

        // Zigzag continuo de mostaza amarilla sobre el torso
        float[] zigX = { -0.7f, 0.7f, -0.6f, 0.7f, -0.5f };
        for (int z = 0; z < zigX.Length; z++)
        {
            BloqueMc($"Mostaza_T_{z}", modelo, new Vector3(zigX[z] * p, (22.8f - z * 2.4f) * p, 2.16f * p), new Vector3(1.5f * p, 2.6f * p, 0.12f * p), mostaza);
        }

        // Brazos color pan
        foreach (Transform brazo in new[] { brazoIzq, brazoDer })
        {
            BloqueMc("Brazo_Pan", brazo, new Vector3(0f, -6 * p, 0f), new Vector3(4 * p, 12 * p, 4 * p), pan);
            BloqueMc("Brazo_Sombra", brazo, new Vector3(0f, -6 * p, 2.02f * p), new Vector3(3.4f * p, 11.4f * p, 0.10f * p), panBorde);
        }

        // Cabeza: pan + salchicha roja en el centro + mostaza arriba + 2 ojitos negros + boca/cinta oscura
        BloqueMc("Cabeza_Pan", cabeza, Vector3.zero, new Vector3(8 * p, 8 * p, 8 * p), pan);
        BloqueMc("Cabeza_Salchicha", cabeza, new Vector3(0f, 0f, 4.04f * p), new Vector3(4.6f * p, 8 * p, 0.24f * p), salchicha);
        BloqueMc("Cabeza_Tope_Salch", cabeza, new Vector3(0f, 4.05f * p, 0f), new Vector3(4.6f * p, 0.24f * p, 8 * p), salchichaOsc);
        BloqueMc("Mostaza_Frente", cabeza, new Vector3(0.4f * p, 2.6f * p, 4.18f * p), new Vector3(1.4f * p, 2.8f * p, 0.14f * p), mostaza);
        BloqueMc("Mostaza_Barbilla", cabeza, new Vector3(-0.6f * p, -2.2f * p, 4.18f * p), new Vector3(1.4f * p, 3.2f * p, 0.14f * p), mostaza);

        // Dos ojitos negros cuadrados + franja oscura debajo (igual a la foto 3)
        BloqueMc("HD_Ojo_I", cabeza, new Vector3(-1.35f * p, 1.3f * p, 4.22f * p), new Vector3(1.0f * p, 1.0f * p, 0.16f * p), oscuro);
        BloqueMc("HD_Ojo_D", cabeza, new Vector3(1.35f * p, 1.3f * p, 4.22f * p), new Vector3(1.0f * p, 1.0f * p, 0.16f * p), oscuro);
        BloqueMc("HD_Boca_Cinta", cabeza, new Vector3(0f, 0.1f * p, 4.22f * p), new Vector3(4.8f * p, 0.85f * p, 0.16f * p), oscuro);
    }

    // Compañeros rindiendo examen, sentados en las sillas con paleta del Salón Auditorio (4° piso).
    // Las coordenadas coinciden con las filas de MobiliarioEdificio (z = 4.0 + fila * 1.85).
    static ConfigPersona[] AgregarAlumnosExamen(ConfigPersona[] baseLista)
    {
        float y4 = 4f * PasoPiso;
        Vector2[] asientos =
        {
            new Vector2(4.4f, 5.85f), new Vector2(6.8f, 5.85f), new Vector2(12.2f, 5.85f),
            new Vector2(5.2f, 7.7f), new Vector2(14.6f, 7.7f),
            new Vector2(6.0f, 9.55f), new Vector2(11.4f, 9.55f),
            new Vector2(13.0f, 11.4f),
            new Vector2(4.4f, 13.25f), new Vector2(12.2f, 13.25f),
            new Vector2(7.6f, 15.1f), new Vector2(13.8f, 15.1f)
        };
        Color[] ropa =
        {
            new Color(0.20f, 0.35f, 0.70f), new Color(0.75f, 0.20f, 0.20f), new Color(0.20f, 0.55f, 0.35f),
            new Color(0.85f, 0.85f, 0.85f), new Color(0.15f, 0.15f, 0.18f), new Color(0.55f, 0.30f, 0.60f)
        };

        List<ConfigPersona> lista = new List<ConfigPersona>(baseLista);
        for (int i = 0; i < asientos.Length; i++)
        {
            Vector3 p = new Vector3(asientos[i].x, y4, asientos[i].y);
            lista.Add(new ConfigPersona
            {
                nombre = $"Alumno_{i + 1:00}_P4_Examen",
                posInicial = p,
                rutina = new[] { p },
                // Uno se queda paralizado de miedo (hay que guiarlo); el resto evacúa
                comportamiento = i == 7 ? PersonaEvacuando.ComportamientoAlarma.QuietaHastaGuia
                                        : PersonaEvacuando.ComportamientoAlarma.EvacuacionDirecta,
                velRutina = 1.5f,
                velEvacuacion = 3.8f + (i % 4) * 0.35f,
                color = ropa[i % ropa.Length],
                sentado = true
            });
        }
        return lista.ToArray();
    }

    static ConfigPersona[] Definir24Personas()
    {
        float y0 = 0f;
        float y1 = PasoPiso;        // 3.70
        float y2 = 2f * PasoPiso;   // 7.40
        float y3 = 3f * PasoPiso;   // 11.10
        float y4 = 4f * PasoPiso;   // 14.80

        Color azul = new Color(0.18f, 0.42f, 0.82f);
        Color verde = new Color(0.18f, 0.62f, 0.42f);
        Color celeste = new Color(0.20f, 0.65f, 0.78f);
        Color gris = new Color(0.38f, 0.42f, 0.48f);
        Color morado = new Color(0.48f, 0.30f, 0.72f);
        Color alerta = new Color(0.95f, 0.55f, 0.12f);

        return new ConfigPersona[]
        {
            // ================= PLANTA BAJA (4 personas) =================
            new ConfigPersona {
                nombre = "Persona_01_PB_Biblioteca",
                posInicial = new Vector3(52.0f, y0, 11.5f),
                rutina = new[] { new Vector3(52.0f, y0, 11.5f), new Vector3(54.0f, y0, 5.5f), new Vector3(40.5f, y0, 5.5f), new Vector3(40.5f, y0, 11.0f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.EvacuacionDirecta,
                velRutina = 1.9f, velEvacuacion = 4.6f, color = azul
            },
            new ConfigPersona {
                nombre = "Persona_02_PB_SalaMaestro",
                posInicial = new Vector3(22.0f, y0, 14.2f),
                rutina = new[] { new Vector3(22.0f, y0, 14.2f), new Vector3(26.2f, y0, 12.2f), new Vector3(14.0f, y0, 11.2f), new Vector3(9.6f, y0, 15.0f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.RutaAlterna,
                rutaAlterna = new[] { new Vector3(14.0f, y0, 4.0f), new Vector3(24.0f, y0, -2.0f) },
                velRutina = 2.2f, velEvacuacion = 3.8f, color = verde, skin = TipoSkinMinecraft.DinoVerde
            },
            new ConfigPersona {
                nombre = "Persona_03_PB_PasilloEste",
                posInicial = new Vector3(68.5f, y0, 5.0f),
                rutina = new[] { new Vector3(68.5f, y0, 5.0f), new Vector3(68.9f, y0, 11.5f), new Vector3(74.0f, y0, 16.5f), new Vector3(78.5f, y0, 11.5f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.RutaAlterna,
                rutaAlterna = new[] { new Vector3(74.0f, y0, 2.0f), new Vector3(58.0f, y0, -2.5f) },
                velRutina = 2.4f, velEvacuacion = 5.4f, color = celeste
            },
            new ConfigPersona {
                nombre = "Persona_04_PB_BancasOeste",
                posInicial = new Vector3(11.5f, y0, 6.0f),
                rutina = new[] { new Vector3(11.5f, y0, 6.0f), new Vector3(19.0f, y0, 5.5f), new Vector3(28.0f, y0, 11.0f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.EvacuacionDirecta,
                velRutina = 1.7f, velEvacuacion = 3.5f, color = gris, skin = TipoSkinMinecraft.HotDog
            },

            // ================= PRIMER PISO (5 personas) =================
            new ConfigPersona {
                nombre = "Persona_05_P1_Aula101",
                posInicial = new Vector3(40.8f, y1, 13.5f),
                rutina = new[] { new Vector3(40.8f, y1, 13.5f), new Vector3(40.8f, y1, 9.4f), new Vector3(43.0f, y1, 9.4f), new Vector3(43.0f, y1, 5.5f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.EvacuacionDirecta,
                velRutina = 2.0f, velEvacuacion = 4.9f, color = azul
            },
            new ConfigPersona {
                nombre = "Persona_06_P1_DesorientadaTerraza",
                posInicial = new Vector3(15.0f, y1, 9.4f),
                rutina = new[] { new Vector3(15.0f, y1, 9.4f), new Vector3(7.0f, y1, 9.4f), new Vector3(18.0f, y1, 9.4f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.DesorientadaHastaGuia,
                velRutina = 1.8f, velEvacuacion = 4.6f, color = alerta
            },
            new ConfigPersona {
                nombre = "Persona_07_P1_Aula103_Pasillo",
                posInicial = new Vector3(44.8f, y1, 13.0f),
                rutina = new[] { new Vector3(44.8f, y1, 13.0f), new Vector3(44.8f, y1, 9.4f), new Vector3(56.0f, y1, 9.4f), new Vector3(63.6f, y1, 13.0f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.RutaAlterna,
                rutaAlterna = new[] { new Vector3(22.0f, y1, 9.4f), new Vector3(28.2f, y1, 12.2f) },
                velRutina = 2.5f, velEvacuacion = 5.6f, color = verde
            },
            new ConfigPersona {
                nombre = "Persona_08_P1_Aula104_106",
                posInicial = new Vector3(46.9f, y1, 5.4f),
                rutina = new[] { new Vector3(46.9f, y1, 5.4f), new Vector3(46.9f, y1, 9.4f), new Vector3(65.9f, y1, 9.4f), new Vector3(65.9f, y1, 5.4f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.EvacuacionDirecta,
                velRutina = 2.1f, velEvacuacion = 4.1f, color = morado
            },
            new ConfigPersona {
                nombre = "Persona_09_P1_ZonaSillas",
                posInicial = new Vector3(69.5f, y1, 12.5f),
                rutina = new[] { new Vector3(69.5f, y1, 12.5f), new Vector3(69.5f, y1, 9.4f), new Vector3(79.0f, y1, 9.4f), new Vector3(50.0f, y1, 9.4f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.EvacuacionDirecta,
                velRutina = 1.9f, velEvacuacion = 3.7f, color = celeste
            },

            // ================= SEGUNDO PISO (5 personas) =================
            new ConfigPersona {
                nombre = "Persona_10_P2_Aula201_202",
                posInicial = new Vector3(40.9f, y2, 13.0f),
                rutina = new[] { new Vector3(40.9f, y2, 13.0f), new Vector3(40.9f, y2, 9.4f), new Vector3(43.1f, y2, 9.4f), new Vector3(43.1f, y2, 5.5f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.EvacuacionDirecta,
                velRutina = 2.2f, velEvacuacion = 5.2f, color = azul
            },
            new ConfigPersona {
                nombre = "Persona_11_P2_Aula208_Pasillo",
                posInicial = new Vector3(15.8f, y2, 13.2f),
                rutina = new[] { new Vector3(15.8f, y2, 13.2f), new Vector3(15.8f, y2, 9.4f), new Vector3(26.0f, y2, 9.4f), new Vector3(15.8f, y2, 5.5f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.RutaAlterna,
                rutaAlterna = new[] { new Vector3(36.0f, y2, 9.4f), new Vector3(28.2f, y2, 12.2f) },
                velRutina = 2.0f, velEvacuacion = 4.3f, color = verde
            },
            new ConfigPersona {
                nombre = "Persona_12_P2_Aula205",
                posInicial = new Vector3(63.7f, y2, 13.2f),
                rutina = new[] { new Vector3(63.7f, y2, 13.2f), new Vector3(63.7f, y2, 9.4f), new Vector3(70.0f, y2, 9.4f), new Vector3(69.9f, y2, 5.5f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.EvacuacionDirecta,
                velRutina = 2.6f, velEvacuacion = 5.8f, color = celeste
            },
            new ConfigPersona {
                nombre = "Persona_13_P2_QuietaPasillo",
                posInicial = new Vector3(44.5f, y2, 9.4f),
                rutina = new[] { new Vector3(44.5f, y2, 9.4f), new Vector3(44.7f, y2, 13.2f), new Vector3(38.0f, y2, 9.4f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.QuietaHastaGuia,
                velRutina = 1.7f, velEvacuacion = 4.7f, color = alerta
            },
            new ConfigPersona {
                nombre = "Persona_14_P2_Direccion",
                posInicial = new Vector3(23.7f, y2, 5.5f),
                rutina = new[] { new Vector3(23.7f, y2, 5.5f), new Vector3(23.7f, y2, 9.4f), new Vector3(34.0f, y2, 9.4f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.EvacuacionDirecta,
                velRutina = 1.8f, velEvacuacion = 3.4f, color = gris
            },

            // ================= TERCER PISO (5 personas) =================
            new ConfigPersona {
                nombre = "Persona_15_P3_Aula301",
                posInicial = new Vector3(40.9f, y3, 13.2f),
                rutina = new[] { new Vector3(40.9f, y3, 13.2f), new Vector3(40.9f, y3, 9.4f), new Vector3(46.9f, y3, 9.4f), new Vector3(46.9f, y3, 5.5f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.EvacuacionDirecta,
                velRutina = 2.3f, velEvacuacion = 5.3f, color = azul
            },
            new ConfigPersona {
                nombre = "Persona_16_P3_Aula306_307",
                posInicial = new Vector3(65.9f, y3, 5.5f),
                rutina = new[] { new Vector3(65.9f, y3, 5.5f), new Vector3(65.9f, y3, 9.4f), new Vector3(69.9f, y3, 9.4f), new Vector3(69.9f, y3, 5.5f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.EvacuacionDirecta,
                velRutina = 2.0f, velEvacuacion = 4.2f, color = morado
            },
            new ConfigPersona {
                nombre = "Persona_17_P3_Aula308_309",
                posInicial = new Vector3(15.8f, y3, 5.5f),
                rutina = new[] { new Vector3(15.8f, y3, 5.5f), new Vector3(15.8f, y3, 9.4f), new Vector3(15.8f, y3, 13.2f), new Vector3(24.0f, y3, 9.4f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.RutaAlterna,
                rutaAlterna = new[] { new Vector3(28.2f, y3, 12.2f), new Vector3(28.2f, y1, 12.2f) },
                velRutina = 2.1f, velEvacuacion = 5.0f, color = verde
            },
            new ConfigPersona {
                nombre = "Persona_18_P3_PasilloCentro",
                posInicial = new Vector3(54.0f, y3, 9.4f),
                rutina = new[] { new Vector3(54.0f, y3, 9.4f), new Vector3(63.7f, y3, 9.4f), new Vector3(63.7f, y3, 13.2f), new Vector3(36.0f, y3, 9.4f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.EvacuacionDirecta,
                velRutina = 2.7f, velEvacuacion = 6.0f, color = celeste
            },
            new ConfigPersona {
                nombre = "Persona_19_P3_Banos",
                posInicial = new Vector3(78.9f, y3, 9.4f),
                rutina = new[] { new Vector3(78.9f, y3, 9.4f), new Vector3(78.9f, y3, 13.0f), new Vector3(78.9f, y3, 5.5f), new Vector3(60.0f, y3, 9.4f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.EvacuacionDirecta,
                velRutina = 1.6f, velEvacuacion = 3.6f, color = gris
            },

            // ================= CUARTO PISO: LABS + AUDITORIO (5 personas) =================
            new ConfigPersona {
                nombre = "Persona_20_P4_Lab41",
                posInicial = new Vector3(40.9f, y4, 13.2f),
                rutina = new[] { new Vector3(40.9f, y4, 13.2f), new Vector3(35.5f, y4, 16.2f), new Vector3(40.9f, y4, 9.4f), new Vector3(43.1f, y4, 5.5f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.EvacuacionDirecta,
                velRutina = 2.1f, velEvacuacion = 4.9f, color = azul
            },
            new ConfigPersona {
                nombre = "Persona_21_P4_Lab43_45",
                posInicial = new Vector3(44.7f, y4, 13.2f),
                rutina = new[] { new Vector3(44.7f, y4, 13.2f), new Vector3(50.5f, y4, 16.2f), new Vector3(44.7f, y4, 9.4f), new Vector3(63.7f, y4, 13.2f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.RutaAlterna,
                rutaAlterna = new[] { new Vector3(36.0f, y4, 9.4f), new Vector3(28.2f, y4, 12.2f) },
                velRutina = 2.4f, velEvacuacion = 5.5f, color = verde
            },
            new ConfigPersona {
                nombre = "Persona_22_P4_DesorientadaAuditorio",
                posInicial = new Vector3(17.2f, y4, 10.5f),
                rutina = new[] { new Vector3(17.2f, y4, 10.5f), new Vector3(11.0f, y4, 10.5f), new Vector3(21.5f, y4, 9.4f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.DesorientadaHastaGuia,
                velRutina = 1.9f, velEvacuacion = 4.8f, color = alerta
            },
            new ConfigPersona {
                nombre = "Persona_23_P4_Auditorio",
                posInicial = new Vector3(8.5f, y4, 10.5f),
                rutina = new[] { new Vector3(8.5f, y4, 10.5f), new Vector3(4.0f, y4, 10.5f), new Vector3(16.0f, y4, 10.5f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.EvacuacionDirecta,
                velRutina = 1.8f, velEvacuacion = 4.4f, color = morado
            },
            new ConfigPersona {
                nombre = "Persona_24_P4_Lab46",
                posInicial = new Vector3(65.9f, y4, 5.5f),
                rutina = new[] { new Vector3(65.9f, y4, 5.5f), new Vector3(61.0f, y4, 3.7f), new Vector3(65.9f, y4, 9.4f), new Vector3(52.0f, y4, 9.4f) },
                comportamiento = PersonaEvacuando.ComportamientoAlarma.EvacuacionDirecta,
                velRutina = 2.2f, velEvacuacion = 5.7f, color = celeste
            }
        };
    }
}
