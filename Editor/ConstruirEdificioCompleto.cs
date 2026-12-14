using System.Collections.Generic;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.Rendering;

/// <summary>
/// Construye el edificio completo de 4 pisos (82m x 21m):
/// - Aulas ampliadas (11.4m) con mínimo 6 filas de pupitres (excepto el aula final cerca del baño).
/// - Laboratorios del 4to piso (11.4m) con 6 filas, mesas pegadas a ambas paredes y pasillo central.
/// - Salón Auditorio en el ala oeste del 4to piso.
/// - Ascensores en los 4 niveles frente a las escaleras con muro gris-azulado y puertas dobles.
/// - Escaleras anchas en U rediseñadas (zanca blanca, postes metálicos, pasamanos madera rojiza)
///   y barandilla del último piso sin invadir el descanso.
/// - Fachada exterior blanca con retícula, portal gris, celosía, marco rojo y techo.
/// </summary>
public static class ConstruirEdificioCompleto
{
    const float AnchoTotal = 82.0f;
    const float FondoTotal = 21.0f;
    const float XInicioCuerpo = 19.0f;
    const float AlturaLibre = 3.50f;
    const float GrosorLosa = 0.20f;
    const float PasoPiso = AlturaLibre + GrosorLosa; // 3.70 m por nivel
    const float GrosorPared = 0.22f;
    const float AlturaPuerta = 2.35f;
    const float AlturaAntepecho = 1.05f;
    const float AlturaSupVentana = 2.65f;

    // Caja de escaleras vertical alineada en los 4 niveles (6.4m de ancho -> 3.0m por tramo)
    const float EscXMin = 25.0f;
    const float EscXMax = 31.4f;
    const float EscZMin = 14.0f;
    const float EscZMax = 21.0f;

    // Caja de ascensores alineada verticalmente en los 4 pisos, frente a las escaleras (Z = 7.4 mirando +Z)
    const float AscXMin = 25.4f;
    const float AscXMax = 33.6f;
    const float AscZMin = 3.8f;
    const float AscZMax = 7.4f;

    const string RutaMatPared = "Assets/Materiales/Mat_Pared.mat";
    const string RutaMatPiso = "Assets/Materiales/Mat_Piso.mat";
    const string RutaShaderSenal = "Assets/Shaders/SG_SenalEmergencia.shadergraph";
    const string RutaMatSenal = "Assets/Materiales/Mat_SenalEmergencia.mat";
    const string RutaPrefabFuego = "Assets/Prefabs/Fuego.prefab";
    const string RutaPrefabAlarma = "Assets/Prefabs/Marcador_Alarma.prefab";
    const string RutaPrefabSalida = "Assets/Prefabs/Marcador_Salida.prefab";
    const string CarpetaMatEdificio = "Assets/Materiales/Edificio";

    static Material matPared, matPiso, matLosa, matEscalera, matBarandal, matAscensor, matMuroAscensor, matMarco;
    static Material matMadera, matBarroteTerraza, matPasamanosEscalera, matPuertaMadera, matPilar;
    static Material matFachadaBlanca, matMarcoRojo, matPortalGris, matTechoMetal, matCelosia;
    static Material matVidrioVentana, matVidrioCorrediza, matSenalEmergencia, matEscombros;

    [MenuItem("Evacuaciones/Construir Edificio Completo (4 Pisos)")]
    public static void ConstruirConDialogo()
    {
        if (!EditorUtility.DisplayDialog(
            "Construir Edificio Completo (4 Pisos)",
            "Se reconstruirá 'Edificio_4Pisos' (82m x 21m) con aulas de 6+ filas, laboratorios de pared a pared con pasillo central, ascensores en los 4 pisos frente a las escaleras, escaleras rediseñadas, Auditorio y sistema de incendio.",
            "Construir",
            "Cancelar"))
        {
            return;
        }

        EjecutarConstruccion(true);
    }

    public static void EjecutarConstruccion(bool mostrarDialogo = false)
    {
        CargarMateriales();

        GameObject edificioAnterior = GameObject.Find("Edificio");
        if (edificioAnterior != null)
        {
            Undo.RecordObject(edificioAnterior, "Desactivar Edificio anterior");
            edificioAnterior.SetActive(false);
        }

        GameObject raizExistente = GameObject.Find("Edificio_4Pisos");
        if (raizExistente != null)
        {
            Undo.DestroyObjectImmediate(raizExistente);
        }

        GameObject raiz = new GameObject("Edificio_4Pisos");
        Undo.RegisterCreatedObjectUndo(raiz, "Crear Edificio_4Pisos");

        List<Fuego> fuegosIniciales = new List<Fuego>();
        List<Fuego> fuegosPropagacion = new List<Fuego>();
        List<Light> todasLasLucesAlarma = new List<Light>();
        List<Light> todasLasLucesNormales = new List<Light>();
        List<SenalSalidaEmergencia> todasLasSenales = new List<SenalSalidaEmergencia>();

        // 1. Planta Baja (Nivel 0: Y = 0.00)
        SenalSalidaEmergencia senalPasilloBloqueable = ConstruirPlantaBajaNivel(
            raiz.transform, fuegosIniciales, fuegosPropagacion, todasLasLucesAlarma, todasLasLucesNormales, todasLasSenales);

        // 2. Primer Piso (Nivel 1: Y = 3.70) - Terraza cubierta + Aulas 101..107 + Ascensores
        ConstruirSegundoPisoNivel(
            raiz.transform, fuegosIniciales, fuegosPropagacion, todasLasLucesAlarma, todasLasLucesNormales, todasLasSenales);

        // 3. Segundo Piso (Nivel 2: Y = 7.40) - Aulas 201..209 + Ascensores
        ConstruirPisoSuperior(raiz.transform, "Segundo_Piso", 2, 200, true, false,
            fuegosIniciales, fuegosPropagacion, todasLasLucesAlarma, todasLasLucesNormales, todasLasSenales);

        // 4. Tercer Piso (Nivel 3: Y = 11.10) - Aulas 301..309 + Ascensores (igual a pisos 1 y 2)
        ConstruirPisoSuperior(raiz.transform, "Tercer_Piso", 3, 300, true, false,
            fuegosIniciales, fuegosPropagacion, todasLasLucesAlarma, todasLasLucesNormales, todasLasSenales);

        // 5. Cuarto Piso (Nivel 4: Y = 14.80) - Laboratorios 41..47 + Salón Auditorio + Ascensores
        ConstruirPisoSuperior(raiz.transform, "Cuarto_Piso", 4, 40, false, true,
            fuegosIniciales, fuegosPropagacion, todasLasLucesAlarma, todasLasLucesNormales, todasLasSenales);

        // 5b. El incendio se ORIGINA en el Laboratorio de Computación del Tercer Piso;
        //     todos los demás focos pasan a propagación, ordenados por cercanía al origen.
        ReorganizarFuegosDesdeLaboratorio(raiz.transform, fuegosIniciales, fuegosPropagacion);

        // 6. Fachada Exterior Arquitectónica para Planta Baja + 4 Pisos (5 niveles = 18.50m)
        ConstruirFachadaYTecho(raiz.transform, 5);
        ConstruirExplanadaExterior(raiz.transform);

        // 7. Extintores recogibles, Propagador de incendio y Ruta Bloqueada con NavMeshObstacle (carve)
        CrearExtintoresEdificio(raiz.transform);
        PropagadorIncendio propagador = CrearPropagadorIncendio(raiz.transform, fuegosPropagacion);
        RutaBloqueada rutaBloqueada = CrearRutaBloqueadaPasilloEste(raiz.transform, senalPasilloBloqueable);

        // 8. Zona de Encuentro exterior, 24 Personas con NavMesh y horneado del NavMeshSurface
        Transform puntoEncuentro = PobladorPersonas.CrearZonaEncuentro(raiz.transform, matPiso);
        CrearJugadorPrimeraPersona.AsegurarJugador();
        ControladorPrimeraPersona jugadorComp = Object.FindAnyObjectByType<ControladorPrimeraPersona>();
        List<PersonaEvacuando> personas = PobladorPersonas.PoblarPersonas(raiz.transform, puntoEncuentro, jugadorComp != null ? jugadorComp.transform : null);
        NavMeshSurface navSurface = PobladorPersonas.ConfigurarYHornearNavMesh(raiz.transform);

        // 9. Conectar sistema de emergencia, jugador y límites para los 5 niveles
        ConectarSistemaEmergencia(fuegosIniciales, todasLasLucesAlarma, todasLasLucesNormales, personas, todasLasSenales, propagador, rutaBloqueada);
        UbicarJugadorYLimites();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = raiz;

        Debug.Log($"[Evacuaciones] Edificio completo (PB + 4 pisos = 5 niveles, 82m x 21m) con {personas.Count} personas NavMesh, {fuegosIniciales.Count} fuegos iniciales, {fuegosPropagacion.Count} fuegos de propagación, {todasLasSenales.Count} señales Shader Graph, {todasLasLucesNormales.Count} luces normales (corte en alarma) y {todasLasLucesAlarma.Count} luces de emergencia (NavMesh={(navSurface != null && navSurface.navMeshData != null ? "OK" : "NULL")}).");
        if (mostrarDialogo)
        {
            EditorUtility.DisplayDialog(
                "Edificio Completo Listo (PB + 4 Pisos + Emergencia Completa)",
                $"Se construyó el edificio completo con {personas.Count} personas con NavMesh, extintores recogibles, propagación del fuego/humo, ruta bloqueada con NavMeshObstacle (carve), {todasLasSenales.Count} señales con Shader Graph y corte de luces normales.",
                "Entendido");
        }
    }

    public static void ConstruirYVerificarBatch()
    {
        var escena = EditorSceneManager.OpenScene("Assets/Scenes/Escenario.unity", OpenSceneMode.Single);
        EjecutarConstruccion(false);
        EditorSceneManager.SaveScene(escena);

        // Verificar Shader Graph de señales de emergencia
        Material matSenal = AssetDatabase.LoadAssetAtPath<Material>(RutaMatSenal);
        string shaderName = matSenal != null && matSenal.shader != null ? matSenal.shader.name : "NULL";
        bool shaderOk = matSenal != null && matSenal.shader != null
            && !shaderName.Contains("Error") && matSenal.HasProperty("_Estado");
        Debug.Log($"[ShaderCheck] mat={(matSenal != null ? "OK" : "NULL")} shader='{shaderName}' hasEstado={shaderOk}");

        // Verificar componentes de las 4 nuevas implementaciones
        var extintores = Object.FindObjectsByType<ExtintorRecogible>(FindObjectsSortMode.None);
        var ctrlExt = Object.FindAnyObjectByType<ControladorExtintor>();
        var prop = Object.FindAnyObjectByType<PropagadorIncendio>();
        var bloq = Object.FindAnyObjectByType<RutaBloqueada>();
        var obst = bloq != null ? bloq.GetComponent<NavMeshObstacle>() : null;
        var senales = Object.FindObjectsByType<SenalSalidaEmergencia>(FindObjectsSortMode.None);
        var puertas = Object.FindObjectsByType<PuertaInteractiva>(FindObjectsSortMode.None);
        var ctrlPuertas = Object.FindAnyObjectByType<ControladorPuertas>();
        var lucesAlarma = Object.FindAnyObjectByType<LucesAlarma>();
        int numLucesNormales = 0;
        if (lucesAlarma != null)
        {
            var so = new SerializedObject(lucesAlarma);
            var pNorm = so.FindProperty("lucesNormales");
            if (pNorm != null) numLucesNormales = pNorm.arraySize;
        }
        Debug.Log($"[FeatureCheck] extintores={extintores.Length} ctrlExtintor={(ctrlExt != null)} propagador={(prop != null)} rutaBloqueada={(bloq != null)} obstacleCarve={(obst != null && obst.carving)} senales={senales.Length} lucesNormales={numLucesNormales} puertas={puertas.Length} ctrlPuertas={(ctrlPuertas != null)}");

        GameObject pe = GameObject.Find("Edificio_4Pisos/PuntoEncuentro");
        var modelosMc = Object.FindObjectsByType<AnimacionMinecraft>(FindObjectsSortMode.None);
        var saludJ = Object.FindAnyObjectByType<SaludJugador>();
        var humoJ = Object.FindAnyObjectByType<HumoAmbiente>();
        string multsTxt = "NULL";
        if (saludJ != null)
        {
            var soM = new SerializedObject(saludJ).FindProperty("multiplicadorPorPiso");
            multsTxt = "";
            for (int i = 0; i < soM.arraySize; i++) multsTxt += soM.GetArrayElementAtIndex(i).floatValue + ",";
        }
        string humoTxt = humoJ != null ? new SerializedObject(humoJ).FindProperty("segundosHastaMaximo").floatValue + "s" : "NULL";
        Debug.Log($"[MinecraftCheck] personasMinecraft={modelosMc.Length} multiplicadoresHumo={multsTxt} humoSegundos={humoTxt}");
        Vector3 destino = pe != null ? pe.transform.position : new Vector3(38f, 0f, -6.5f);
        NavMesh.SamplePosition(destino, out NavMeshHit hitDest, 3f, NavMesh.AllAreas);

        Vector3[] origenes = new Vector3[]
        {
            new Vector3(52.0f, 0.0f, 11.5f),   // Planta Baja
            new Vector3(40.8f, 3.7f, 13.5f),   // Primer Piso
            new Vector3(40.9f, 7.4f, 13.0f),   // Segundo Piso
            new Vector3(40.9f, 11.1f, 13.2f),  // Tercer Piso
            new Vector3(17.2f, 14.8f, 10.5f),  // Cuarto Piso (Auditorio)
            new Vector3(44.7f, 14.8f, 13.2f),  // Cuarto Piso (Lab 43)
            new Vector3(22.0f, 0.0f, 4.0f)     // Desvío Oeste alrededor de ascensores
        };

        for (int i = 0; i < origenes.Length; i++)
        {
            bool sampled = NavMesh.SamplePosition(origenes[i], out NavMeshHit hitOrig, 2.5f, NavMesh.AllAreas);
            NavMeshPath path = new NavMeshPath();
            bool ok = sampled && NavMesh.CalculatePath(hitOrig.position, hitDest.position, NavMesh.AllAreas, path);
            Debug.Log($"[NavCheck {i}] sampled={sampled} calc={ok} status={path.status} corners={path.corners.Length} orig={origenes[i]} -> {hitOrig.position}");
        }
    }

    static void CargarMateriales()
    {
        matPared = AssetDatabase.LoadAssetAtPath<Material>(RutaMatPared)
                   ?? ObtenerOCrearMaterial("Mat_Pared_Fallback", new Color(0.90f, 0.89f, 0.87f));
        matPiso = AssetDatabase.LoadAssetAtPath<Material>(RutaMatPiso)
                  ?? ObtenerOCrearMaterial("Mat_Piso_Fallback", new Color(0.68f, 0.68f, 0.66f));

        matLosa = ObtenerOCrearMaterial("Mat_Techo", new Color(0.88f, 0.88f, 0.90f));
        matEscalera = ObtenerOCrearMaterial("Mat_Escalera_Granito", new Color(0.64f, 0.62f, 0.58f), 0.05f, 0.35f);
        matBarandal = ObtenerOCrearMaterial("Mat_Barandal_Plata", new Color(0.72f, 0.74f, 0.76f), 0.75f, 0.65f);
        matPasamanosEscalera = ObtenerOCrearMaterial("Mat_Pasamanos_Madera", new Color(0.56f, 0.28f, 0.20f), 0.05f, 0.45f);
        matAscensor = ObtenerOCrearMaterial("Mat_Ascensor_PuertaCrema", new Color(0.93f, 0.87f, 0.68f), 0.45f, 0.6f);
        matMuroAscensor = ObtenerOCrearMaterial("Mat_Muro_Ascensor", new Color(0.48f, 0.52f, 0.60f), 0.05f, 0.3f);
        matMarco = ObtenerOCrearMaterial("Mat_Marco", new Color(0.24f, 0.25f, 0.28f));
        matMadera = ObtenerOCrearMaterial("Mat_Mobiliario_Madera", new Color(0.55f, 0.37f, 0.21f));
        matBarroteTerraza = ObtenerOCrearMaterial("Mat_Barrote_Terraza", new Color(0.45f, 0.25f, 0.12f));
        matPuertaMadera = ObtenerOCrearMaterial("Mat_Puerta_Madera", new Color(0.78f, 0.58f, 0.24f));
        matPilar = ObtenerOCrearMaterial("Mat_Pilar", new Color(0.82f, 0.82f, 0.82f));

        matFachadaBlanca = ObtenerOCrearMaterial("Mat_Fachada_Blanca", new Color(0.93f, 0.93f, 0.91f), 0f, 0.2f);
        matMarcoRojo = ObtenerOCrearMaterial("Mat_Fachada_Rojo", new Color(0.84f, 0.20f, 0.14f), 0.05f, 0.35f);
        matPortalGris = ObtenerOCrearMaterial("Mat_Portal_GrisOscuro", new Color(0.25f, 0.27f, 0.30f), 0.1f, 0.35f);
        matTechoMetal = ObtenerOCrearMaterial("Mat_Techo_Metal", new Color(0.72f, 0.74f, 0.76f), 0.3f, 0.45f);
        matCelosia = ObtenerOCrearMaterial("Mat_Celosia_Blanca", new Color(0.86f, 0.87f, 0.89f), 0.1f, 0.4f);

        matVidrioVentana = ObtenerOCrearMaterialVidrio("Mat_Vidrio_Ventana", new Color(0.40f, 0.58f, 0.74f, 0.46f));
        matVidrioCorrediza = ObtenerOCrearMaterialVidrio("Mat_Vidrio_PuertaCorrediza", new Color(0.45f, 0.78f, 0.96f, 0.48f));
        matEscombros = ObtenerOCrearMaterial("Mat_Escombros", new Color(0.36f, 0.34f, 0.32f), 0.05f, 0.15f);
        matSenalEmergencia = ObtenerOCrearMaterialSenalEmergencia();
    }

    static Material ObtenerOCrearMaterialSenalEmergencia()
    {
        AsegurarCarpetaMateriales();
        Shader sh = AssetDatabase.LoadAssetAtPath<Shader>(RutaShaderSenal)
                    ?? Shader.Find("Shader Graphs/SG_SenalEmergencia")
                    ?? Shader.Find("Custom/SenalEmergencia")
                    ?? Shader.Find("Universal Render Pipeline/Unlit");

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(RutaMatSenal);
        if (mat == null)
        {
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, RutaMatSenal);
        }
        else if (sh != null && mat.shader != sh)
        {
            mat.shader = sh;
            EditorUtility.SetDirty(mat);
        }

        if (mat.HasProperty("_ColorNormal")) mat.SetColor("_ColorNormal", new Color(0.05f, 0.85f, 0.25f, 1f));
        if (mat.HasProperty("_ColorEmergencia")) mat.SetColor("_ColorEmergencia", new Color(1.0f, 0.72f, 0.05f, 1f));
        if (mat.HasProperty("_ColorBloqueada")) mat.SetColor("_ColorBloqueada", new Color(1.0f, 0.08f, 0.05f, 1f));
        if (mat.HasProperty("_Estado")) mat.SetFloat("_Estado", 0f);
        if (mat.HasProperty("_VelocidadParpadeo")) mat.SetFloat("_VelocidadParpadeo", 4.5f);
        if (mat.HasProperty("_IntensidadEmision")) mat.SetFloat("_IntensidadEmision", 1.5f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // =========================================================================
    // NIVEL 0: PLANTA BAJA (Y = 0.00, 82m x 21m)
    // =========================================================================
    static SenalSalidaEmergencia ConstruirPlantaBajaNivel(
        Transform raiz,
        List<Fuego> fuegosIniciales,
        List<Fuego> fuegosPropagacion,
        List<Light> lucesAlarma,
        List<Light> lucesNormales,
        List<SenalSalidaEmergencia> senales)
    {
        GameObject nivel = CrearGrupo("Planta_Baja", raiz, Vector3.zero);
        GameObject estructura = CrearGrupo("Estructura", nivel.transform);
        GameObject exteriores = CrearGrupo("Muros_Exteriores", estructura.transform);
        GameObject interiores = CrearGrupo("Muros_Interiores", estructura.transform);
        GameObject pilares = CrearGrupo("Pilares", nivel.transform);
        GameObject escaleras = CrearGrupo("Escaleras_U_PB_P2", nivel.transform);
        GameObject ascensores = CrearGrupo("Ascensores_PB", nivel.transform);
        GameObject etiquetas = CrearGrupo("Etiquetas_Ambientes", nivel.transform);
        GameObject mobiliario = CrearGrupo("Mobiliario_Basico", nivel.transform);
        GameObject emergencia = CrearGrupo("Emergencia_PlantaBaja", nivel.transform);

        // Suelo completo 82 x 21 (sin paredes en zonas abiertas)
        CrearCaja("Piso_PlantaBaja", estructura.transform,
            new Vector3(AnchoTotal * 0.5f, -GrosorLosa * 0.5f, FondoTotal * 0.5f),
            new Vector3(AnchoTotal + 0.6f, GrosorLosa, FondoTotal + 0.6f), matPiso);

        // Muros Norte SOLO en cuartos definidos
        CrearMuroHorizontal("Muro_Ext_Norte_OesteCentro", exteriores.transform, 6.4f, 37.2f, FondoTotal, matPared);
        CrearMuroHorizontalConVentana("Muro_Ext_Norte_CISistemas", exteriores.transform, 37.2f, 46.0f, FondoTotal, 39.2f, 43.8f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontal("Muro_Ext_Norte_Biblioteca", exteriores.transform, 46.0f, 62.0f, FondoTotal, matPared);
        CrearMuroHorizontalConVentana("Muro_Ext_Norte_CIInfo", exteriores.transform, 62.0f, 66.8f, FondoTotal, 63.0f, 65.8f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Ext_Norte_AnexoCIInfo", exteriores.transform, 66.8f, 71.0f, FondoTotal, 67.6f, 70.0f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontal("Muro_Ext_Norte_Bano", exteriores.transform, 76.2f, AnchoTotal, FondoTotal, matPared);
        CrearMuroVertical("Muro_Ext_Este_Bano", exteriores.transform, AnchoTotal, 13.8f, FondoTotal, matPared);

        // Cuarto Izquierdo (X: 6.4..19.0, Z: 13.0..21.0)
        CrearMuroVertical("Muro_CuartoIzq_Oeste", interiores.transform, 6.4f, 13.0f, FondoTotal, matPared);
        CrearMuroHorizontalConPuerta("Muro_CuartoIzq_Sur", interiores.transform, 6.4f, 19.0f, 13.0f, 8.8f, 10.4f, matPared, matMarco, matPuertaMadera, true);

        // Sala Maestro (X: 19.0..25.0, Z: 13.0..21.0)
        CrearMuroVertical("Muro_SalaMaestro_Oeste", interiores.transform, 19.0f, 13.0f, FondoTotal, matPared);
        CrearMuroHorizontal("Muro_SalaMaestro_Sur", interiores.transform, 19.0f, 25.0f, 13.0f, matPared);
        CrearMuroVerticalConPuerta("Muro_SalaMaestro_Este", interiores.transform, 25.0f, 13.0f, FondoTotal, 13.05f, 14.0f, matPared, matMarco);

        // Escaleras muro derecho (X: 31.4, Z: 14.0..21.0)
        CrearMuroVertical("Muro_Escaleras_Este", interiores.transform, EscXMax, EscZMin, FondoTotal, matPared);

        // Cuarto de Llaves (X: 31.4..37.2, Z: 16.4..21.0)
        CrearMuroVertical("Muro_CuartoLlaves_Este", interiores.transform, 37.2f, 16.4f, FondoTotal, matPared);
        CrearMuroHorizontalConPuerta("Muro_CuartoLlaves_Sur", interiores.transform, 31.4f, 37.2f, 16.4f, 33.6f, 35.0f, matPared, matMarco, matPuertaMadera, true);

        // Sala de llaves bajo el tramo derecho de la escalera (X: 28.2..31.4, Z: 14.0..18.2)
        CrearCaja("Muro_LlavesBajoEscalera_Oeste", interiores.transform, new Vector3(28.2f, 0.8f, 16.1f), new Vector3(GrosorPared, 1.6f, 4.42f), matPared);
        CrearCaja("Muro_LlavesBajoEscalera_Norte", interiores.transform, new Vector3(29.8f, 0.8f, 18.2f), new Vector3(3.42f, 1.6f, GrosorPared), matPared);
        CrearMuroHorizontalConPuerta("Muro_LlavesBajoEscalera_Sur", interiores.transform, 28.2f, 31.4f, 14.0f, 29.1f, 30.1f, matPared, matMarco, matPuertaMadera, true);
        CrearCaja("Mesa_CuartoLlaves", interiores.transform, new Vector3(29.4f, 0.38f, 16.4f), new Vector3(0.8f, 0.76f, 1.4f), matMadera);
        CrearCaja("Tablero_Llaves", interiores.transform, new Vector3(30.9f, 1.4f, 16.4f), new Vector3(0.04f, 0.8f, 3.6f), matMadera);
        for (int i = 0; i < 6; i++)
            CrearCaja($"Gancho_Llave_{i + 1}", interiores.transform, new Vector3(30.85f, 1.4f, 14.7f + i * 0.5f), new Vector3(0.05f, 0.05f, 0.05f), matMarco);

        // CI Sistemas (X: 37.2..46.0, Z: 15.0..21.0) y Sala Auxiliar (Z: 7.4..15.0)
        CrearMuroVerticalConPuerta("Muro_CISistemas_Oeste", interiores.transform, 37.2f, 15.0f, 16.4f, 15.1f, 16.25f, matPared, matMarco);
        CrearMuroHorizontal("Muro_CISistemas_Sur", interiores.transform, 37.2f, 46.0f, 15.0f, matPared);
        CrearMuroVerticalConPuerta("Muro_SalaAux_Oeste", interiores.transform, 37.2f, 7.4f, 15.0f, 8.8f, 10.4f, matPared, matMarco);
        CrearMuroHorizontal("Muro_SalaAux_Sur", interiores.transform, 37.2f, 46.0f, 7.4f, matPared);

        // Biblioteca (X: 46.0..62.0, Z: 7.4..21.0)
        CrearMuroVertical("Muro_Biblioteca_Oeste", interiores.transform, 46.0f, 7.4f, FondoTotal, matPared);
        CrearMuroHorizontalConPuerta("Muro_Biblioteca_Sur", interiores.transform, 46.0f, 62.0f, 7.4f, 52.5f, 55.5f, matPared, matMarco, null, true);
        CrearMuroVertical("Muro_Biblioteca_Este", interiores.transform, 62.0f, 7.4f, FondoTotal, matPared);

        // CI Info + Anexo con Puerta Corrediza de Vidrio + CI Redes + Quiosco
        CrearMuroHorizontal("Muro_CIInfo_Sur", interiores.transform, 62.0f, 71.0f, 13.8f, matPared);
        CrearMuroVerticalConPuerta("Muro_CIInfo_Este", interiores.transform, 66.8f, 13.8f, FondoTotal, 18.2f, 19.6f, matPared, matMarco);
        CrearPuertaCorredizaVidrio("Muro_AnexoCIInfo_PuertaCorrediza", interiores.transform, 71.0f, 13.8f, FondoTotal, 15.4f, 18.8f, matPared, matMarco, matVidrioCorrediza);
        CrearMuroHorizontalConPuerta("Muro_CIRedes_Sur", interiores.transform, 62.0f, 66.8f, 7.4f, 63.6f, 65.2f, matPared, matMarco, matPuertaMadera, true);
        CrearMuroVertical("Muro_CIRedes_Quiosco_Divisor", interiores.transform, 66.8f, 7.4f, 13.8f, matPared);
        CrearMuroHorizontalConPuerta("Muro_Quiosco_Sur", interiores.transform, 66.8f, 71.0f, 7.4f, 68.2f, 69.7f, matPared, matMarco, matPuertaMadera, true);
        CrearMuroVertical("Muro_Quiosco_Este", interiores.transform, 71.0f, 7.4f, 13.8f, matPared);

        // Baño Planta Baja (X: 76.2..82.0, Z: 13.8..21.0)
        CrearMuroVertical("Muro_Bano_Oeste", interiores.transform, 76.2f, 13.8f, FondoTotal, matPared);
        CrearMuroHorizontalConPuerta("Muro_Bano_Sur", interiores.transform, 76.2f, AnchoTotal, 13.8f, 78.3f, 79.8f, matPared, matMarco, matPuertaMadera, true);

        // Losa de Techo (suelo del 2do piso) con hueco exacto en escaleras
        CrearLosaConHuecoEscalera("Losa_Techo_Piso2", estructura.transform, AlturaLibre, 0f, AnchoTotal, matLosa);

        // Escalera ancha en U rediseñada (PB -> P2)
        ConstruirEscaleraEnU(escaleras.transform, "PB_P2", PasoPiso);

        // Ascensores alineados verticalmente en los 4 pisos (X: 25.4..33.6, Z: 3.8..7.4, puertas en Z=7.4 mirando a escaleras)
        ConstruirBloqueAscensores(ascensores.transform, "PB", true);

        // Pilares (2 cuadrados borde oeste + 8 circulares a lo largo de los 82m)
        CrearCaja("Pilar_Cuadrado_Oeste_1", pilares.transform, new Vector3(0.55f, AlturaLibre * 0.5f, 8.6f), new Vector3(0.95f, AlturaLibre, 0.95f), matPilar);
        CrearCaja("Pilar_Cuadrado_Oeste_2", pilares.transform, new Vector3(0.55f, AlturaLibre * 0.5f, 13.8f), new Vector3(0.95f, AlturaLibre, 0.95f), matPilar);

        CrearPilarCircular("Pilar_Circular_Interior", pilares.transform, 21.8f, 10.6f, 0.95f, AlturaLibre, matPilar);

        float[] xFilaSur = { 11.4f, 22.2f, 38.0f, 42.0f, 46.0f, 49.5f, 54.0f, 58.0f, 60.5f, 69.5f, 77.5f };
        for (int i = 0; i < xFilaSur.Length; i++)
            CrearCaja($"Columna_Cuadrada_Sur_{i + 1}", pilares.transform, new Vector3(xFilaSur[i], AlturaLibre * 0.5f, 2.2f), new Vector3(0.8f, AlturaLibre, 0.8f), matFachadaBlanca);

        ConstruirMuralesSurPlantaBaja(estructura.transform);

        // Sillas/Bancas de madera y mobiliario
        CrearBancaMadera("Sillas_Madera_1", mobiliario.transform, new Vector3(3.8f, 0f, 6.0f), new Vector3(1.5f, 0.55f, 6.8f), matMadera);
        CrearBancaMadera("Sillas_Madera_2", mobiliario.transform, new Vector3(8.2f, 0f, 6.0f), new Vector3(1.5f, 0.55f, 6.8f), matMadera);
        CrearBancaMadera("Sillas_Madera_3", mobiliario.transform, new Vector3(14.8f, 0f, 6.0f), new Vector3(1.5f, 0.55f, 6.8f), matMadera);
        CrearBancaMadera("Sillas_Madera_Sup", mobiliario.transform, new Vector3(5.2f, 0f, 17.0f), new Vector3(1.1f, 0.55f, 6.8f), matMadera);

        CrearCaja("Estante_Biblio_1", mobiliario.transform, new Vector3(49.0f, 1.1f, 18.0f), new Vector3(4.0f, 2.2f, 0.5f), matMadera);
        CrearCaja("Estante_Biblio_2", mobiliario.transform, new Vector3(49.0f, 1.1f, 14.5f), new Vector3(4.0f, 2.2f, 0.5f), matMadera);
        CrearCaja("Estante_Biblio_3", mobiliario.transform, new Vector3(58.5f, 1.1f, 18.0f), new Vector3(4.0f, 2.2f, 0.5f), matMadera);
        CrearCaja("Estante_Biblio_4", mobiliario.transform, new Vector3(58.5f, 1.1f, 14.5f), new Vector3(4.0f, 2.2f, 0.5f), matMadera);
        CrearCaja("Mesa_Biblio", mobiliario.transform, new Vector3(54.0f, 0.4f, 16.2f), new Vector3(3.6f, 0.8f, 1.4f), matMadera);
        CrearCaja("Mostrador_Quiosco", mobiliario.transform, new Vector3(68.9f, 0.5f, 9.8f), new Vector3(2.4f, 1.0f, 0.6f), matMadera);

        // Etiquetas
        CrearEtiqueta("Label_SalaMaestro", etiquetas.transform, "SALA MAESTRO", new Vector3(22.0f, 2.8f, 17.0f), 0f);
        CrearEtiqueta("Label_Escaleras_PB", etiquetas.transform, "ESCALERAS ↑", new Vector3(29.8f, 2.8f, 13.7f), 0f);
        CrearEtiqueta("Label_CuartoLlaves", etiquetas.transform, "CUARTO DE LLAVES", new Vector3(29.8f, 2.2f, 15.4f), 0f);
        CrearEtiqueta("Label_CISistemas", etiquetas.transform, "CI SISTEMAS", new Vector3(41.6f, 2.8f, 18.0f), 0f);
        CrearEtiqueta("Label_Biblioteca", etiquetas.transform, "BIBLIOTECA", new Vector3(54.0f, 2.9f, 14.2f), 0f);
        CrearEtiqueta("Label_CIInfo", etiquetas.transform, "CI INFO", new Vector3(64.4f, 2.8f, 17.4f), 0f);
        CrearEtiqueta("Label_CIRedes", etiquetas.transform, "CI REDES", new Vector3(64.4f, 2.8f, 10.6f), 0f);
        CrearEtiqueta("Label_Quiosco", etiquetas.transform, "QUIOSCO", new Vector3(68.9f, 2.8f, 10.6f), 0f);
        CrearEtiqueta("Label_Bano_PB", etiquetas.transform, "BAÑO", new Vector3(79.1f, 2.8f, 17.4f), 0f);

        // Emergencia Planta Baja: fuegos pequeños (apagables con extintor), grandes (obligan a evacuar) y de propagación
        AgregarFuegosConfigurados(emergencia.transform, "PB_Peq", new[]
        {
            new Vector3(25.2f, 0f, 10.6f), // Frente al jugador para probar el extintor
            new Vector3(35.0f, 0f, 11.8f),
            new Vector3(10.5f, 0f, 8.6f)
        }, fuegosIniciales, false, 0.72f, 1.35f);

        AgregarFuegosConfigurados(emergencia.transform, "PB_Grande", new[]
        {
            new Vector3(56.0f, 0f, 16.4f),
            new Vector3(41.6f, 0f, 16.8f)
        }, fuegosIniciales, true, 1.45f, 2.25f);

        AgregarFuegosConfigurados(emergencia.transform, "PB_Prop", new[]
        {
            new Vector3(64.4f, 0f, 9.8f),
            new Vector3(73.5f, 0f, 12.2f)
        }, fuegosPropagacion, false, 0.8f, 1.55f);

        InstanciarPrefab(RutaPrefabAlarma, "Marcador_Alarma_PB_1", emergencia.transform, new Vector3(31.55f, 1.45f, 16.25f), Quaternion.identity);
        InstanciarPrefab(RutaPrefabAlarma, "Marcador_Alarma_PB_2", emergencia.transform, new Vector3(51.2f, 1.45f, 7.25f), Quaternion.identity);

        CrearSenalSalida("Marcador_Salida_PB_Sur", emergencia.transform, new Vector3(22.0f, AlturaLibre - 0.28f, 0.25f), Quaternion.identity, senales);
        SenalSalidaEmergencia senalPasilloEste = CrearSenalSalida("Marcador_Salida_PB_PasilloEste", emergencia.transform, new Vector3(35.4f, AlturaLibre - 0.28f, 9.8f), Quaternion.identity, senales);
        CrearSenalSalida("Marcador_Salida_PB_Escaleras", emergencia.transform, new Vector3(28.2f, AlturaLibre - 0.28f, 13.9f), Quaternion.identity, senales);

        AgregarLucesNivel(nivel.transform, emergencia.transform, "PB", lucesAlarma, lucesNormales);
        ConstruirPasilloCarreras(nivel.transform);
        GameObject banioPB = CrearGrupo("Banio_PlantaBaja", mobiliario.transform);
        ConstruirBanioEquipado(banioPB.transform, "Banio_PB", false, 15.6f, 14.0f, 15.4f, 15.4f);
        ConstruirJambasBanio(banioPB.transform, "Jamba_PB", 13.8f);
        return senalPasilloEste;
    }

    static void ConstruirMuralesSurPlantaBaja(Transform estructura)
    {
        GameObject murales = CrearGrupo("Murales_Sur_PB", estructura);
        Material matFondo = ObtenerOCrearMaterial("Mat_Mural_Fondo_Oscuro", new Color(0.08f, 0.10f, 0.14f), 0f, 0.3f);
        Material matCircuito = ObtenerOCrearMaterial("Mat_Mural_Circuito_Verde", new Color(0.20f, 0.95f, 0.45f), 0f, 0.6f);

        CrearCaja("Mural_HackeaTusSuenos_Fondo", murales.transform, new Vector3(17.0f, 2.1f, 0.04f), new Vector3(7.0f, 2.4f, 0.08f), matFondo);
        CrearTextoPasillo("Mural_HackeaTusSuenos_Texto", murales.transform, "HACKEA\nTUS SUEÑOS", new Vector3(17.0f, 2.1f, -0.02f));

        CrearCaja("Mural_Circuitos_Fondo", murales.transform, new Vector3(30.0f, 2.1f, 0.04f), new Vector3(9.0f, 2.4f, 0.08f), matFondo);
        float[] yTrazas = { 0.9f, 1.3f, 1.7f, 2.1f, 2.5f, 2.9f, 3.2f };
        for (int i = 0; i < yTrazas.Length; i++)
            CrearCaja($"Mural_Circuito_H_{i + 1}", murales.transform, new Vector3(30.0f + (i % 2 == 0 ? -0.6f : 0.5f), yTrazas[i], -0.01f), new Vector3(5.5f - (i % 3) * 0.8f, 0.04f, 0.02f), matCircuito);
        for (int j = 0; j < 4; j++)
            CrearCaja($"Mural_Circuito_V_{j + 1}", murales.transform, new Vector3(26.0f + j * 2.6f, 1.5f, -0.01f), new Vector3(0.04f, 1.2f + (j % 2) * 0.6f, 0.02f), matCircuito);
        for (int n = 0; n < 6; n++)
            CrearCaja($"Mural_Circuito_Nodo_{n + 1}", murales.transform, new Vector3(26.0f + n * 1.6f, 0.9f + (n % 3) * 0.9f, -0.012f), new Vector3(0.14f, 0.14f, 0.02f), matCircuito);
    }

    static void ConstruirPasilloCarreras(Transform padre)
    {
        GameObject pasillo = CrearGrupo("Pasillo_Carreras", padre);
        const float zMuro = 5.0f;
        const float xIni = 40.0f;
        const float xFin = 60.0f;
        CrearMuroHorizontalConPuerta("Muro_Pasillo_Tramo_1", pasillo.transform, 40.0f, 44.7f, zMuro, 43.8f, 44.7f, matPared, matMarco, ObtenerOCrearMaterial("Mat_Puerta_Metal_Gris", new Color(0.40f, 0.42f, 0.45f), 0.6f, 0.4f), true);
        CrearMuroHorizontalConPuerta("Muro_Pasillo_Tramo_2", pasillo.transform, 44.7f, 49.2f, zMuro, 48.3f, 49.2f, matPared, matMarco, ObtenerOCrearMaterial("Mat_Puerta_Metal_Gris", new Color(0.40f, 0.42f, 0.45f), 0.6f, 0.4f), true);
        CrearMuroHorizontalConPuerta("Muro_Pasillo_Tramo_3", pasillo.transform, 49.2f, 53.7f, zMuro, 52.8f, 53.7f, matPared, matMarco, ObtenerOCrearMaterial("Mat_Puerta_Metal_Gris", new Color(0.40f, 0.42f, 0.45f), 0.6f, 0.4f), true);
        CrearMuroHorizontal("Muro_Pasillo_Tramo_4", pasillo.transform, 53.7f, 60.0f, zMuro, matPared);

        string[] nombres = { "INGENIERÍA INFORMÁTICA", "INGENIERÍA EN SISTEMAS", "CARRERA 3", "CARRERA 4" };
        Color[] colores = { new Color(0.10f, 0.35f, 0.80f), new Color(0.55f, 0.85f, 0.15f), new Color(0.95f, 0.35f, 0.30f), new Color(0.05f, 0.65f, 0.45f) };
        float[] xPaneles = { 42.0f, 46.5f, 51.0f, 55.5f };
        float zFrente = zMuro - GrosorPared * 0.5f;
        for (int i = 0; i < nombres.Length; i++)
        {
            Material matPanel = ObtenerOCrearMaterial($"Mat_Carrera_{i + 1}", colores[i]);
            CrearCaja($"Panel_Carrera_{i + 1}", pasillo.transform, new Vector3(xPaneles[i], 1.9f, zFrente - 0.05f), new Vector3(2.4f, 2.2f, 0.1f), matPanel);
            CrearTextoPasillo($"Texto_Carrera_{i + 1}", pasillo.transform, nombres[i], new Vector3(xPaneles[i], 1.9f, zFrente - 0.17f));
        }

        Material matGabinete = ObtenerOCrearMaterial("Mat_Gabinete_Rojo", new Color(0.80f, 0.05f, 0.05f), 0.1f, 0.5f);
        CrearCaja("Gabinete_Incendio_Rojo", pasillo.transform, new Vector3(58.6f, 1.2f, zFrente - 0.08f), new Vector3(0.6f, 0.9f, 0.16f), matGabinete);

        Material matBasAzul = ObtenerOCrearMaterial("Mat_Basurero_Azul", new Color(0.10f, 0.30f, 0.80f));
        Material matBasAmarillo = ObtenerOCrearMaterial("Mat_Basurero_Amarillo", new Color(0.95f, 0.80f, 0.10f));
        Material matBasRojo = ObtenerOCrearMaterial("Mat_Basurero_Rojo", new Color(0.85f, 0.10f, 0.10f));
        CrearCaja("Basurero_Azul", pasillo.transform, new Vector3(48.6f, 0.45f, 2.2f), new Vector3(0.5f, 0.9f, 0.5f), matBasAzul);
        CrearCaja("Basurero_Amarillo", pasillo.transform, new Vector3(50.45f, 0.45f, 2.2f), new Vector3(0.5f, 0.9f, 0.5f), matBasAmarillo);
        CrearCaja("Basurero_Rojo", pasillo.transform, new Vector3(59.7f, 0.45f, 2.2f), new Vector3(0.5f, 0.9f, 0.5f), matBasRojo);

        float[] xPuertas = { 44.25f, 48.75f, 53.25f };
        for (int i = 0; i < xPuertas.Length; i++)
        {
            CrearCaja($"Rejilla_Ventilacion_{i + 1}", pasillo.transform, new Vector3(xPuertas[i], 2.66f, 4.87f), new Vector3(0.9f, 0.3f, 0.03f), matMarco);
            for (int l = 0; l < 4; l++)
                CrearCaja($"Lama_Rejilla_{i + 1}_{l + 1}", pasillo.transform, new Vector3(xPuertas[i], 2.52f + l * 0.09f, 4.85f), new Vector3(0.9f, 0.03f, 0.03f), matCelosia);
        }

        Material matTubo = ObtenerOCrearMaterial("Mat_Tubo_Fluorescente", new Color(0.97f, 0.97f, 0.95f), 0f, 0.8f);
        float[] xTubos = { 44.0f, 49.0f, 54.0f };
        for (int i = 0; i < xTubos.Length; i++)
            CrearCaja($"Tubo_Fluorescente_{i + 1}", pasillo.transform, new Vector3(xTubos[i], AlturaLibre - 0.1f, 3.6f), new Vector3(1.2f, 0.06f, 0.12f), matTubo);
    }

    // Oficinas UAGD, CPD y Bienestar en la caja x 19..25, z 11.4..21 del 1.er piso
    static void ConstruirOficinasPrimerPiso(Transform estructura, Transform mobiliario, Transform etiquetas)
    {
        Transform muroSur = estructura.Find("Muros_Interiores/Muro_Escaleras_Sur_Oeste");
        if (muroSur != null) UnityEngine.Object.DestroyImmediate(muroSur.gameObject);

        GameObject ofi = CrearGrupo("Oficinas_UAGD_CPD_Bienestar_P1", estructura);
        Material matRollUp = ObtenerOCrearMaterial("Mat_RollUp_Blanco", new Color(0.95f, 0.95f, 0.95f), 0f, 0.3f);

        CrearMuroHorizontalConPuerta("Muro_P1_Acceso_UAGD", ofi.transform, XInicioCuerpo, 22.0f, 11.4f, 19.2f, 20.2f, matPared, matMarco, matPuertaMadera, true);
        CrearMuroHorizontalConPuerta("Muro_P1_Acceso_CPD", ofi.transform, 22.0f, 25.0f, 11.4f, 23.0f, 24.0f, matPared, matMarco, matVidrioCorrediza, true);
        CrearCaja("Vidrio_P1_Div_UAGD_CPD", ofi.transform, new Vector3(22.0f, AlturaLibre * 0.5f, 16.2f), new Vector3(0.04f, AlturaLibre - 0.2f, 9.6f), matVidrioVentana);
        CrearMuroHorizontalConPuerta("Muro_P1_CPD_Bienestar", ofi.transform, 22.0f, 25.0f, 16.2f, 23.0f, 24.0f, matPared, matMarco, matVidrioCorrediza, true);

        CrearCaja("Escritorio_UAGD_P1", mobiliario, new Vector3(20.5f, 0.38f, 18.3f), new Vector3(1.6f, 0.76f, 0.7f), matMadera);
        CrearCaja("Silla_UAGD_P1", mobiliario, new Vector3(20.5f, 0.25f, 17.4f), new Vector3(0.45f, 0.5f, 0.45f), matMarco);
        CrearCaja("Escritorio_CPD_P1", mobiliario, new Vector3(23.5f, 0.38f, 13.2f), new Vector3(1.6f, 0.76f, 0.7f), matMadera);
        CrearCaja("Silla_CPD_P1", mobiliario, new Vector3(23.5f, 0.25f, 12.3f), new Vector3(0.45f, 0.5f, 0.45f), matMarco);
        CrearCaja("Escritorio_Bienestar_P1", mobiliario, new Vector3(23.5f, 0.38f, 19.0f), new Vector3(1.6f, 0.76f, 0.7f), matMadera);
        CrearCaja("Silla_Bienestar_P1", mobiliario, new Vector3(23.5f, 0.25f, 18.1f), new Vector3(0.45f, 0.5f, 0.45f), matMarco);

        CrearPlacaOficina(etiquetas, "UAGD", "UAGD", new Vector3(19.6f, 2.6f, 11.2f), 0f, 0.8f, 0.9f);
        CrearPlacaOficina(etiquetas, "CPD", "CPD", new Vector3(24.0f, 2.6f, 11.2f), 0f, 0.8f, 0.9f);
        CrearPlacaOficina(etiquetas, "Bienestar", "BIENESTAR", new Vector3(23.5f, 2.6f, 16.31f), 180f, 1.6f, 0.8f);

        CrearCaja("RollUp_Base_P1", mobiliario, new Vector3(22.2f, 0.05f, 9.6f), new Vector3(0.9f, 0.1f, 0.5f), matPortalGris);
        CrearCaja("RollUp_Banner_P1", mobiliario, new Vector3(22.2f, 1.1f, 9.6f), new Vector3(0.8f, 2.0f, 0.03f), matRollUp);
        CrearTextoPlaca("Texto_RollUp_P1", etiquetas, "ADMISIÓN\nESTUDIANTIL", new Vector3(22.2f, 1.5f, 9.63f), 180f, 0.9f, 2.2f);
    }

    static void CrearPlacaOficina(Transform padre, string nombre, string texto, Vector3 pos, float rotY, float ancho, float tam)
    {
        Material matAzul = ObtenerOCrearMaterial("Mat_Senal_Azul", new Color(0.10f, 0.35f, 0.80f), 0f, 0.4f);
        GameObject placa = CrearCaja("Placa_" + nombre, padre, pos, new Vector3(ancho, 0.3f, 0.03f), matAzul);
        placa.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        float dz = rotY == 0f ? -0.03f : 0.03f;
        CrearTextoPlaca("Texto_Placa_" + nombre, padre, texto, pos + new Vector3(0f, 0f, dz), rotY, tam, ancho);
    }

    // Mesa larga al final del pasillo (pisos 1 y 2), con sillas a ambos lados
    static void ConstruirMesasLargasPasillo(Transform mobiliario, string sufijo)
    {
        GameObject grupo = CrearGrupo($"Mesas_Pasillo_{sufijo}", mobiliario);
        CrearCaja($"Mesa_Larga_{sufijo}", grupo.transform, new Vector3(72.0f, 0.38f, 9.4f), new Vector3(4.2f, 0.76f, 0.9f), matMadera);
        for (int k = 0; k < 3; k++)
        {
            float xs = 70.6f + k * 1.4f;
            CrearCaja($"Silla_Mesa_{sufijo}_N{k + 1}", grupo.transform, new Vector3(xs, 0.25f, 8.6f), new Vector3(0.45f, 0.5f, 0.45f), matMarco);
            CrearCaja($"Silla_Mesa_{sufijo}_S{k + 1}", grupo.transform, new Vector3(xs, 0.25f, 10.2f), new Vector3(0.45f, 0.5f, 0.45f), matMarco);
        }
    }

    static void ConstruirDetallesPasilloPrimerPiso(Transform padre)
    {
        GameObject detalles = CrearGrupo("Pasillo_Detalles_P1", padre);

        float[] xPuertasNorte = { 40.2f, 44.0f, 63.0f };
        int[] numNorte = { 101, 103, 105 };
        for (int i = 0; i < xPuertasNorte.Length; i++)
            CrearPlacaAula(detalles.transform, numNorte[i], xPuertasNorte[i] - 0.8f, 11.2f, 0f);

        float[] xPuertasSur = { 42.4f, 46.2f, 65.2f, 69.2f };
        int[] numSur = { 102, 104, 106, 107 };
        for (int i = 0; i < xPuertasSur.Length; i++)
            CrearPlacaAula(detalles.transform, numSur[i], xPuertasSur[i] - 0.8f, 7.6f, 180f);

        Material matAzul = ObtenerOCrearMaterial("Mat_Senal_Azul", new Color(0.10f, 0.35f, 0.80f), 0f, 0.4f);
        Material matBlanco = ObtenerOCrearMaterial("Mat_Panel_Blanco", new Color(0.95f, 0.95f, 0.95f), 0f, 0.3f);
        Material matNegro = ObtenerOCrearMaterial("Mat_Cartel_Negro", new Color(0.05f, 0.05f, 0.06f), 0f, 0.6f);
        Material matRojo = ObtenerOCrearMaterial("Mat_Pulsador_Rojo", new Color(0.90f, 0.05f, 0.05f), 0f, 0.5f);
        Material matBasRojo = ObtenerOCrearMaterial("Mat_Basurero_Rojo", new Color(0.85f, 0.10f, 0.10f));
        Material matBasOscuro = ObtenerOCrearMaterial("Mat_Basurero_Oscuro", new Color(0.15f, 0.15f, 0.17f));

        CrearCaja("Senal_PISO_1", detalles.transform, new Vector3(21.5f, 2.75f, 11.2f), new Vector3(1.6f, 0.45f, 0.04f), matAzul);
        CrearTextoPlaca("Texto_PISO_1", detalles.transform, "PISO #1", new Vector3(21.5f, 2.75f, 11.17f), 0f, 2.0f, 1.6f);

        CrearCaja("Directorio_Azul", detalles.transform, new Vector3(21.5f, 1.85f, 11.2f), new Vector3(2.2f, 0.9f, 0.04f), matAzul);
        CrearTextoPlaca("Texto_Directorio", detalles.transform, "CPD - FACULTATIVO\nUNIDAD DE APOYO A LA GESTIÓN DOCENTE\nUNIDAD DE EXTENSIÓN\nAULAS 101 - 107", new Vector3(21.5f, 1.85f, 11.17f), 0f, 0.8f, 2.1f);

        CrearCaja("Cartel_QR_Negro", detalles.transform, new Vector3(73.5f, 1.6f, 7.56f), new Vector3(0.9f, 0.7f, 0.04f), matNegro);
        CrearCaja("Cartel_QR_Cuadro", detalles.transform, new Vector3(73.5f, 1.6f, 7.53f), new Vector3(0.4f, 0.4f, 0.01f), matBlanco);
        CrearCaja("Pulsador_Alarma_Rojo", detalles.transform, new Vector3(75.2f, 1.2f, 7.55f), new Vector3(0.14f, 0.14f, 0.06f), matRojo);

        CrearCaja("Basurero_Plastico_Rojo", detalles.transform, new Vector3(74.4f, 0.45f, 8.1f), new Vector3(0.5f, 0.9f, 0.5f), matBasRojo);
        CrearCaja("Basurero_Oscuro_Fondo", detalles.transform, new Vector3(60.5f, 0.45f, 7.9f), new Vector3(0.5f, 0.9f, 0.5f), matBasOscuro);
        Material matBasAmarilloTerraza = ObtenerOCrearMaterial("Mat_Basurero_Amarillo", new Color(0.95f, 0.80f, 0.10f));
        Material matBasVerdeTerraza = ObtenerOCrearMaterial("Mat_Basurero_Verde", new Color(0.12f, 0.55f, 0.25f));
        CrearCaja("Basurero_Amarillo_Terraza", detalles.transform, new Vector3(18.4f, 0.45f, 11.0f), new Vector3(0.5f, 0.9f, 0.5f), matBasAmarilloTerraza);
        CrearCaja("Basurero_Verde_Terraza", detalles.transform, new Vector3(18.4f, 0.45f, 9.8f), new Vector3(0.5f, 0.9f, 0.5f), matBasVerdeTerraza);
    }

    static void CrearPlacaAula(Transform padre, int numero, float x, float z, float rotY)
    {
        Material matAzul = ObtenerOCrearMaterial("Mat_Senal_Azul", new Color(0.10f, 0.35f, 0.80f), 0f, 0.4f);
        GameObject placa = CrearCaja($"Placa_Aula_{numero}", padre, new Vector3(x, 2.6f, z), new Vector3(0.6f, 0.3f, 0.03f), matAzul);
        placa.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        float dz = rotY == 0f ? -0.03f : 0.03f;
        CrearTextoPlaca($"Texto_Placa_Aula_{numero}", padre, $"AULA {numero}", new Vector3(x, 2.6f, z + dz), rotY, 0.9f, 0.6f);
    }

    static void CrearTextoPlaca(string nombre, Transform padre, string texto, Vector3 pos, float rotY, float tam, float ancho)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.text = texto;
        tmp.fontSize = tam;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.rectTransform.sizeDelta = new Vector2(ancho, 1.0f);
    }

    static void CrearTextoPasillo(string nombre, Transform padre, string texto, Vector3 pos)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.text = texto;
        tmp.fontSize = 2.6f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.rectTransform.sizeDelta = new Vector2(2.2f, 1.6f);
    }

    // =========================================================================
    // NIVEL 1: SEGUNDO PISO (Y = 3.70) - TERRAZA CUBIERTA + AULAS + ASCENSORES
    // =========================================================================
    static void ConstruirSegundoPisoNivel(
        Transform raiz,
        List<Fuego> fuegosIniciales,
        List<Fuego> fuegosPropagacion,
        List<Light> lucesAlarma,
        List<Light> lucesNormales,
        List<SenalSalidaEmergencia> senales)
    {
        GameObject nivel = CrearGrupo("Primer_Piso", raiz, new Vector3(0f, PasoPiso, 0f));
        GameObject estructura = CrearGrupo("Estructura", nivel.transform);
        GameObject terraza = CrearGrupo("Terraza_Azotea_Cubierta", nivel.transform);
        GameObject escaleras = CrearGrupo("Escaleras_U_P1_P2", nivel.transform);
        GameObject ascensores = CrearGrupo("Ascensores_P1", nivel.transform);
        GameObject etiquetas = CrearGrupo("Etiquetas_Ambientes", nivel.transform);
        GameObject mobiliario = CrearGrupo("Mobiliario_Basico", nivel.transform);
        GameObject emergencia = CrearGrupo("Emergencia_PrimerPiso", nivel.transform);

        CrearCaja("Piso_Terraza", terraza.transform,
            new Vector3(XInicioCuerpo * 0.5f, 0.01f, FondoTotal * 0.5f),
            new Vector3(XInicioCuerpo - 0.1f, 0.02f, FondoTotal - 0.1f), matEscalera);

        CrearBarandalTerraza("Barandal_Terraza_Oeste", terraza.transform, new Vector3(0.20f, 0f, 0.20f), new Vector3(0.20f, 0f, FondoTotal - 0.20f));
        CrearBarandalTerraza("Barandal_Terraza_Norte", terraza.transform, new Vector3(0.20f, 0f, FondoTotal - 0.20f), new Vector3(XInicioCuerpo - 0.15f, 0f, FondoTotal - 0.20f));
        CrearBarandalTerraza("Barandal_Terraza_Sur", terraza.transform, new Vector3(0.20f, 0f, 0.20f), new Vector3(XInicioCuerpo - 0.15f, 0f, 0.20f));

        CrearBancaMadera("Silla_Terraza_Sup_1", terraza.transform, new Vector3(2.2f, 0f, 16.5f), new Vector3(1.5f, 0.55f, 7.2f), matMadera);
        CrearBancaMadera("Silla_Terraza_Sup_2", terraza.transform, new Vector3(9.2f, 0f, 16.5f), new Vector3(1.5f, 0.55f, 7.2f), matMadera);
        CrearBancaMadera("Silla_Terraza_Sup_3", terraza.transform, new Vector3(16.6f, 0f, 16.5f), new Vector3(1.5f, 0.55f, 7.2f), matMadera);
        CrearBancaMadera("Silla_Terraza_Inf_1", terraza.transform, new Vector3(2.2f, 0f, 4.6f), new Vector3(1.5f, 0.55f, 7.6f), matMadera);
        CrearBancaMadera("Silla_Terraza_Inf_2", terraza.transform, new Vector3(16.6f, 0f, 4.6f), new Vector3(1.5f, 0.55f, 7.6f), matMadera);

        // Interior estándar ampliado (X: 19..82) + Ascensores frente a escaleras
        ConstruirInteriorEstandar(estructura.transform, mobiliario.transform, etiquetas.transform, 100, true, true, false, false);
        ConstruirBloqueAscensores(ascensores.transform, "P1", false);

        CrearLosaConHuecoEscalera("Losa_Techo_Piso2_SueloP2", estructura.transform, AlturaLibre, 0f, AnchoTotal, matLosa);
        ConstruirEscaleraEnU(escaleras.transform, "P1_P2", PasoPiso);

        CrearEtiqueta("Label_Terraza", etiquetas.transform, "TERRAZA / AZOTEA", new Vector3(9.5f, 2.8f, 10.5f), 0f);
        ConstruirDetallesPasilloPrimerPiso(nivel.transform);
        ConstruirMesasLargasPasillo(mobiliario.transform, "P1");
        ConstruirOficinasPrimerPiso(estructura.transform, mobiliario.transform, etiquetas.transform);

        AgregarFuegosConfigurados(emergencia.transform, "P1_Peq", new[]
        {
            new Vector3(38.0f, 0f, 9.4f)
        }, fuegosIniciales, false, 0.72f, 1.35f);
        AgregarFuegosConfigurados(emergencia.transform, "P1_Grande", new[]
        {
            new Vector3(48.5f, 0f, 15.0f)
        }, fuegosIniciales, true, 1.45f, 2.2f);
        AgregarFuegosConfigurados(emergencia.transform, "P1_Prop", new[]
        {
            new Vector3(62.0f, 0f, 4.5f),
            new Vector3(71.0f, 0f, 12.6f)
        }, fuegosPropagacion, false, 0.8f, 1.55f);

        InstanciarPrefab(RutaPrefabAlarma, "Marcador_Alarma_P1", emergencia.transform, new Vector3(31.55f, 1.45f, 11.25f), Quaternion.identity);
        CrearSenalSalida("Marcador_Salida_P1_Esc", emergencia.transform, new Vector3(28.2f, 2.75f, 11.4f), Quaternion.identity, senales);
        CrearSenalSalida("Marcador_Salida_P1_Terraza", emergencia.transform, new Vector3(23.5f, 3.15f, 10.6f), Quaternion.Euler(0f, 90f, 0f), senales);

        AgregarLucesNivel(nivel.transform, emergencia.transform, "P1", lucesAlarma, lucesNormales);
    }

    // =========================================================================
    // NIVELES 2, 3 Y 4: SEGUNDO, TERCER Y CUARTO PISO
    // =========================================================================
    static void ConstruirPisoSuperior(
        Transform raiz,
        string nombreNivel,
        int indicePiso,
        int baseAula,
        bool tieneEscaleraArriba,
        bool esCuartoPisoLabsYAuditorio,
        List<Fuego> fuegosIniciales,
        List<Fuego> fuegosPropagacion,
        List<Light> lucesAlarma,
        List<Light> lucesNormales,
        List<SenalSalidaEmergencia> senales)
    {
        GameObject nivel = CrearGrupo(nombreNivel, raiz, new Vector3(0f, indicePiso * PasoPiso, 0f));
        GameObject estructura = CrearGrupo("Estructura", nivel.transform);
        GameObject escaleras = CrearGrupo($"Escaleras_U_P{indicePiso}", nivel.transform);
        GameObject ascensores = CrearGrupo($"Ascensores_P{indicePiso}", nivel.transform);
        GameObject etiquetas = CrearGrupo("Etiquetas_Ambientes", nivel.transform);
        GameObject mobiliario = CrearGrupo("Mobiliario_Basico", nivel.transform);
        GameObject emergencia = CrearGrupo($"Emergencia_{nombreNivel}", nivel.transform);

        // Cuerpo principal ampliado (X: 19..82) + Ascensores frente a escaleras
        ConstruirInteriorEstandar(estructura.transform, mobiliario.transform, etiquetas.transform, baseAula, false, false, esCuartoPisoLabsYAuditorio, esCuartoPisoLabsYAuditorio);
        ConstruirBloqueAscensores(ascensores.transform, $"P{indicePiso}", false);

        // Muros exteriores del ala Oeste sobre la terraza (X: 0..19)
        GameObject alaOeste = CrearGrupo("Ala_Oeste_SobreTerraza", estructura.transform);
        CrearMuroVerticalConVentana("Muro_Oeste_Sur_Vent", alaOeste.transform, 0f, 0f, 7.4f, 1.2f, 6.2f, matPared, matMarco, matVidrioVentana);
        CrearMuroVerticalConVentana("Muro_Oeste_Centro", alaOeste.transform, 0f, 7.4f, 11.4f, 8.2f, 10.6f, matPared, matMarco, matVidrioVentana);
        CrearMuroVerticalConVentana("Muro_Oeste_Norte_Vent", alaOeste.transform, 0f, 11.4f, FondoTotal, 12.6f, 19.6f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Oeste_Norte_Ext", alaOeste.transform, 0f, XInicioCuerpo, FondoTotal, 3.0f, 15.5f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Oeste_Sur_Ext", alaOeste.transform, 0f, XInicioCuerpo, 0f, 3.0f, 15.5f, matPared, matMarco, matVidrioVentana);

        if (esCuartoPisoLabsYAuditorio)
        {
            MobiliarioEdificio.ConstruirAuditorio(estructura.transform, mobiliario.transform, etiquetas.transform, matPared, matMarco, matVidrioVentana);
        }
        else
        {
            CrearMuroHorizontalConPuerta("Muro_AulaOesteNorte_Sur", alaOeste.transform, 0f, XInicioCuerpo, 11.4f, 15.0f, 16.5f, matPared, matMarco, matPuertaMadera, true);
            CrearMuroHorizontalConPuerta("Muro_AulaOesteSur_Norte", alaOeste.transform, 0f, XInicioCuerpo, 7.4f, 15.0f, 16.5f, matVidrioVentana, matMarco, matVidrioCorrediza, false);
            ConstruirOficinasDecanato(alaOeste.transform, mobiliario.transform, etiquetas.transform, indicePiso);
            if (indicePiso == 2)
                ConstruirMesasLargasPasillo(mobiliario.transform, "P2");

            // Ala Oeste: P2 sin aulas (7 en total); P3 con una sola aula en el ala (8 en total)
            if (indicePiso == 3)
            {
                MobiliarioEdificio.EquiparAula(mobiliario.transform, $"Aula_{baseAula + 8}", 0.2f, 18.8f, 11.5f, 20.8f, true, true);
                CrearEtiqueta($"Label_Aula_{baseAula + 8}", etiquetas.transform, $"AULA {baseAula + 8}", new Vector3(9.5f, 2.8f, 16.2f), 0f);
            }
        }

        if (tieneEscaleraArriba)
        {
            CrearLosaConHuecoEscalera($"Losa_Techo_Piso{indicePiso}", estructura.transform, AlturaLibre, 0f, AnchoTotal, matLosa);
            ConstruirEscaleraEnU(escaleras.transform, $"P{indicePiso}_P{indicePiso + 1}", PasoPiso);
        }
        else
        {
            // Último piso (4to): losa de techo con hueco de escalera y tramo final que sube al techo
            CrearLosaConHuecoEscalera("Losa_Techo_Final", estructura.transform, AlturaLibre, 0f, AnchoTotal, matLosa);
            ConstruirEscaleraEnU(escaleras.transform, $"P{indicePiso}_Techo", PasoPiso);
            // Barandal_P4_BordeHueco eliminado a pedido: ya no se genera.
        }

        if (indicePiso == 2)
            CrearSenalPiso(mobiliario.transform, "Senal_PISO_2", "PISO #2", new Vector3(21.5f, 2.75f, 11.2f));

        if (esCuartoPisoLabsYAuditorio)
            ConstruirHallCuartoPiso(estructura.transform, mobiliario.transform, etiquetas.transform);

        string tag = $"P{indicePiso}";
        AgregarFuegosConfigurados(emergencia.transform, $"{tag}_Peq", new[]
        {
            new Vector3(48.5f, 0f, 9.4f)
        }, fuegosIniciales, false, 0.72f, 1.35f);
        AgregarFuegosConfigurados(emergencia.transform, $"{tag}_Grande", new[]
        {
            new Vector3(62.0f, 0f, 4.2f)
        }, fuegosIniciales, true, 1.45f, 2.2f);
        AgregarFuegosConfigurados(emergencia.transform, $"{tag}_Prop", new[]
        {
            new Vector3(12.0f, 0f, 15.5f)
        }, fuegosPropagacion, indicePiso >= 3, indicePiso >= 3 ? 1.35f : 0.8f, indicePiso >= 3 ? 2.1f : 1.55f);

        InstanciarPrefab(RutaPrefabAlarma, $"Marcador_Alarma_{tag}", emergencia.transform, new Vector3(31.55f, 1.45f, 11.25f), Quaternion.identity);
        CrearSenalSalida($"Marcador_Salida_{tag}_Esc", emergencia.transform, new Vector3(28.2f, 2.75f, 11.4f), Quaternion.identity, senales);

        AgregarLucesNivel(nivel.transform, emergencia.transform, tag, lucesAlarma, lucesNormales);
    }

    // =========================================================================
    // INTERIOR ESTÁNDAR AMPLIADO (X: 19..82)
    // Aulas 1..6 / Labs 41..46 = 11.4 m (6+ filas); Aula 7 / Lab 47 = 8.4 m (se queda igual)
    // =========================================================================
    static void ConstruirInteriorEstandar(Transform estructura, Transform mobiliario, Transform etiquetas, int baseAula, bool tienePuertaTerraza, bool conSillasZonaAbierta, bool esLaboratorio, bool omitirMuroOestePorAuditorio)
    {
        GameObject ext = CrearGrupo("Muros_Exteriores", estructura);
        GameObject intl = CrearGrupo("Muros_Interiores", estructura);

        if (!omitirMuroOestePorAuditorio)
        {
            CrearMuroVertical("Muro_Oeste_Escaleras", ext.transform, XInicioCuerpo, 11.4f, FondoTotal, matPared);
            if (tienePuertaTerraza)
                MobiliarioEdificio.ConstruirEntradaTerrazaVidrio(estructura, mobiliario);
            CrearMuroVertical("Muro_Oeste_Direccion", ext.transform, XInicioCuerpo, 0f, 7.4f, matPared);
        }

        // Muro Este (X = 82.0)
        CrearMuroVertical("Muro_Este", ext.transform, AnchoTotal, 0f, FondoTotal, matPared);

        // --- MURO NORTE (Z = 21.0) ---
        if (esLaboratorio)
            CrearMuroHorizontalConVentana("Muro_Norte_Escaleras", ext.transform, XInicioCuerpo, 31.4f, FondoTotal, 26.0f, 29.6f, matPared, matMarco, matVidrioVentana);
        else
            CrearMuroHorizontal("Muro_Norte_Escaleras", ext.transform, XInicioCuerpo, 31.4f, FondoTotal, matPared);
        CrearMuroHorizontalConVentana("Muro_Norte_Aula1", ext.transform, 31.4f, 42.8f, FondoTotal, 33.4f, 40.8f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Norte_Aula3", ext.transform, 42.8f, 54.2f, FondoTotal, 44.8f, 52.2f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Norte_Aula5", ext.transform, 54.2f, 65.6f, FondoTotal, 56.2f, 63.6f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConDosVentanas("Muro_Norte_ZonaAbierta", ext.transform, 65.6f, 76.2f, FondoTotal, 67.2f, 70.2f, 71.8f, 74.8f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Norte_BanoM", ext.transform, 76.2f, AnchoTotal, FondoTotal, 78.2f, 80.0f, matPared, matMarco, matVidrioVentana);

        // --- MURO SUR (Z = 0.0) ---
        CrearMuroHorizontalConVentana("Muro_Sur_Dir1", ext.transform, XInicioCuerpo, 25.4f, 0f, 20.6f, 24.0f, matPared, matMarco, matVidrioVentana);
        ConstruirHabitacionesTrasAscensores(estructura, mobiliario, baseAula);
        CrearMuroHorizontalConVentana("Muro_Sur_Aula2", ext.transform, 33.6f, 45.0f, 0f, 35.6f, 43.0f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Sur_Aula4", ext.transform, 45.0f, 56.4f, 0f, 47.0f, 54.4f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Sur_Aula6", ext.transform, 56.4f, 67.8f, 0f, 58.4f, 65.8f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Sur_Aula7", ext.transform, 67.8f, 76.2f, 0f, 69.8f, 74.2f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Sur_BanoF", ext.transform, 76.2f, AnchoTotal, 0f, 78.4f, 79.8f, matPared, matMarco, matVidrioVentana);

        // --- CAJA DE ESCALERAS ABIERTA AL PASILLO (X: 25.0..31.4) ---
        CrearMuroHorizontal("Muro_Escaleras_Sur_Oeste", intl.transform, XInicioCuerpo, EscXMin, 11.4f, matPared);
        CrearMuroVertical("Muro_Escaleras_Oeste_Caja", intl.transform, EscXMin, 11.4f, FondoTotal, matPared);
        CrearMuroVertical("Muro_Escaleras_Este_Caja", intl.transform, EscXMax, 11.4f, FondoTotal, matPared);

        // --- FILA NORTE: AULA 1 (31.4..42.8), AULA 3 (42.8..54.2), AULA 5 (54.2..65.6), BAÑO M (76.2..82.0) ---
        CrearMuroHorizontalConPuerta("Muro_Aula1_Sur", intl.transform, 31.4f, 42.8f, 11.4f, 40.2f, 41.6f, matPared, matMarco, matPuertaMadera, true);
        CrearMuroVertical("Div_A1_A3", intl.transform, 42.8f, 11.4f, FondoTotal, matPared);

        CrearMuroHorizontalConPuerta("Muro_Aula3_Sur", intl.transform, 42.8f, 54.2f, 11.4f, 44.0f, 45.4f, matPared, matMarco, matPuertaMadera, true);
        CrearMuroVertical("Div_A3_A5", intl.transform, 54.2f, 11.4f, FondoTotal, matPared);

        CrearMuroHorizontalConPuerta("Muro_Aula5_Sur", intl.transform, 54.2f, 65.6f, 11.4f, 63.0f, 64.4f, matPared, matMarco, matPuertaMadera, true);
        CrearMuroVertical("Div_A5_Abierta", intl.transform, 65.6f, 11.4f, FondoTotal, matPared);

        CrearMuroVertical("Muro_BanoM_Oeste", intl.transform, 76.2f, 11.4f, FondoTotal, matPared);
        CrearMuroHorizontalConPuerta("Muro_BanoM_Sur", intl.transform, 76.2f, AnchoTotal, 11.4f, 78.2f, 79.6f, matPared, matMarco, null, true);

        // --- FILA SUR: DIRECCION (19.0..25.4), ASCENSORES (25.4..33.6), AULA 2 (33.6..45.0), AULA 4 (45.0..56.4), AULA 6 (56.4..67.8), AULA 7 (67.8..76.2), BAÑO F (76.2..82.0) ---
        CrearMuroHorizontalConPuerta("Muro_Dir1_Norte", intl.transform, XInicioCuerpo, 25.4f, 7.4f, 23.0f, 24.4f, matPared, matMarco, matPuertaMadera, false);
        CrearMuroVerticalConPuerta("Div_D1_Asc", intl.transform, 25.4f, 0f, 7.4f, 0.9f, 2.0f, matPared, matMarco);
        CrearMuroVertical("Div_Asc_A2", intl.transform, 33.6f, 0f, 7.4f, matPared);

        CrearMuroHorizontalConPuerta("Muro_Aula2_Norte", intl.transform, 33.6f, 45.0f, 7.4f, 42.4f, 43.8f, matPared, matMarco, matPuertaMadera, false);
        CrearMuroVertical("Div_A2_A4", intl.transform, 45.0f, 0f, 7.4f, matPared);

        CrearMuroHorizontalConPuerta("Muro_Aula4_Norte", intl.transform, 45.0f, 56.4f, 7.4f, 46.2f, 47.6f, matPared, matMarco, matPuertaMadera, false);
        CrearMuroVertical("Div_A4_A6", intl.transform, 56.4f, 0f, 7.4f, matPared);

        CrearMuroHorizontalConPuerta("Muro_Aula6_Norte", intl.transform, 56.4f, 67.8f, 7.4f, 65.2f, 66.6f, matPared, matMarco, matPuertaMadera, false);
        CrearMuroVertical("Div_A6_A7", intl.transform, 67.8f, 0f, 7.4f, matPared);

        CrearMuroHorizontalConPuerta("Muro_Aula7_Norte", intl.transform, 67.8f, 76.2f, 7.4f, 69.2f, 70.6f, matPared, matMarco, matPuertaMadera, false);
        CrearMuroVertical("Div_A7_BF", intl.transform, 76.2f, 0f, 7.4f, matPared);

        CrearMuroHorizontalConPuerta("Muro_BanoF_Norte", intl.transform, 76.2f, AnchoTotal, 7.4f, 78.2f, 79.6f, matPared, matMarco, matPuertaMadera, false);

        if (conSillasZonaAbierta)
        {
            CrearBancaMadera("Silla_ZonaAbierta_1", mobiliario, new Vector3(67.6f, 0f, 16.4f), new Vector3(1.5f, 0.55f, 6.8f), matMadera);
            CrearBancaMadera("Silla_ZonaAbierta_2", mobiliario, new Vector3(71.0f, 0f, 16.4f), new Vector3(1.5f, 0.55f, 6.8f), matMadera);
            CrearBancaMadera("Silla_ZonaAbierta_3", mobiliario, new Vector3(74.4f, 0f, 16.4f), new Vector3(1.5f, 0.55f, 6.8f), matMadera);
        }

        CrearCaja("Escritorio_Dir1", mobiliario, new Vector3(22.0f, 0.4f, 3.2f), new Vector3(2.2f, 0.8f, 1.0f), matMadera);

        // 3.er y 4.º piso: la zona abierta del final del pasillo pasa a ser un aula-depósito cerrada
        bool conDeposito = baseAula >= 300;
        string pref = esLaboratorio ? "LAB" : "AULA";
        if (esLaboratorio)
        {
            MobiliarioEdificio.EquiparLaboratorio(mobiliario, $"LabMac_{baseAula + 1}", 31.5f, 42.7f, 11.5f, 20.8f, true, true, true);
            MobiliarioEdificio.EquiparLaboratorio(mobiliario, $"LabMac_{baseAula + 2}", 33.7f, 44.9f, 0.2f, 7.3f, false, true, true);
            MobiliarioEdificio.EquiparLaboratorio(mobiliario, $"Lab_{baseAula + 3}", 42.9f, 54.1f, 11.5f, 20.8f, true, false);
            MobiliarioEdificio.EquiparLaboratorio(mobiliario, $"Lab_{baseAula + 4}", 45.1f, 56.3f, 0.2f, 7.3f, false, false);
            MobiliarioEdificio.EquiparLaboratorio(mobiliario, $"Lab_{baseAula + 5}", 54.3f, 65.5f, 11.5f, 20.8f, true, true);
            MobiliarioEdificio.EquiparLaboratorio(mobiliario, $"Lab_{baseAula + 6}", 56.5f, 67.7f, 0.2f, 7.3f, false, true);
            MobiliarioEdificio.EquiparLaboratorio(mobiliario, $"Lab_{baseAula + 7}", 67.9f, 76.1f, 0.2f, 7.3f, false, false);
            if (!conDeposito)
            {
                MobiliarioEdificio.EquiparLaboratorio(mobiliario, $"Lab_{baseAula + 8}", 65.7f, 76.1f, 11.5f, 20.8f, true, true);
                CrearEtiqueta($"Label_Lab_{baseAula + 8}", etiquetas, $"LAB {baseAula + 8}", new Vector3(70.9f, 2.8f, 16.2f), 0f);
            }
        }
        else
        {
            if (baseAula == 300)
                MobiliarioEdificio.EquiparLaboratorio(mobiliario, $"LabComputo_{baseAula + 1}", 31.5f, 42.7f, 11.5f, 20.8f, true, true, true); // origen del incendio
            else
                MobiliarioEdificio.EquiparAula(mobiliario, $"Aula_{baseAula + 1}", 31.5f, 42.7f, 11.5f, 20.8f, true, true);
            MobiliarioEdificio.EquiparAula(mobiliario, $"Aula_{baseAula + 2}", 33.7f, 44.9f, 0.2f, 7.3f, false, true);
            MobiliarioEdificio.EquiparAula(mobiliario, $"Aula_{baseAula + 3}", 42.9f, 54.1f, 11.5f, 20.8f, true, false);
            MobiliarioEdificio.EquiparAula(mobiliario, $"Aula_{baseAula + 4}", 45.1f, 56.3f, 0.2f, 7.3f, false, false);
            MobiliarioEdificio.EquiparAula(mobiliario, $"Aula_{baseAula + 5}", 54.3f, 65.5f, 11.5f, 20.8f, true, true);
            MobiliarioEdificio.EquiparAula(mobiliario, $"Aula_{baseAula + 6}", 56.5f, 67.7f, 0.2f, 7.3f, false, true);
            MobiliarioEdificio.EquiparAula(mobiliario, $"Aula_{baseAula + 7}", 67.9f, 76.1f, 0.2f, 7.3f, false, false);
        }

        if (conDeposito)
            ConstruirDepositoFinal(estructura, mobiliario, etiquetas, baseAula);

        CrearEtiqueta("Label_Pasillo", etiquetas, "PASILLO", new Vector3(52.0f, 2.8f, 9.4f), 0f);
        CrearEtiqueta("Label_Dir1", etiquetas, "DIRECCION", new Vector3(22.2f, 2.8f, 4.0f), 180f);
        CrearEtiqueta("Label_A1", etiquetas, esLaboratorio ? $"LAB MAC {baseAula + 1}" : (baseAula == 300 ? $"LAB COMPUTO {baseAula + 1}" : $"{pref} {baseAula + 1}"), new Vector3(37.1f, 2.8f, 16.2f), 0f);
        CrearEtiqueta("Label_A2", etiquetas, esLaboratorio ? $"LAB MAC {baseAula + 2}" : $"{pref} {baseAula + 2}", new Vector3(39.3f, 2.8f, 3.7f), 180f);
        CrearEtiqueta("Label_A3", etiquetas, $"{pref} {baseAula + 3}", new Vector3(48.5f, 2.8f, 16.2f), 0f);
        CrearEtiqueta("Label_A4", etiquetas, $"{pref} {baseAula + 4}", new Vector3(50.7f, 2.8f, 3.7f), 180f);
        CrearEtiqueta("Label_A5", etiquetas, $"{pref} {baseAula + 5}", new Vector3(59.9f, 2.8f, 16.2f), 0f);
        CrearEtiqueta("Label_A6", etiquetas, $"{pref} {baseAula + 6}", new Vector3(62.1f, 2.8f, 3.7f), 180f);
        CrearEtiqueta("Label_A7", etiquetas, $"{pref} {baseAula + 7}", new Vector3(72.0f, 2.8f, 3.7f), 180f);
        CrearEtiqueta("Label_BM", etiquetas, "BAÑO M", new Vector3(79.1f, 2.8f, 16.2f), 0f);
        CrearEtiqueta("Label_BF", etiquetas, "BAÑO F", new Vector3(79.1f, 2.8f, 3.7f), 180f);
        ConstruirEquipamientoBanos(mobiliario);
    }

    // ===================== AULA-DEPÓSITO AL FINAL DEL PASILLO (3.er y 4.º piso) =====================
    // Ocupa X 65.6..76.2, Z 11.4..21.0 (antes zona abierta / Lab 8). Acceso por puerta doble que abre hacia adentro.
    static void ConstruirDepositoFinal(Transform estructura, Transform mobiliario, Transform etiquetas, int baseAula)
    {
        const float x1 = 65.6f, x2 = 76.2f, zS = 11.4f;
        float zN = FondoTotal;
        GameObject est = CrearGrupo($"Deposito_FinPasillo_{baseAula}", estructura);
        GameObject mob = CrearGrupo($"Deposito_Mobiliario_{baseAula}", mobiliario);
        Transform m = mob.transform;

        Material matCarton = ObtenerOCrearMaterial("Mat_Carton", new Color(0.62f, 0.45f, 0.27f), 0f, 0.15f);
        Material matNegro = ObtenerOCrearMaterial("Mat_Equipo_Negro", new Color(0.06f, 0.06f, 0.07f), 0.2f, 0.5f);
        Material matPlata = ObtenerOCrearMaterial("Mat_Franja_Plata", new Color(0.60f, 0.62f, 0.65f), 0.6f, 0.6f);
        Material matBlanco = ObtenerOCrearMaterial("Mat_Plastico_Blanco", new Color(0.95f, 0.95f, 0.94f), 0f, 0.45f);
        Material matRojo = ObtenerOCrearMaterial("Mat_Plastico_Rojo", new Color(0.80f, 0.10f, 0.08f), 0f, 0.45f);
        Material matVerde = ObtenerOCrearMaterial("Mat_Plastico_Verde", new Color(0.10f, 0.50f, 0.20f), 0f, 0.45f);
        Material matCortina = ObtenerOCrearMaterial("Mat_Cortina_AzulMarino", new Color(0.07f, 0.10f, 0.24f), 0f, 0.15f);
        Material matCartelera = ObtenerOCrearMaterial("Mat_Cartelera_Azul", new Color(0.10f, 0.25f, 0.62f), 0f, 0.3f);
        Material matMaderaOsc = ObtenerOCrearMaterial("Mat_Puerta_Madera_Oscura", new Color(0.33f, 0.19f, 0.10f), 0f, 0.4f);
        Material matPizarra = ObtenerOCrearMaterial("Mat_Pizarra_Blanca", new Color(0.97f, 0.97f, 0.97f), 0f, 0.8f);
        Material matMarcoClaro = matBarandal != null ? matBarandal : matMarco;

        // --- Cierre sur con puerta doble de madera oscura (abre hacia el norte = interior) ---
        CrearMuroHorizontalConPuertaDoble($"Muro_Deposito_Sur_{baseAula}", est.transform, x1, x2, zS, 66.6f, 68.4f, matPared, matMarco, matMaderaOsc, true);

        // Ventanales altos horizontales (sobrepuestos en ambas caras del muro)
        float altoV = Mathf.Clamp(AlturaLibre - AlturaPuerta - 0.12f, 0.25f, 0.5f);
        float yV = AlturaPuerta + (AlturaLibre - AlturaPuerta) * 0.5f;
        AgregarVentanaSobrepuesta($"VentanaAlta_Dep_{baseAula}", est.transform, 69.2f, 75.6f, zS, yV, altoV, matMarcoClaro);

        // Cartelera azul vertical en el muro (cara del pasillo)
        float zCaraPasillo = zS - GrosorPared * 0.5f - 0.02f;
        Decorativo(CrearCaja($"Cartelera_Azul_{baseAula}", est.transform, new Vector3(69.6f, 1.45f, zCaraPasillo), new Vector3(0.6f, 1.0f, 0.03f), matCartelera));

        // Contenedor rojo "PLÁSTICO" junto a la pared, en el pasillo
        GameObject cont = CrearGrupo($"Contenedor_PLASTICO_{baseAula}", m, new Vector3(70.6f, 0f, zS - GrosorPared * 0.5f - 0.32f));
        CrearCaja("Cuerpo", cont.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.55f, 0.9f, 0.5f), matRojo);
        Decorativo(CrearCaja("Tapa", cont.transform, new Vector3(0f, 0.93f, 0f), new Vector3(0.6f, 0.06f, 0.55f), matRojo));
        Decorativo(CrearCaja("Rotulo_PLASTICO", cont.transform, new Vector3(0f, 0.62f, -0.255f), new Vector3(0.4f, 0.1f, 0.01f), matBlanco));
        AgregarObstaculo(cont, new Vector3(0f, 0.45f, 0f), new Vector3(0.62f, 0.9f, 0.56f));

        // --- Cortinas plisadas azul marino en la pared exterior (norte) ---
        GameObject cort = CrearGrupo("Cortinas_Plisadas", m);
        float zCort = zN - GrosorPared * 0.5f - 0.08f;
        int iP = 0;
        for (float x = 65.9f; x < 75.9f; x += 0.18f, iP++)
            Decorativo(CrearCaja($"Pliegue_{iP}", cort.transform, new Vector3(x + 0.09f, AlturaLibre * 0.5f, zCort - (iP % 2) * 0.05f), new Vector3(0.17f, AlturaLibre - 0.3f, 0.03f), matCortina));
        Decorativo(CrearCaja("Riel_Cortinas", cort.transform, new Vector3(70.9f, AlturaLibre - 0.1f, zCort - 0.02f), new Vector3(10.2f, 0.04f, 0.06f), matMarcoClaro));

        // --- Pilas de cajas de cartón ---
        CrearPilaCajas("Pila_Cajas_A", m, new Vector3(73.6f, 0f, 13.4f), 3, 2, 3, matCarton, baseAula + 1);
        CrearPilaCajas("Pila_Cajas_B", m, new Vector3(71.6f, 0f, 19.6f), 3, 2, 2, matCarton, baseAula + 2);
        CrearPilaCajas("Pila_Cajas_C", m, new Vector3(66.5f, 0f, 19.2f), 2, 3, 3, matCarton, baseAula + 3);

        // --- Mesa de trabajo contra el muro oeste con CPUs apiladas y cajas encima ---
        GameObject mesa = CrearGrupo("Mesa_Trabajo_Deposito", m, new Vector3(66.3f, 0f, 16.5f));
        CrearCaja("Tablero", mesa.transform, new Vector3(0f, 0.74f, 0f), new Vector3(0.9f, 0.05f, 2.2f), matMadera);
        float[] lx = { -0.4f, 0.4f }; float[] lz = { -1.05f, 1.05f };
        foreach (float a in lx) foreach (float b in lz)
            Decorativo(CrearCaja("Pata", mesa.transform, new Vector3(a, 0.36f, b), new Vector3(0.05f, 0.72f, 0.05f), matMarco));
        CrearTorrePC("CPU_Mesa_1", mesa.transform, new Vector3(0f, 0.77f, -0.75f), false, matNegro, matPlata);
        CrearTorrePC("CPU_Mesa_2", mesa.transform, new Vector3(0f, 0.77f, -0.35f), false, matNegro, matPlata);
        CrearTorrePC("CPU_Mesa_3", mesa.transform, new Vector3(0f, 1.22f, -0.55f), true, matNegro, matPlata);
        Decorativo(CrearCaja("Caja_Mesa_1", mesa.transform, new Vector3(0f, 0.97f, 0.55f), new Vector3(0.5f, 0.4f, 0.5f), matCarton));
        Decorativo(CrearCaja("Caja_Mesa_2", mesa.transform, new Vector3(0.05f, 1.32f, 0.6f), new Vector3(0.4f, 0.3f, 0.4f), matCarton));
        Decorativo(CrearCaja("Cables_Mesa", mesa.transform, new Vector3(0.2f, 0.4f, -0.5f), new Vector3(0.02f, 0.7f, 0.02f), matNegro));
        AgregarObstaculo(mesa, new Vector3(0f, 0.6f, 0f), new Vector3(0.95f, 1.2f, 2.25f));
        CrearSillaPlastica("Silla_Mesa_Deposito", m, new Vector3(67.2f, 0f, 16.4f), 90f, matBlanco);
        CrearSillaPlastica("Silla_Oeste_Deposito", m, new Vector3(66.1f, 0f, 13.6f), 0f, matBlanco);

        // --- Torres negras apiladas contra el muro este ---
        GameObject torres = CrearGrupo("Torres_PC_Apiladas", m, new Vector3(75.7f, 0f, 18.1f));
        for (int i = 0; i < 3; i++)
            CrearTorrePC($"Torre_{i}", torres.transform, new Vector3(0f, 0f, -0.45f + i * 0.45f), false, matNegro, matPlata);
        CrearTorrePC("Torre_Acostada_1", torres.transform, new Vector3(0f, 0.45f, -0.25f), true, matNegro, matPlata);
        CrearTorrePC("Torre_Acostada_2", torres.transform, new Vector3(0f, 0.45f, 0.25f), true, matNegro, matPlata);
        AgregarObstaculo(torres, new Vector3(0f, 0.35f, 0f), new Vector3(0.55f, 0.7f, 1.4f));

        // --- Pizarra/panel blanco en el muro este y trípodes de estudio ---
        float xCaraEste = x2 - GrosorPared * 0.5f - 0.02f;
        Decorativo(CrearCaja("Pizarra_Panel_Blanco", m, new Vector3(xCaraEste, 1.45f, 15.6f), new Vector3(0.03f, 1.2f, 2.4f), matPizarra));
        Decorativo(CrearCaja("Pizarra_Marco", m, new Vector3(xCaraEste + 0.005f, 1.45f, 15.6f), new Vector3(0.025f, 1.28f, 2.48f), matMarcoClaro));
        CrearTripode("Tripode_Softbox", m, new Vector3(74.8f, 0f, 14.9f), true, matNegro, matBlanco);
        CrearTripode("Tripode_Sombrilla", m, new Vector3(74.8f, 0f, 16.5f), false, matNegro, matBlanco);

        // --- Listones/tablas de madera apoyados en la esquina NE ---
        GameObject tablas = CrearGrupo("Tablas_Apoyadas", m, new Vector3(75.75f, 0f, 20.1f));
        for (int i = 0; i < 4; i++)
        {
            GameObject t = CrearCaja($"Tabla_{i}", tablas.transform, new Vector3(-0.05f * i, 1.0f, -0.3f + i * 0.2f), new Vector3(0.04f, 2.0f, 0.18f), matMadera);
            t.transform.localRotation = Quaternion.Euler(0f, 0f, -7f + i * 1.5f);
        }
        AgregarObstaculo(tablas, new Vector3(-0.1f, 1.0f, 0f), new Vector3(0.45f, 2.0f, 1.0f));

        // --- Armario/vitrina alto de madera con puertas de vidrio (muro norte) ---
        GameObject arm = CrearGrupo("Vitrina_Madera", m, new Vector3(69.6f, 0f, 20.45f));
        CrearCaja("Base_Madera", arm.transform, new Vector3(0f, 0.45f, 0f), new Vector3(1.6f, 0.9f, 0.5f), matMadera);
        CrearCaja("Fondo", arm.transform, new Vector3(0f, 1.45f, 0.22f), new Vector3(1.6f, 1.1f, 0.04f), matMadera);
        CrearCaja("Lado_Izq", arm.transform, new Vector3(-0.78f, 1.45f, 0f), new Vector3(0.04f, 1.1f, 0.5f), matMadera);
        CrearCaja("Lado_Der", arm.transform, new Vector3(0.78f, 1.45f, 0f), new Vector3(0.04f, 1.1f, 0.5f), matMadera);
        CrearCaja("Techo", arm.transform, new Vector3(0f, 2.02f, 0f), new Vector3(1.64f, 0.04f, 0.52f), matMadera);
        Decorativo(CrearCaja("Repisa", arm.transform, new Vector3(0f, 1.45f, 0f), new Vector3(1.52f, 0.03f, 0.44f), matMadera));
        Decorativo(CrearCaja("Vidrio_Izq", arm.transform, new Vector3(-0.39f, 1.45f, -0.24f), new Vector3(0.74f, 1.06f, 0.02f), matVidrioVentana));
        Decorativo(CrearCaja("Vidrio_Der", arm.transform, new Vector3(0.39f, 1.45f, -0.24f), new Vector3(0.74f, 1.06f, 0.02f), matVidrioVentana));
        AgregarObstaculo(arm, new Vector3(0f, 1.0f, 0f), new Vector3(1.65f, 2.05f, 0.55f));

        // --- Cestos/baldes plásticos ---
        GameObject baldes = CrearGrupo("Baldes_Plasticos", m, new Vector3(73.1f, 0f, 17.0f));
        CrearCilindro("Balde_Blanco", baldes.transform, new Vector3(-0.6f, 0.22f, 0f), 0.38f, 0.44f, matBlanco);
        Decorativo(CrearCilindro("Balde_Blanco_Tapa", baldes.transform, new Vector3(-0.6f, 0.46f, 0f), 0.41f, 0.04f, matBlanco));
        CrearCilindro("Balde_Rojo", baldes.transform, new Vector3(-0.2f, 0.2f, 0.05f), 0.35f, 0.4f, matRojo);
        CrearCilindro("Balde_Negro", baldes.transform, new Vector3(0.2f, 0.2f, -0.05f), 0.35f, 0.4f, matNegro);
        CrearCilindro("Balde_Verde", baldes.transform, new Vector3(0.6f, 0.2f, 0.02f), 0.35f, 0.4f, matVerde);
        AgregarObstaculo(baldes, new Vector3(0f, 0.25f, 0f), new Vector3(1.65f, 0.5f, 0.5f));

        // --- Pila de sillas plásticas blancas ---
        GameObject pilaSillas = CrearGrupo("Pila_Sillas_Plasticas", m, new Vector3(71.0f, 0f, 13.1f));
        for (int i = 0; i < 5; i++)
            CrearSillaPlastica($"Silla_Apilada_{i}", pilaSillas.transform, new Vector3(0f, i * 0.09f, i * 0.03f), 180f, matBlanco, false);
        AgregarObstaculo(pilaSillas, new Vector3(0f, 0.5f, 0.05f), new Vector3(0.55f, 1.0f, 0.65f));

        CrearEtiqueta($"Label_Deposito_{baseAula}", etiquetas, "DEPÓSITO", new Vector3(70.9f, 2.8f, 16.2f), 0f);
    }

    static void AgregarObstaculo(GameObject raiz, Vector3 centro, Vector3 tam)
    {
        if (raiz == null) return;
        UnityEngine.AI.NavMeshObstacle o = raiz.AddComponent<UnityEngine.AI.NavMeshObstacle>();
        o.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
        o.center = centro;
        o.size = tam;
        o.carving = true;
        o.carveOnlyStationary = true;
    }

    static void AgregarVentanaSobrepuesta(string nombre, Transform padre, float vx1, float vx2, float z, float y, float alto, Material marco)
    {
        GameObject g = CrearGrupo(nombre, padre);
        float ancho = vx2 - vx1, cx = (vx1 + vx2) * 0.5f;
        float[] caras = { -1f, 1f };
        foreach (float s in caras)
        {
            float zc = z + s * (GrosorPared * 0.5f + 0.012f);
            Decorativo(CrearCaja($"{nombre}_Vidrio_{s}", g.transform, new Vector3(cx, y, zc), new Vector3(ancho, alto, 0.01f), matVidrioVentana));
            Decorativo(CrearCaja($"{nombre}_MSup_{s}", g.transform, new Vector3(cx, y + alto * 0.5f, zc), new Vector3(ancho + 0.06f, 0.04f, 0.025f), marco));
            Decorativo(CrearCaja($"{nombre}_MInf_{s}", g.transform, new Vector3(cx, y - alto * 0.5f, zc), new Vector3(ancho + 0.06f, 0.04f, 0.025f), marco));
            for (float x = vx1; x <= vx2 + 0.01f; x += ancho / 4f)
                Decorativo(CrearCaja($"{nombre}_Parante_{s}_{x:0.0}", g.transform, new Vector3(x, y, zc), new Vector3(0.04f, alto, 0.025f), marco));
        }
    }

    static void CrearPilaCajas(string nombre, Transform padre, Vector3 centro, int cols, int filas, int niveles, Material mat, int semilla)
    {
        GameObject g = CrearGrupo(nombre, padre, centro);
        System.Random rnd = new System.Random(semilla);
        const float paso = 0.56f, altoCaja = 0.42f;
        for (int n = 0; n < niveles; n++)
            for (int c = 0; c < cols; c++)
                for (int f = 0; f < filas; f++)
                {
                    if (n == niveles - 1 && rnd.NextDouble() < 0.3) continue; // nivel superior irregular
                    float tam = 0.48f + (float)rnd.NextDouble() * 0.08f;
                    float jx = ((float)rnd.NextDouble() - 0.5f) * 0.06f;
                    float jz = ((float)rnd.NextDouble() - 0.5f) * 0.06f;
                    Vector3 p = new Vector3((c - (cols - 1) * 0.5f) * paso + jx, n * (altoCaja + 0.01f) + altoCaja * 0.5f, (f - (filas - 1) * 0.5f) * paso + jz);
                    GameObject caja = CrearCaja($"{nombre}_Caja_{n}_{c}_{f}", g.transform, p, new Vector3(tam, altoCaja, tam), mat);
                    caja.transform.localRotation = Quaternion.Euler(0f, ((float)rnd.NextDouble() - 0.5f) * 14f, 0f);
                }
        AgregarObstaculo(g, new Vector3(0f, niveles * altoCaja * 0.5f, 0f), new Vector3(cols * paso + 0.1f, niveles * altoCaja, filas * paso + 0.1f));
    }

    static void CrearTorrePC(string nombre, Transform padre, Vector3 basePos, bool acostada, Material matCuerpo, Material matFranja)
    {
        Vector3 tam = acostada ? new Vector3(0.2f, 0.2f, 0.45f) : new Vector3(0.2f, 0.44f, 0.45f);
        GameObject t = CrearCaja(nombre, padre, basePos + new Vector3(0f, tam.y * 0.5f, 0f), tam, matCuerpo);
        Decorativo(CrearCaja(nombre + "_Franja", padre, basePos + new Vector3(-0.101f, tam.y * 0.5f, 0f), new Vector3(0.005f, tam.y * 0.8f, 0.05f), matFranja));
    }

    static GameObject CrearCilindro(string nombre, Transform padre, Vector3 pos, float diametro, float alto, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(diametro, alto * 0.5f, diametro);
        if (mat != null && go.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = mat;
        return go;
    }

    static void CrearSillaPlastica(string nombre, Transform padre, Vector3 pos, float rotY, Material mat, bool conObstaculo = true)
    {
        GameObject s = CrearGrupo(nombre, padre, pos);
        s.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        CrearCaja("Asiento", s.transform, new Vector3(0f, 0.44f, 0f), new Vector3(0.44f, 0.04f, 0.42f), mat);
        Decorativo(CrearCaja("Respaldo", s.transform, new Vector3(0f, 0.68f, 0.2f), new Vector3(0.42f, 0.46f, 0.03f), mat));
        float[] px = { -0.19f, 0.19f }; float[] pz = { -0.18f, 0.18f };
        foreach (float a in px) foreach (float b in pz)
            Decorativo(CrearCaja("Pata", s.transform, new Vector3(a, 0.21f, b), new Vector3(0.03f, 0.42f, 0.03f), mat));
        if (conObstaculo) AgregarObstaculo(s, new Vector3(0f, 0.45f, 0f), new Vector3(0.5f, 0.9f, 0.5f));
    }

    static void CrearTripode(string nombre, Transform padre, Vector3 pos, bool softbox, Material matPatas, Material matDifusor)
    {
        GameObject g = CrearGrupo(nombre, padre, pos);
        for (int i = 0; i < 3; i++)
        {
            float ang = i * 120f;
            float rad = ang * Mathf.Deg2Rad;
            GameObject pata = Decorativo(CrearCaja($"Pata_{i}", g.transform, new Vector3(Mathf.Sin(rad) * 0.16f, 0.45f, Mathf.Cos(rad) * 0.16f), new Vector3(0.025f, 0.95f, 0.025f), matPatas));
            pata.transform.localRotation = Quaternion.Euler(0f, ang, 0f) * Quaternion.Euler(-18f, 0f, 0f);
        }
        Decorativo(CrearCaja("Mastil", g.transform, new Vector3(0f, 1.25f, 0f), new Vector3(0.03f, 0.9f, 0.03f), matPatas));
        if (softbox)
        {
            Decorativo(CrearCaja("Softbox", g.transform, new Vector3(0f, 1.75f, 0f), new Vector3(0.6f, 0.6f, 0.35f), matDifusor));
        }
        else
        {
            GameObject somb = Decorativo(CrearCilindro("Sombrilla", g.transform, new Vector3(0f, 1.8f, 0.1f), 0.95f, 0.04f, matDifusor));
            somb.transform.localRotation = Quaternion.Euler(65f, 0f, 0f);
        }
        AgregarObstaculo(g, new Vector3(0f, 0.9f, 0f), new Vector3(0.6f, 1.8f, 0.6f));
    }

    // Equipamiento sanitario repetido en los 4 pisos (Baño M en Z 11.6..20.8, Baño F en Z 0.2..7.2)
    static void ConstruirEquipamientoBanos(Transform mobiliario)
    {
        GameObject banos = CrearGrupo("Banios_Equipados", mobiliario);
        ConstruirBanioEquipado(banos.transform, "Banio_Varones", true, 13.2f, 11.6f, 13.0f, 13.0f);
        ConstruirBanioEquipado(banos.transform, "Banio_Mujeres", false, 1.4f, 6.0f, 7.2f, 6.0f);
        ConstruirJambasBanio(banos.transform, "Jamba_Varones", 11.4f);
        ConstruirJambasBanio(banos.transform, "Jamba_Mujeres", 7.4f);
    }

    static void ConstruirJambasBanio(Transform padre, string nombre, float zPuerta)
    {
        Material matJamba = ObtenerOCrearMaterial("Mat_Jamba_Madera_Oscura", new Color(0.30f, 0.17f, 0.10f), 0f, 0.35f);
        CrearCaja($"{nombre}_Izq", padre, new Vector3(78.15f, 1.175f, zPuerta), new Vector3(0.1f, 2.35f, 0.3f), matJamba);
        CrearCaja($"{nombre}_Der", padre, new Vector3(79.65f, 1.175f, zPuerta), new Vector3(0.1f, 2.35f, 0.3f), matJamba);
        CrearCaja($"{nombre}_Cabezal", padre, new Vector3(78.9f, 2.38f, zPuerta), new Vector3(1.6f, 0.08f, 0.3f), matJamba);
    }

    // Puerta de cubículo de madera, bisagra en el borde Sur, se abre hacia el pasillo (+X)
    static void CrearPuertaCubiculo(string nombre, Transform padre, float x, float zBisagra, float ancho, Material mat)
    {
        GameObject pivote = CrearGrupo(nombre + "_Pivote", padre, new Vector3(x, 0f, zBisagra));
        NavMeshModifier modPuerta = pivote.AddComponent<NavMeshModifier>();
        modPuerta.ignoreFromBuild = true;
        modPuerta.applyToChildren = true;

        CrearCaja(nombre + "_Hoja", pivote.transform, new Vector3(0f, 1.0f, ancho * 0.5f), new Vector3(0.04f, 1.8f, ancho * 0.94f), mat);

        PuertaInteractiva puertaComp = pivote.AddComponent<PuertaInteractiva>();
        SerializedObject soP = new SerializedObject(puertaComp);
        soP.FindProperty("tipo").enumValueIndex = (int)PuertaInteractiva.TipoMovimiento.Giratoria;
        soP.FindProperty("abiertaAlInicio").boolValue = false;
        soP.FindProperty("anguloCerrada").floatValue = 0f;
        soP.FindProperty("anguloAbierta").floatValue = 85f;
        soP.ApplyModifiedPropertiesWithoutUndo();
    }

    // Oficinas acristaladas del ala Oeste sur (x 0..19, z 0..7.4) en P2 y P3, sobre la terraza del 1.er piso
    static void ConstruirOficinasDecanato(Transform alaOeste, Transform mobiliario, Transform etiquetas, int indicePiso)
    {
        GameObject ofi = CrearGrupo($"Oficinas_Decanato_P{indicePiso}", alaOeste);
        Material matAzul = ObtenerOCrearMaterial("Mat_Senal_Azul", new Color(0.10f, 0.35f, 0.80f), 0f, 0.4f);
        Material matRojo = ObtenerOCrearMaterial("Mat_Tubo_Rojo_Incendio", new Color(0.80f, 0.05f, 0.05f), 0.1f, 0.5f);
        Material matBasRojo = ObtenerOCrearMaterial("Mat_Basurero_Rojo", new Color(0.85f, 0.10f, 0.10f));

        CrearMuroVerticalConPuerta($"Div_Oficinas_P{indicePiso}", ofi.transform, 9.5f, 0f, 7.4f, 2.5f, 3.7f, matPared, matMarco);

        float[] xCentros = { 4.75f, 14.15f };
        string[] nombres = { "Decanato", "Vicedecanato" };
        string[] textos = { "DECANATO", "VICEDECANATO" };
        for (int i = 0; i < 2; i++)
        {
            float cx = xCentros[i];
            CrearCaja($"Mesa_Reunion_{nombres[i]}_P{indicePiso}", mobiliario, new Vector3(cx, 0.38f, 3.7f), new Vector3(2.6f, 0.76f, 1.2f), matMadera);
            for (int k = -1; k <= 1; k++)
            {
                float xs = cx + k * 0.85f;
                CrearCaja($"Silla_{nombres[i]}_P{indicePiso}_N{k + 2}", mobiliario, new Vector3(xs, 0.25f, 2.8f), new Vector3(0.45f, 0.5f, 0.45f), matMarco);
                CrearCaja($"Silla_{nombres[i]}_P{indicePiso}_S{k + 2}", mobiliario, new Vector3(xs, 0.25f, 4.6f), new Vector3(0.45f, 0.5f, 0.45f), matMarco);
            }
            CrearCaja($"Escritorio_{nombres[i]}_P{indicePiso}", mobiliario, new Vector3(cx - 2.7f, 0.38f, 6.2f), new Vector3(1.6f, 0.76f, 0.7f), matMadera);

            CrearCaja($"Placa_{nombres[i]}_P{indicePiso}", etiquetas, new Vector3(cx, 2.5f, 7.20f), new Vector3(2.4f, 0.5f, 0.04f), matAzul);
            CrearTextoPlaca($"Texto_{nombres[i]}_P{indicePiso}", etiquetas, textos[i], new Vector3(cx, 2.5f, 7.235f), 180f, 1.6f, 2.2f);
        }

        CrearCaja($"Tuberia_Incendio_P{indicePiso}", ofi.transform, new Vector3(18.6f, 1.75f, 1.2f), new Vector3(0.08f, 3.4f, 0.08f), matRojo);
        CrearCaja($"Gabinete_Incendio_Oficinas_P{indicePiso}", ofi.transform, new Vector3(18.55f, 1.2f, 1.6f), new Vector3(0.12f, 0.9f, 0.6f), matRojo);
        CrearCaja($"Basurero_Plastico_Oficinas_P{indicePiso}", ofi.transform, new Vector3(18.3f, 0.45f, 6.6f), new Vector3(0.5f, 0.9f, 0.5f), matBasRojo);

        if (indicePiso == 2)
        {
            Material matTV = ObtenerOCrearMaterial("Mat_Pantalla_TV", new Color(0.04f, 0.04f, 0.05f), 0f, 0.8f);
            Material matRollUp = ObtenerOCrearMaterial("Mat_RollUp_Blanco", new Color(0.95f, 0.95f, 0.95f), 0f, 0.3f);
            CrearCaja("Pantalla_Informativa_P2", mobiliario, new Vector3(29.5f, 2.5f, 7.55f), new Vector3(1.2f, 0.7f, 0.05f), matTV);
            CrearCaja("RollUp_Base_P2", mobiliario, new Vector3(22.2f, 0.05f, 9.6f), new Vector3(0.9f, 0.1f, 0.5f), matPortalGris);
            CrearCaja("RollUp_Banner_P2", mobiliario, new Vector3(22.2f, 1.1f, 9.6f), new Vector3(0.8f, 2.0f, 0.03f), matRollUp);
            CrearTextoPlaca("Texto_RollUp_P2", etiquetas, "EXTENSIÓN E INTERACCIÓN\nFICCT", new Vector3(22.2f, 1.5f, 9.63f), 180f, 0.9f, 2.2f);
        }
    }

    // Dos habitaciones tras el bloque de ascensores (x 25.4..33.6, z 0..3.8) con frente de vidrio polarizado
    static void ConstruirHallCuartoPiso(Transform estructura, Transform mobiliario, Transform etiquetas)
    {
        GameObject hall = CrearGrupo("Hall_Escaleras_P4", estructura);
        Material matRojo = ObtenerOCrearMaterial("Mat_Tubo_Rojo_Incendio", new Color(0.80f, 0.05f, 0.05f), 0.1f, 0.5f);
        Material matNegro = ObtenerOCrearMaterial("Mat_Cartel_Negro", new Color(0.05f, 0.05f, 0.06f), 0f, 0.6f);
        Material matVerde = ObtenerOCrearMaterial("Mat_Basurero_Verde", new Color(0.12f, 0.55f, 0.25f));
        CrearCaja("Gabinete_Incendio_P4", hall.transform, new Vector3(24.8f, 1.2f, 15.0f), new Vector3(0.16f, 0.9f, 0.6f), matRojo);
        CrearCaja("Tuberia_Incendio_P4", hall.transform, new Vector3(24.75f, 1.75f, 13.6f), new Vector3(0.09f, 3.4f, 0.09f), matRojo);
        CrearCaja("Porta_Avisos_Negro_P4", hall.transform, new Vector3(19.12f, 1.6f, 17.5f), new Vector3(0.04f, 0.9f, 0.6f), matNegro);
        CrearCaja("Basurero_Reciclaje_P4", hall.transform, new Vector3(23.5f, 0.45f, 19.5f), new Vector3(0.5f, 0.9f, 0.5f), matVerde);

        Material matCorcho = ObtenerOCrearMaterial("Mat_Corcho", new Color(0.70f, 0.52f, 0.30f), 0f, 0.2f);
        Material matMetalReja = ObtenerOCrearMaterial("Mat_Reja_Metal", new Color(0.30f, 0.32f, 0.35f), 0.6f, 0.4f);
        Material matDomo = ObtenerOCrearMaterial("Mat_Camara_Domo", new Color(0.92f, 0.92f, 0.92f), 0f, 0.6f);
        Material matBuzon = ObtenerOCrearMaterial("Mat_Buzon_Gris", new Color(0.45f, 0.48f, 0.50f), 0.3f, 0.4f);

        CrearPlacaOficina(etiquetas, "SalaDocentes", "SALA DE DOCENTES", new Vector3(22.0f, 2.6f, 20.9f), 0f, 1.8f, 0.7f);
        CrearPlacaOficina(etiquetas, "CUP_PSA", "CUP / PSA", new Vector3(20.0f, 2.6f, 11.6f), 180f, 1.2f, 0.7f);
        CrearPlacaOficina(etiquetas, "CentroEstudiantes", "CENTRO DE ESTUDIANTES", new Vector3(23.6f, 2.6f, 11.6f), 180f, 2.0f, 0.6f);

        CrearCaja("Corcho_Avisos_P4", hall.transform, new Vector3(19.1f, 1.5f, 14.0f), new Vector3(0.04f, 1.0f, 1.4f), matCorcho);
        CrearCaja("Buzon_P4", hall.transform, new Vector3(20.2f, 1.1f, 20.6f), new Vector3(0.3f, 0.4f, 0.5f), matBuzon);
        CrearCaja("Reja_Escalera_P4", hall.transform, new Vector3(24.6f, 1.1f, 12.4f), new Vector3(0.04f, 2.2f, 1.6f), matMetalReja);
        CrearCaja("Camara_Domo_P4", hall.transform, new Vector3(22.0f, AlturaLibre - 0.12f, 16.5f), new Vector3(0.22f, 0.12f, 0.22f), matDomo);

        // Pulsador manual de alarma (misión con [E]) junto al gabinete de incendio
        Material matPulsador = ObtenerOCrearMaterial("Mat_Pulsador_Rojo", new Color(0.90f, 0.05f, 0.05f), 0f, 0.5f);
        Material matPulsadorBoton = ObtenerOCrearMaterial("Mat_Pulsador_Boton", new Color(0.95f, 0.92f, 0.88f), 0f, 0.7f);
        GameObject basePulsador = CrearCaja("Pulsador_Alarma_P4", hall.transform, new Vector3(24.84f, 1.4f, 16.1f), new Vector3(0.06f, 0.16f, 0.16f), matPulsador);
        GameObject botonPulsador = CrearCaja("Pulsador_Alarma_P4_Boton", hall.transform, new Vector3(24.79f, 1.4f, 16.1f), new Vector3(0.04f, 0.07f, 0.07f), matPulsadorBoton);
        botonPulsador.transform.SetParent(basePulsador.transform, true);
        PulsadorAlarma pulsador = basePulsador.AddComponent<PulsadorAlarma>();
        SerializedObject soPulsador = new SerializedObject(pulsador);
        var pBoton = soPulsador.FindProperty("boton");
        if (pBoton != null) pBoton.objectReferenceValue = botonPulsador.transform;
        var pDir = soPulsador.FindProperty("direccionPulsado");
        if (pDir != null) pDir.vector3Value = Vector3.right;
        soPulsador.ApplyModifiedPropertiesWithoutUndo();
    }

    static void ConstruirHabitacionesTrasAscensores(Transform estructura, Transform mobiliario, int baseAula)
    {
        GameObject grupo = CrearGrupo($"Habitaciones_Tras_Ascensores_{baseAula}", estructura);
        Material matPolarizado = ObtenerOCrearMaterialVidrio("Mat_Vidrio_Polarizado", new Color(0.12f, 0.14f, 0.16f, 0.75f));
        const float xDivision = 29.5f;

        CrearMuroVerticalConPuerta($"Hab_Divisor_{baseAula}", grupo.transform, xDivision, 0f, AscZMin, 0.9f, 2.0f, matPolarizado, matMarco);
        CrearMuroHorizontalConPuerta($"Hab_Frente_Oeste_{baseAula}", grupo.transform, 25.4f, xDivision, 0f, 26.3f, 27.5f, matPolarizado, matMarco, matPolarizado, true);
        CrearMuroHorizontalConPuerta($"Hab_Frente_Este_{baseAula}", grupo.transform, xDivision, 33.6f, 0f, 30.8f, 32.0f, matPolarizado, matMarco, matPolarizado, true);

        float[] xCentros = { 27.45f, 31.55f };
        for (int i = 0; i < xCentros.Length; i++)
        {
            CrearCaja($"Mesa_Oficina_{baseAula}_{i + 1}", mobiliario, new Vector3(xCentros[i], 0.38f, 2.7f), new Vector3(1.4f, 0.76f, 0.7f), matMadera);
            CrearCaja($"Silla_Oficina_{baseAula}_{i + 1}", mobiliario, new Vector3(xCentros[i], 0.25f, 3.4f), new Vector3(0.45f, 0.5f, 0.45f), matMarco);
        }
    }

    // Placa azul de identificación de piso (mismo criterio que PISO #1)
    static void CrearSenalPiso(Transform padre, string nombre, string texto, Vector3 pos)
    {
        Material matAzul = ObtenerOCrearMaterial("Mat_Senal_Azul", new Color(0.10f, 0.35f, 0.80f), 0f, 0.4f);
        CrearCaja(nombre, padre, pos, new Vector3(1.6f, 0.45f, 0.04f), matAzul);
        CrearTextoPlaca("Texto_" + nombre, padre, texto, pos - new Vector3(0f, 0f, 0.03f), 0f, 2.0f, 1.6f);
    }

    static void ConstruirBanioEquipado(Transform padre, string nombre, bool esVarones, float zCubInicio, float zCierreMin, float zCierreMax, float zTabique)
    {
        GameObject g = CrearGrupo(nombre, padre);
        Transform t = g.transform;
        Material matCubiculo = ObtenerOCrearMaterial("Mat_Cubiculo_Blanco", new Color(0.93f, 0.94f, 0.95f), 0f, 0.4f);
        Material matCeramica = ObtenerOCrearMaterial("Mat_Ceramica_Blanca", new Color(0.97f, 0.97f, 0.97f), 0f, 0.8f);
        Material matGranito = ObtenerOCrearMaterial("Mat_Granito_Moteado", new Color(0.42f, 0.40f, 0.38f), 0f, 0.5f);
        Material matEspejo = ObtenerOCrearMaterial("Mat_Espejo_Bano", new Color(0.72f, 0.82f, 0.86f), 0.8f, 0.95f);
        Material matMetal = ObtenerOCrearMaterial("Mat_Metal_Banio", new Color(0.55f, 0.57f, 0.60f), 0.7f, 0.5f);

        // Cubículos: 4 módulos de 1.1 m contra la pared Oeste
        const int nCubiculos = 4;
        const float anchoCubiculo = 1.1f;
        for (int i = 0; i <= nCubiculos; i++)
            CrearCaja($"{nombre}_Divisor_{i + 1}", t, new Vector3(76.95f, 1.0f, zCubInicio + i * anchoCubiculo), new Vector3(1.3f, 2.0f, 0.05f), matCubiculo);
        for (int i = 0; i < nCubiculos; i++)
        {
            float zCentro = zCubInicio + (i + 0.5f) * anchoCubiculo;
            CrearCaja($"{nombre}_Inodoro_{i + 1}", t, new Vector3(76.65f, 0.2f, zCentro), new Vector3(0.55f, 0.4f, 0.4f), matCeramica);
            CrearPuertaCubiculo($"{nombre}_PuertaCubiculo_{i + 1}", t, 77.6f, zCubInicio + i * anchoCubiculo + 0.05f, anchoCubiculo - 0.1f, matPuertaMadera);
        }

        // Mesada de granito con lavamanos, grifos y espejos sobre la pared Este
        CrearCaja($"{nombre}_Soporte_Mesada", t, new Vector3(81.55f, 0.42f, zCubInicio + 1.8f), new Vector3(0.6f, 0.84f, 3.6f), matCubiculo);
        CrearCaja($"{nombre}_Mesada_Granito", t, new Vector3(81.55f, 0.87f, zCubInicio + 1.8f), new Vector3(0.62f, 0.06f, 3.6f), matGranito);
        for (int k = 0; k < 4; k++)
        {
            float zLav = zCubInicio + 0.45f + k * 0.9f;
            CrearCaja($"{nombre}_Lavamanos_{k + 1}", t, new Vector3(81.5f, 0.92f, zLav), new Vector3(0.42f, 0.08f, 0.5f), matCeramica);
            CrearCaja($"{nombre}_Grifo_{k + 1}", t, new Vector3(81.78f, 1.02f, zLav), new Vector3(0.06f, 0.2f, 0.06f), matMetal);
            CrearCaja($"{nombre}_Espejo_{k + 1}", t, new Vector3(81.84f, 1.45f, zLav), new Vector3(0.03f, 0.8f, 0.8f), matEspejo);
        }

        if (esVarones)
        {
            // Urinarios de pared bajo la ventana del fondo
            for (int k = 0; k < 3; k++)
            {
                float xUr = 77.8f + k * 1.0f;
                CrearCaja($"{nombre}_Urinal_{k + 1}", t, new Vector3(xUr, 0.6f, 20.6f), new Vector3(0.4f, 0.7f, 0.35f), matCeramica);
                CrearCaja($"{nombre}_Rejilla_Urinal_{k + 1}", t, new Vector3(xUr, 0.008f, 20.6f), new Vector3(0.2f, 0.016f, 0.2f), matMetal);
            }
        }

        // Cuarto de limpieza de conserjes junto a la entrada
        float zPuerta = (zCierreMin + zCierreMax) * 0.5f;
        CrearMuroVertical($"{nombre}_Limpieza_Division_Sur", t, 78.0f, zCierreMin, zPuerta - 0.45f, matPared);
        CrearMuroVertical($"{nombre}_Limpieza_Division_Norte", t, 78.0f, zPuerta + 0.45f, zCierreMax, matPared);
        CrearMuroHorizontal($"{nombre}_Limpieza_Tabique", t, 76.2f, 78.0f, zTabique, matPared);
        CrearMuroHorizontalConPuerta($"{nombre}_Vestibulo_Tabique", t, 78.0f, 82.0f, zTabique, 80.0f, 81.4f, matPared, matMarco, null, false);
        CrearCaja($"{nombre}_Vestibulo_Jamba_Oeste", t, new Vector3(79.95f, 1.1f, zTabique), new Vector3(0.08f, 2.2f, GrosorPared), matMarco);
        CrearCaja($"{nombre}_Vestibulo_Jamba_Este", t, new Vector3(81.45f, 1.1f, zTabique), new Vector3(0.08f, 2.2f, GrosorPared), matMarco);
        // Banio_Mujeres_Vestibulo_Tabique_Angulo eliminado a pedido: solo el baño de varones conserva el tabique en ángulo
        if (esVarones)
            CrearMuroVertical($"{nombre}_Vestibulo_Tabique_Angulo", t, 79.2f, zTabique, zTabique + 1.5f, matPared);
        Material matPuertaLimpieza = ObtenerOCrearMaterial("Mat_Puerta_Limpieza_Metal", new Color(0.78f, 0.80f, 0.82f), 0.5f, 0.4f);
        CrearCaja($"{nombre}_Limpieza_Puerta", t, new Vector3(78.0f, 1.1f, zPuerta), new Vector3(0.05f, 2.2f, 0.86f), matPuertaLimpieza);
        for (int l = 0; l < 6; l++)
            CrearCaja($"{nombre}_Limpieza_Lama_{l + 1}", t, new Vector3(78.03f, 0.5f + l * 0.3f, zPuerta), new Vector3(0.02f, 0.06f, 0.8f), matMetal);
        CrearCaja($"{nombre}_Limpieza_Manija", t, new Vector3(78.06f, 1.1f, zPuerta + 0.3f), new Vector3(0.03f, 0.12f, 0.05f), matMetal);
        CrearCaja($"{nombre}_Limpieza_Dintel", t, new Vector3(78.0f, 2.2f + (AlturaLibre - 2.2f) * 0.5f, zPuerta), new Vector3(GrosorPared, AlturaLibre - 2.2f, 0.9f), matPared);
        CrearCaja($"{nombre}_Limpieza_Pileta", t, new Vector3(76.75f, 0.4f, (zCierreMin + zCierreMax) * 0.5f), new Vector3(0.5f, 0.8f, 0.5f), matGranito);
        CrearCaja($"{nombre}_Limpieza_Balde", t, new Vector3(77.3f, 0.2f, (zCierreMin + zCierreMax) * 0.5f), new Vector3(0.3f, 0.4f, 0.3f), matMetal);
        CrearCaja($"{nombre}_Limpieza_Estante", t, new Vector3(76.35f, 1.5f, zPuerta - 0.6f), new Vector3(0.3f, 0.04f, 0.7f), matMetal);
        CrearCaja($"{nombre}_Limpieza_Escoba", t, new Vector3(77.6f, 1.0f, zPuerta + 0.5f), new Vector3(0.05f, 2.0f, 0.05f), matMetal);

        // Luminaria cuadrada empotrada en el cielo raso
        CrearCaja($"{nombre}_Luminaria", t, new Vector3(79.0f, AlturaLibre - 0.05f, zCubInicio + 2.0f), new Vector3(0.6f, 0.05f, 0.6f), matCeramica);
    }

    // =========================================================================
    // ESCALERAS ANCHAS EN U REDISEÑADAS (FOTO DE REFERENCIA)
    // Granito ancho (3.0m por tramo), zanca blanca lateral, postes plateados,
    // pasamanos grueso de madera rojiza y columna estructural blanca.
    // =========================================================================
    static void ConstruirEscaleraEnU(Transform padre, string sufijo, float alturaTotal)
    {
        float mediaAltura = alturaTotal * 0.5f; // 1.85 m
        int escalonesPorTramo = 10;
        float contrahuella = mediaAltura / escalonesPorTramo; // 0.185 m

        float zInicio = EscZMin;          // 14.0
        float zDescansoInicio = 18.2f;    // recorrido = 4.2 m (huella = 0.42 m)
        float zDescansoFin = EscZMax - 0.15f;
        float huella = (zDescansoInicio - zInicio) / escalonesPorTramo;

        float anchoTramo = 2.95f;
        float xCentro1 = 26.60f; // Tramo 1 (Oeste: 25.12..28.08) sube hacia +Z
        float xCentro2 = 29.80f; // Tramo 2 (Este: 28.32..31.28) sube de vuelta hacia -Z
        float xDivisor = 28.20f;

        // Tramo 1 (Este)
        for (int i = 0; i < escalonesPorTramo; i++)
        {
            float ySup = (i + 1) * contrahuella;
            float zCentro = zInicio + (i + 0.5f) * huella;
            CrearCaja($"T1_{sufijo}_Esc_{i + 1:00}", padre,
                new Vector3(xCentro1, ySup - contrahuella * 0.5f, zCentro),
                new Vector3(anchoTramo, contrahuella, huella + 0.03f), matEscalera);
        }
        CrearLosaInclinada($"T1_{sufijo}_Garganta", padre,
            new Vector3(xCentro1, -0.10f, zInicio), new Vector3(xCentro1, mediaAltura - 0.10f, zDescansoInicio),
            anchoTramo, 0.24f, matFachadaBlanca);

        // Descanso Intermedio ancho (6.15m x 2.65m)
        CrearCaja($"Descanso_Intermedio_{sufijo}", padre,
            new Vector3((25.12f + 31.28f) * 0.5f, mediaAltura - 0.12f, (zDescansoInicio + zDescansoFin) * 0.5f),
            new Vector3(6.16f, 0.24f, zDescansoFin - zDescansoInicio), matEscalera);

        // Columna estructural cuadrada blanca en el centro del arranque (como en la foto)
        CrearCaja($"Columna_Escalera_{sufijo}", padre,
            new Vector3(xDivisor, alturaTotal * 0.5f, zInicio),
            new Vector3(0.36f, alturaTotal, 0.36f), matFachadaBlanca);

        // Tramo 2 (Oeste)
        for (int i = 0; i < escalonesPorTramo; i++)
        {
            float ySup = mediaAltura + (i + 1) * contrahuella;
            float zCentro = zDescansoInicio - (i + 0.5f) * huella;
            CrearCaja($"T2_{sufijo}_Esc_{i + 1:00}", padre,
                new Vector3(xCentro2, ySup - contrahuella * 0.5f, zCentro),
                new Vector3(anchoTramo, contrahuella, huella + 0.03f), matEscalera);
        }
        CrearLosaInclinada($"T2_{sufijo}_Garganta", padre,
            new Vector3(xCentro2, mediaAltura - 0.10f, zDescansoInicio), new Vector3(xCentro2, alturaTotal - 0.10f, zInicio),
            anchoTramo, 0.24f, matFachadaBlanca);

        // Barandal central rediseñado (zanca blanca + postes plateados + pasamanos madera rojiza)
        // Terminando exactamente en zInicio = 14.0 para NO sobrepasar hacia el descanso superior
        // En los tramos P1→P4 el barandal central cerraba el paso de bajada: no se construye.
        bool conBarandalCentral = !(sufijo == "P1_P2" || sufijo == "P2_P3" || sufijo == "P3_P4");
        if (conBarandalCentral)
        {
            CrearBarandalEscaleraInclinado($"Barandal_T1_{sufijo}", padre,
                new Vector3(xDivisor + 0.12f, 0f, zInicio + 0.2f),
                new Vector3(xDivisor + 0.12f, mediaAltura, zDescansoInicio));

            CrearBarandalEscaleraInclinado($"Barandal_T2_{sufijo}", padre,
                new Vector3(xDivisor - 0.12f, mediaAltura, zDescansoInicio),
                new Vector3(xDivisor - 0.12f, alturaTotal, zInicio + 0.2f));
        }

        if (sufijo == "P2_P3" || sufijo == "P3_P4")
            ConstruirCasillerosDescanso(padre, sufijo, mediaAltura);
    }

    // Casilleros interactivos sobre el descanso: 3 módulos de 5 filas x 3 columnas, pegados al muro Norte
    static void ConstruirCasillerosDescanso(Transform padre, string sufijo, float yDescanso)
    {
        GameObject grupo = CrearGrupo($"Casilleros_{sufijo}", padre);
        Material matCuerpo = ObtenerOCrearMaterial("Mat_Casillero_Antracita", new Color(0.22f, 0.23f, 0.25f), 0.3f, 0.45f);
        Material matPuerta = ObtenerOCrearMaterial("Mat_Casillero_Puerta", new Color(0.32f, 0.33f, 0.36f), 0.4f, 0.5f);
        const int nModulos = 3;
        const float anchoModulo = 1.2f;
        const float profundidad = 0.5f;
        const float anchoPuerta = 0.36f;
        const float altoPuerta = 0.25f;
        float xInicio = 26.2f;
        float zCuerpo = FondoTotal - GrosorPared * 0.5f - profundidad * 0.5f;
        float zFrente = zCuerpo - profundidad * 0.5f - 0.005f;

        for (int m = 0; m < nModulos; m++)
        {
            float xc = xInicio + anchoModulo * 0.5f + m * anchoModulo;
            GameObject modulo = CrearGrupo($"Modulo_{m + 1}", grupo.transform);
            CrearCaja($"Cuerpo_{m + 1}", modulo.transform, new Vector3(xc, yDescanso + 0.775f, zCuerpo), new Vector3(anchoModulo, 1.55f, profundidad), matCuerpo);
            for (int fila = 0; fila < 5; fila++)
            {
                for (int col = 0; col < 3; col++)
                {
                    GameObject pivote = new GameObject($"Casillero_{m + 1}_{fila + 1}_{col + 1}");
                    pivote.transform.SetParent(modulo.transform, false);
                    pivote.transform.localPosition = new Vector3(xc + (col - 1) * 0.40f - anchoPuerta * 0.5f, yDescanso + 0.29f + fila * 0.28f, zFrente);
                    pivote.AddComponent<CasilleroInteractivo>();
                    CrearCaja("Puerta", pivote.transform, new Vector3(anchoPuerta * 0.5f, 0f, -0.015f), new Vector3(anchoPuerta, altoPuerta, 0.03f), matPuerta);
                    CrearCaja("Ranura", pivote.transform, new Vector3(anchoPuerta * 0.5f, altoPuerta * 0.3f, -0.032f), new Vector3(anchoPuerta * 0.6f, 0.01f, 0.01f), matCuerpo);
                    CrearCaja("Manija", pivote.transform, new Vector3(anchoPuerta * 0.85f, 0f, -0.045f), new Vector3(0.03f, 0.05f, 0.02f), ObtenerOCrearMaterial("Mat_Manija_Casillero", new Color(0.75f, 0.77f, 0.80f), 0.8f, 0.6f));
                    CrearTextoPlaca("Numero_Casillero", pivote.transform, (m * 15 + fila * 3 + col + 1).ToString(), new Vector3(anchoPuerta * 0.5f, altoPuerta * 0.28f, -0.035f), 0f, 0.3f, 0.3f);
                }
            }
        }
    }

    static void CrearBarandalEscaleraInclinado(string nombre, Transform padre, Vector3 inicioPiso, Vector3 finPiso)
    {
        GameObject g = CrearGrupo(nombre, padre);
        // Zanca lateral blanca baja
        CrearLosaInclinada(nombre + "_Zanca", g.transform,
            inicioPiso + Vector3.up * 0.22f, finPiso + Vector3.up * 0.22f, 0.10f, 0.36f, matFachadaBlanca);

        // 4 postes metálicos plateados verticales
        for (int i = 0; i <= 3; i++)
        {
            Vector3 p = Vector3.Lerp(inicioPiso, finPiso, i / 3f);
            CrearCaja($"{nombre}_Poste_{i}", g.transform, p + Vector3.up * 0.52f, new Vector3(0.05f, 0.90f, 0.05f), matBarandal);
        }

        // Pasamanos grueso de madera marrón-rojizo encima (Foto)
        CrearLosaInclinada(nombre + "_Pasamanos", g.transform,
            inicioPiso + Vector3.up * 0.98f, finPiso + Vector3.up * 0.98f, 0.12f, 0.10f, matPasamanosEscalera);
    }

    static void CrearBarandalEscaleraHorizontal(string nombre, Transform padre, Vector3 inicio, Vector3 fin)
    {
        GameObject g = CrearGrupo(nombre, padre);
        float len = Vector3.Distance(inicio, fin);
        Quaternion rot = Quaternion.LookRotation((fin - inicio).normalized);

        int posts = Mathf.Max(2, Mathf.RoundToInt(len / 1.2f));
        for (int i = 0; i <= posts; i++)
        {
            Vector3 p = Vector3.Lerp(inicio, fin, (float)i / posts);
            CrearCaja($"{nombre}_Poste_{i}", g.transform, p + Vector3.up * 0.52f, new Vector3(0.05f, 1.0f, 0.05f), matBarandal);
        }

        GameObject top = CrearCaja(nombre + "_Pasamanos", g.transform,
            (inicio + fin) * 0.5f + Vector3.up * 1.02f, new Vector3(0.12f, 0.10f, len + 0.1f), matPasamanosEscalera);
        top.transform.localRotation = rot;

        GameObject mid = CrearCaja(nombre + "_BarraMedia", g.transform,
            (inicio + fin) * 0.5f + Vector3.up * 0.52f, new Vector3(0.05f, 0.05f, len), matBarandal);
        mid.transform.localRotation = rot;
    }

    // =========================================================================
    // BLOQUE DE ASCENSORES EN TODOS LOS PISOS (EN FRENTE DE LAS ESCALERAS)
    // Muro frontal gris-azulado + dos puertas metálicas blancas (Foto)
    // =========================================================================
    static void ConstruirBloqueAscensores(Transform padre, string tagPiso, bool incluirMurosLaterales)
    {
        float xCentro = (AscXMin + AscXMax) * 0.5f;
        float anchoCabina = (AscXMax - AscXMin) * 0.5f;

        // Muros de caja de ascensor
        CrearMuroHorizontal($"Asc_{tagPiso}_Muro_Sur", padre, AscXMin, AscXMax, AscZMin, matPared);
        if (incluirMurosLaterales)
        {
            CrearMuroVertical($"Asc_{tagPiso}_Muro_Oeste", padre, AscXMin, AscZMin, AscZMax, matPared);
            CrearMuroVertical($"Asc_{tagPiso}_Muro_Este", padre, AscXMax, AscZMin, AscZMax, matPared);
        }
        CrearMuroVertical($"Asc_{tagPiso}_Divisor", padre, xCentro, AscZMin, AscZMax, matPared);

        // Frente Norte (Z = 7.4) mirando directo a las escaleras (+Z), color gris-azulado como la foto
        float[] centrosX = { AscXMin + anchoCabina * 0.5f, xCentro + anchoCabina * 0.5f };
        for (int i = 0; i < 2; i++)
        {
            float cx = centrosX[i];
            float segMin = i == 0 ? AscXMin : xCentro;
            float segMax = i == 0 ? xCentro : AscXMax;

            CrearMuroHorizontalConPuerta($"Asc_{tagPiso}_{i + 1}_Frente", padre, segMin, segMax, AscZMax, cx - 0.80f, cx + 0.80f, matMuroAscensor, matMarco, null, true);
            CrearCaja($"Asc_{tagPiso}_{i + 1}_Puerta_Izq", padre, new Vector3(cx - 0.39f, AlturaPuerta * 0.5f, AscZMax - 0.04f), new Vector3(0.76f, AlturaPuerta - 0.04f, 0.06f), matAscensor);
            CrearCaja($"Asc_{tagPiso}_{i + 1}_Puerta_Der", padre, new Vector3(cx + 0.39f, AlturaPuerta * 0.5f, AscZMax - 0.04f), new Vector3(0.76f, AlturaPuerta - 0.04f, 0.06f), matAscensor);
            CrearEtiqueta($"Label_Asc_{tagPiso}_{i + 1}", padre, $"ASCENSOR {i + 1}", new Vector3(cx, 2.68f, AscZMax + 0.16f), 180f, 2.4f);
        }
    }

    // =========================================================================
    // FACHADA EXTERIOR ARQUITECTÓNICA (82m x 21m x N NIVELES)
    // =========================================================================
    static void ConstruirFachadaYTecho(Transform raiz, int numNiveles)
    {
        GameObject fachada = CrearGrupo("Fachada_Exterior_Edificio", raiz);
        float alturaEdificio = numNiveles * PasoPiso; // 5 * 3.70 = 18.50 m

        // Portal gris oscuro de doble altura en la entrada / terraza (PB + 1er piso)
        GameObject portal = CrearGrupo("Portal_Entrada_Gris", fachada.transform);
        float alturaPortal = 2 * PasoPiso + 0.15f;
        CrearCaja("Portal_Columna_Sur", portal.transform, new Vector3(-0.55f, alturaPortal * 0.5f, 6.6f), new Vector3(1.6f, alturaPortal, 1.6f), matPortalGris);
        CrearCaja("Portal_Columna_Norte", portal.transform, new Vector3(-0.55f, alturaPortal * 0.5f, 12.4f), new Vector3(1.6f, alturaPortal, 1.6f), matPortalGris);
        CrearCaja("Portal_Viga_Superior", portal.transform, new Vector3(-0.35f, alturaPortal - 0.55f, 9.5f), new Vector3(1.1f, 1.1f, 6.9f), matPortalGris);

        // Celosía blanca horizontal sobre el portal en pisos 2, 3 y 4
        GameObject celosia = CrearGrupo("Celosia_Oeste", fachada.transform);
        for (float y = 2 * PasoPiso + 0.25f; y < alturaEdificio - 0.25f; y += 0.28f)
            CrearCaja("Lama_Celosia", celosia.transform, new Vector3(-0.22f, y, 9.5f), new Vector3(0.18f, 0.08f, 5.2f), matCelosia);

        // Marco perimetral rojo
        GameObject marcoRojo = CrearGrupo("Marco_Rojo_Exterior", fachada.transform);
        float grosorRojo = 0.85f;
        float alturaTotalMarco = alturaEdificio + 0.9f;

        CrearCaja("MarcoRojo_Col_OesteSur", marcoRojo.transform, new Vector3(-0.25f, alturaTotalMarco * 0.5f, -0.25f), new Vector3(grosorRojo, alturaTotalMarco, grosorRojo), matMarcoRojo);
        CrearCaja("MarcoRojo_Col_OesteNorte", marcoRojo.transform, new Vector3(-0.25f, alturaTotalMarco * 0.5f, FondoTotal + 0.25f), new Vector3(grosorRojo, alturaTotalMarco, grosorRojo), matMarcoRojo);
        CrearCaja("MarcoRojo_Col_EsteSur", marcoRojo.transform, new Vector3(AnchoTotal + 0.25f, alturaTotalMarco * 0.5f, -0.25f), new Vector3(grosorRojo, alturaTotalMarco, grosorRojo), matMarcoRojo);
        CrearCaja("MarcoRojo_Col_EsteNorte", marcoRojo.transform, new Vector3(AnchoTotal + 0.25f, alturaTotalMarco * 0.5f, FondoTotal + 0.25f), new Vector3(grosorRojo, alturaTotalMarco, grosorRojo), matMarcoRojo);

        CrearCaja("MarcoRojo_Corona_Sur", marcoRojo.transform, new Vector3(AnchoTotal * 0.5f, alturaTotalMarco - 0.45f, -0.25f), new Vector3(AnchoTotal + 1.35f, 0.95f, grosorRojo), matMarcoRojo);
        CrearCaja("MarcoRojo_Corona_Norte", marcoRojo.transform, new Vector3(AnchoTotal * 0.5f, alturaTotalMarco - 0.45f, FondoTotal + 0.25f), new Vector3(AnchoTotal + 1.35f, 0.95f, grosorRojo), matMarcoRojo);
        CrearCaja("MarcoRojo_Corona_Oeste", marcoRojo.transform, new Vector3(-0.25f, alturaTotalMarco - 0.45f, FondoTotal * 0.5f), new Vector3(grosorRojo, 0.95f, FondoTotal + 1.35f), matMarcoRojo);
        CrearCaja("MarcoRojo_Corona_Este", marcoRojo.transform, new Vector3(AnchoTotal + 0.25f, alturaTotalMarco - 0.45f, FondoTotal * 0.5f), new Vector3(grosorRojo, 0.95f, FondoTotal + 1.35f), matMarcoRojo);

        // Retícula blanca
        GameObject reticula = CrearGrupo("Reticula_Blanca_Fachada", fachada.transform);
        for (int p = 1; p <= numNiveles; p++)
        {
            float yViga = p * PasoPiso - 0.10f;
            CrearCaja($"VigaBlanca_Sur_P{p}", reticula.transform, new Vector3(AnchoTotal * 0.5f, yViga, -0.22f), new Vector3(AnchoTotal, 0.45f, 0.45f), matFachadaBlanca);
            CrearCaja($"VigaBlanca_Norte_P{p}", reticula.transform, new Vector3(AnchoTotal * 0.5f, yViga, FondoTotal + 0.22f), new Vector3(AnchoTotal, 0.45f, 0.45f), matFachadaBlanca);
        }

        for (float x = 6.0f; x <= AnchoTotal - 6.0f; x += 6.0f)
        {
            float yInicioSur = x < XInicioCuerpo ? 2 * PasoPiso : PasoPiso;
            float altoSur = alturaEdificio - yInicioSur;
            CrearCaja($"ColBlanca_Sur_{x:0}", reticula.transform, new Vector3(x, yInicioSur + altoSur * 0.5f, -0.22f), new Vector3(0.42f, altoSur, 0.45f), matFachadaBlanca);
            CrearCaja($"ColBlanca_Norte_{x:0}", reticula.transform, new Vector3(x, alturaEdificio * 0.5f, FondoTotal + 0.22f), new Vector3(0.42f, alturaEdificio, 0.45f), matFachadaBlanca);
        }

        // Muro lateral ciego antracita en el extremo Este con numeral "236" en blanco
        CrearCaja("Muro_Ciego_Antracita_Este", fachada.transform, new Vector3(AnchoTotal + 0.95f, alturaEdificio * 0.5f, FondoTotal * 0.5f), new Vector3(0.3f, alturaEdificio, FondoTotal), matPortalGris);
        GameObject numero236 = new GameObject("Numero_236");
        numero236.transform.SetParent(fachada.transform, false);
        numero236.transform.localPosition = new Vector3(AnchoTotal + 1.12f, alturaEdificio * 0.7f, FondoTotal * 0.5f);
        numero236.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
        TextMeshPro tmp236 = numero236.AddComponent<TextMeshPro>();
        tmp236.text = "236";
        tmp236.fontSize = 14f;
        tmp236.fontStyle = FontStyles.Bold;
        tmp236.alignment = TextAlignmentOptions.Center;
        tmp236.color = Color.white;
        tmp236.rectTransform.sizeDelta = new Vector2(6f, 2.5f);

        // Unidades de aire acondicionado sobre volados de losa en la fachada Norte (módulos alternados)
        GameObject aire = CrearGrupo("Aire_Acondicionado_Norte", fachada.transform);
        for (int p = 1; p < numNiveles; p++)
        {
            float yLosa = p * PasoPiso + GrosorLosa;
            for (int k = 0; k < 6; k++)
            {
                if ((k + p) % 2 != 0) continue;
                float x = 9.0f + 12.0f * k;
                CrearCaja($"Volado_AC_P{p}_{k}", aire.transform, new Vector3(x, yLosa - GrosorLosa * 0.5f, FondoTotal + 0.6f), new Vector3(1.6f, GrosorLosa, 1.0f), matFachadaBlanca);
                CrearCaja($"Unidad_AC_P{p}_{k}", aire.transform, new Vector3(x, yLosa + 0.45f, FondoTotal + 0.6f), new Vector3(1.2f, 0.9f, 0.6f), matFachadaBlanca);
                CrearCaja($"Rejilla_AC_P{p}_{k}", aire.transform, new Vector3(x, yLosa + 0.45f, FondoTotal + 0.91f), new Vector3(0.9f, 0.6f, 0.02f), matMarco);
            }
        }

        // Techo a dos aguas + casetas superiores
        GameObject techo = CrearGrupo("Techo_Cubierta", fachada.transform);
        float yBaseTecho = alturaEdificio + 0.05f;
        GameObject faldSur = CrearCaja("Techo_Fald_Sur", techo.transform, new Vector3(AnchoTotal * 0.5f, yBaseTecho + 0.65f, FondoTotal * 0.25f), new Vector3(AnchoTotal - 0.6f, 0.14f, FondoTotal * 0.52f), matTechoMetal);
        faldSur.transform.localRotation = Quaternion.Euler(-7.5f, 0f, 0f);
        GameObject faldNorte = CrearCaja("Techo_Fald_Norte", techo.transform, new Vector3(AnchoTotal * 0.5f, yBaseTecho + 0.65f, FondoTotal * 0.75f), new Vector3(AnchoTotal - 0.6f, 0.14f, FondoTotal * 0.52f), matTechoMetal);
        faldNorte.transform.localRotation = Quaternion.Euler(7.5f, 0f, 0f);

        CrearCaja("Caseta_Techo_Escaleras", techo.transform, new Vector3(28.2f, yBaseTecho + 1.15f, 17.5f), new Vector3(6.8f, 2.4f, 6.8f), matFachadaBlanca);
        CrearCaja("Caseta_Techo_Ascensores", techo.transform, new Vector3(29.5f, yBaseTecho + 1.6f, 5.6f), new Vector3(8.4f, 2.8f, 3.8f), matFachadaBlanca);
    }

    // =========================================================================
    // UTILIDADES Y CONEXIÓN DE EMERGENCIA
    // =========================================================================
    static void ConstruirExplanadaExterior(Transform raiz)
    {
        GameObject exterior = CrearGrupo("Explanada_Exterior", raiz);
        Material matAdoquin = ObtenerOCrearMaterial("Mat_Adoquin_Terracota", new Color(0.66f, 0.33f, 0.22f), 0f, 0.15f);
        Material matLinea = ObtenerOCrearMaterial("Mat_Linea_Amarilla", new Color(0.98f, 0.82f, 0.10f), 0f, 0.3f);
        Material matTope = ObtenerOCrearMaterial("Mat_Tope_Amarillo", new Color(0.95f, 0.78f, 0.12f), 0f, 0.2f);
        Material matRampa = ObtenerOCrearMaterial("Mat_Rampa_Verde", new Color(0.18f, 0.55f, 0.30f), 0f, 0.1f);

        CrearCaja("Adoquin_Explanada", exterior.transform, new Vector3(35f, -0.06f, -11f), new Vector3(110f, 0.1f, 22f), matAdoquin);

        for (int k = 0; k < 14; k++)
            CrearCaja($"Linea_Estacionamiento_{k + 1}", exterior.transform, new Vector3(6f + 4.5f * k, 0.005f, -4.5f), new Vector3(0.12f, 0.01f, 6f), matLinea);

        for (int k = 0; k < 14; k++)
            CrearCaja($"Tope_Estacionamiento_{k + 1}", exterior.transform, new Vector3(8.25f + 4.5f * k, 0.075f, -1.0f), new Vector3(1.8f, 0.15f, 0.35f), matTope);

        CrearCaja("Rampa_Acceso_Verde", exterior.transform, new Vector3(-3.7f, 0.01f, 9.5f), new Vector3(4.6f, 0.02f, 4.0f), matRampa);
        CrearCaja("Escalon_Ladrillo_1", exterior.transform, new Vector3(-6.2f, 0.04f, 9.5f), new Vector3(0.6f, 0.08f, 4.4f), matAdoquin);
        CrearCaja("Escalon_Ladrillo_2", exterior.transform, new Vector3(-6.8f, 0.02f, 9.5f), new Vector3(0.6f, 0.04f, 4.4f), matAdoquin);
    }

    static void CrearLosaConHuecoEscalera(string nombre, Transform padre, float yBase, float xMin, float xMax, Material mat)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        float yCentro = yBase + GrosorLosa * 0.5f;

        CrearCaja(nombre + "_Sur", grupo.transform, new Vector3((xMin + xMax) * 0.5f, yCentro, EscZMin * 0.5f), new Vector3(xMax - xMin, GrosorLosa, EscZMin), mat);
        CrearCaja(nombre + "_NorteOeste", grupo.transform, new Vector3((xMin + EscXMin) * 0.5f, yCentro, (EscZMin + FondoTotal) * 0.5f), new Vector3(EscXMin - xMin, GrosorLosa, FondoTotal - EscZMin), mat);
        CrearCaja(nombre + "_NorteEste", grupo.transform, new Vector3((EscXMax + xMax) * 0.5f, yCentro, (EscZMin + FondoTotal) * 0.5f), new Vector3(xMax - EscXMax, GrosorLosa, FondoTotal - EscZMin), mat);
    }

    static void AgregarFuegosConfigurados(Transform padre, string prefijo, Vector3[] posiciones, List<Fuego> destino, bool esGrande, float escalaIni, float escalaMax)
    {
        for (int i = 0; i < posiciones.Length; i++)
        {
            GameObject go = InstanciarPrefab(RutaPrefabFuego, $"Fuego_{prefijo}_{i + 1}", padre, posiciones[i], Quaternion.identity);
            if (go != null && go.TryGetComponent<Fuego>(out var comp))
            {
                SerializedObject so = new SerializedObject(comp);
                var pGrande = so.FindProperty("esFuegoGrande");
                var pCrece = so.FindProperty("creceConElTiempo");
                var pIni = so.FindProperty("escalaInicial");
                var pMax = so.FindProperty("escalaMaxima");
                if (pGrande != null) pGrande.boolValue = esGrande;
                if (pCrece != null) pCrece.boolValue = true;
                if (pIni != null) pIni.floatValue = escalaIni;
                if (pMax != null) pMax.floatValue = escalaMax;
                so.ApplyModifiedPropertiesWithoutUndo();
                destino.Add(comp);
            }
        }
    }

    static SenalSalidaEmergencia CrearSenalSalida(string nombre, Transform padre, Vector3 pos, Quaternion rot, List<SenalSalidaEmergencia> listaSenales)
    {
        GameObject go = InstanciarPrefab(RutaPrefabSalida, nombre, padre, pos, rot);
        if (go == null)
        {
            go = CrearGrupo(nombre, padre, pos);
            go.transform.localRotation = rot;
        }

        // Caja luminosa frontal con material de Shader Graph (SG_SenalEmergencia)
        GameObject panel = CrearCaja("Panel_Luminoso_SG", go.transform, new Vector3(0f, 0f, 0f), new Vector3(0.95f, 0.36f, 0.14f), matSenalEmergencia);
        if (panel.TryGetComponent<Collider>(out var colPanel)) Object.DestroyImmediate(colPanel);

        // Aplicar material Shader Graph también a cualquier renderer del prefab base
        List<Renderer> renderers = new List<Renderer>();
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer || r.GetComponent<TextMeshPro>() != null) continue;
            r.sharedMaterial = matSenalEmergencia;
            renderers.Add(r);
        }

        // Etiqueta frontal y trasera de la señal
        GameObject txtGo = new GameObject("Texto_Salida");
        txtGo.transform.SetParent(go.transform, false);
        txtGo.transform.localPosition = new Vector3(0f, 0f, -0.09f);
        TextMeshPro tmp = txtGo.AddComponent<TextMeshPro>();
        tmp.text = "SALIDA";
        tmp.fontSize = 2.2f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.rectTransform.sizeDelta = new Vector2(1.4f, 0.45f);

        // Luz auxiliar de emergencia de la señal (permanece encendida al cortarse la luz normal)
        Light luzSenal = CrearLuz("Luz_Senal", go.transform, new Vector3(0f, -0.25f, 0f), new Color(0.15f, 0.9f, 0.3f), 0.7f, 6.5f, true);

        SenalSalidaEmergencia comp = go.GetComponent<SenalSalidaEmergencia>();
        if (comp == null) comp = go.AddComponent<SenalSalidaEmergencia>();

        SerializedObject so = new SerializedObject(comp);
        var pRends = so.FindProperty("renderersSenal");
        if (pRends != null)
        {
            pRends.arraySize = renderers.Count;
            for (int i = 0; i < renderers.Count; i++)
                pRends.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];
        }
        var pLuz = so.FindProperty("luzSenal");
        if (pLuz != null) pLuz.objectReferenceValue = luzSenal;
        var pTxt = so.FindProperty("etiquetaTexto");
        if (pTxt != null) pTxt.objectReferenceValue = tmp;
        so.ApplyModifiedPropertiesWithoutUndo();

        listaSenales.Add(comp);
        return comp;
    }

    static void CrearExtintoresEdificio(Transform raiz)
    {
        GameObject grupo = CrearGrupo("Extintores_Edificio", raiz);
        NavMeshModifier mod = grupo.AddComponent<NavMeshModifier>();
        mod.ignoreFromBuild = true;
        mod.applyToChildren = true;

        Material matRojoExt = ObtenerOCrearMaterial("Mat_Extintor_Rojo", new Color(0.84f, 0.10f, 0.08f), 0.25f, 0.65f);
        Material matNegroExt = ObtenerOCrearMaterial("Mat_Extintor_Negro", new Color(0.12f, 0.12f, 0.14f), 0.1f, 0.4f);

        Vector3[] posiciones =
        {
            new Vector3(23.8f, 0f, 11.6f),           // Planta Baja junto al inicio del jugador
            new Vector3(45.2f, 0f, 6.4f),            // Planta Baja entrada Biblioteca
            new Vector3(32.4f, PasoPiso, 10.6f),     // Primer Piso junto a escaleras
            new Vector3(32.4f, PasoPiso * 2, 10.6f), // Segundo Piso junto a escaleras
            new Vector3(32.4f, PasoPiso * 4, 10.6f)  // Cuarto Piso junto a escaleras / labs
        };

        for (int i = 0; i < posiciones.Length; i++)
        {
            GameObject ext = CrearGrupo($"Extintor_{i + 1}", grupo.transform, posiciones[i]);

            GameObject tanque = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tanque.name = "Tanque";
            tanque.transform.SetParent(ext.transform, false);
            tanque.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            tanque.transform.localScale = new Vector3(0.24f, 0.34f, 0.24f);
            tanque.GetComponent<Renderer>().sharedMaterial = matRojoExt;
            if (tanque.TryGetComponent<Collider>(out var c1)) Object.DestroyImmediate(c1);

            GameObject boq = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            boq.name = "Boquilla";
            boq.transform.SetParent(ext.transform, false);
            boq.transform.localPosition = new Vector3(0.08f, 0.72f, 0f);
            boq.transform.localRotation = Quaternion.Euler(0f, 0f, -55f);
            boq.transform.localScale = new Vector3(0.06f, 0.16f, 0.06f);
            boq.GetComponent<Renderer>().sharedMaterial = matNegroExt;
            if (boq.TryGetComponent<Collider>(out var c2)) Object.DestroyImmediate(c2);

            GameObject lblGo = new GameObject("Etiqueta_Extintor");
            lblGo.transform.SetParent(ext.transform, false);
            lblGo.transform.localPosition = new Vector3(0f, 1.18f, 0f);
            TextMeshPro tmp = lblGo.AddComponent<TextMeshPro>();
            tmp.text = "EXTINTOR [E]";
            tmp.fontSize = 2.4f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.35f, 0.25f);
            tmp.rectTransform.sizeDelta = new Vector2(2.6f, 0.6f);

            ExtintorRecogible comp = ext.AddComponent<ExtintorRecogible>();
            SerializedObject so = new SerializedObject(comp);
            var pEtiq = so.FindProperty("etiqueta");
            if (pEtiq != null) pEtiq.objectReferenceValue = tmp;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // Centro del Laboratorio de Computación (Tercer Piso, Y = 11.10, lado norte X 31.4..42.8)
    static readonly Vector3 OrigenIncendioLab3 = new Vector3(37.1f, 11.10f, 17.0f);

    static void ReorganizarFuegosDesdeLaboratorio(Transform raiz, List<Fuego> iniciales, List<Fuego> propagacion)
    {
        GameObject grupo = CrearGrupo("Incendio_Origen_Lab_P3", raiz);
        List<Fuego> focosLab = new List<Fuego>();

        // Foco principal (grande, obliga a evacuar) junto a las computadoras
        AgregarFuegosConfigurados(grupo.transform, "Lab3_Origen", new[]
        {
            OrigenIncendioLab3,
            OrigenIncendioLab3 + new Vector3(-2.6f, 0f, 1.4f)
        }, focosLab, true, 1.45f, 2.2f);

        // Fuegos pequeños pegados a las paredes del laboratorio (apagables con extintor)
        AgregarFuegosConfigurados(grupo.transform, "Lab3_Pared", new[]
        {
            new Vector3(32.4f, 11.10f, 20.3f),
            new Vector3(41.8f, 11.10f, 20.3f),
            new Vector3(42.2f, 11.10f, 14.6f)
        }, focosLab, false, 0.72f, 1.35f);

        // Misión: cerrar la puerta del laboratorio para frenar humo y propagación
        MisionCerrarPuertaLab mision = grupo.AddComponent<MisionCerrarPuertaLab>();
        SerializedObject soMision = new SerializedObject(mision);
        var pRef = soMision.FindProperty("puntoReferencia");
        if (pRef != null) pRef.vector3Value = new Vector3(37.1f, 12.2f, 11.4f); // frente a la puerta, lado pasillo
        soMision.ApplyModifiedPropertiesWithoutUndo();

        List<Fuego> resto = new List<Fuego>();
        resto.AddRange(iniciales);
        resto.AddRange(propagacion);
        resto.RemoveAll(f => f == null);
        resto.Sort((a, b) => PesoDistanciaOrigen(a).CompareTo(PesoDistanciaOrigen(b)));

        iniciales.Clear();
        iniciales.AddRange(focosLab);
        propagacion.Clear();
        propagacion.AddRange(resto);
    }

    // La distancia vertical pesa más: el fuego avanza primero por el mismo piso.
    static float PesoDistanciaOrigen(Fuego f)
    {
        Vector3 d = f.transform.position - OrigenIncendioLab3;
        return new Vector2(d.x, d.z).magnitude + Mathf.Abs(d.y) * 4f;
    }

    static PropagadorIncendio CrearPropagadorIncendio(Transform raiz, List<Fuego> focosPropagacion)
    {
        GameObject go = CrearGrupo("Propagacion_Incendio", raiz);
        PropagadorIncendio prop = go.AddComponent<PropagadorIncendio>();

        SerializedObject so = new SerializedObject(prop);
        var pFocos = so.FindProperty("focosPropagacion");
        if (pFocos != null)
        {
            pFocos.arraySize = focosPropagacion.Count;
            for (int i = 0; i < focosPropagacion.Count; i++)
                pFocos.GetArrayElementAtIndex(i).objectReferenceValue = focosPropagacion[i];
        }
        var pRet = so.FindProperty("retardoInicial");
        if (pRet != null) pRet.floatValue = 6f;
        var pInt = so.FindProperty("intervaloEntreFocos");
        if (pInt != null) pInt.floatValue = 7f;
        so.ApplyModifiedPropertiesWithoutUndo();
        return prop;
    }

    static RutaBloqueada CrearRutaBloqueadaPasilloEste(Transform raiz, SenalSalidaEmergencia senalAsociada)
    {
        // Bloquea el pasillo Este entre los ascensores (X=33.6) y SalaAux (X=37.2) en Planta Baja.
        // Antes del derrumbe el paso está abierto en el NavMesh; a los 9s se activa NavMeshObstacle (carving)
        // obligando a las personas a recalcular la ruta por el lado Oeste de los ascensores (X < 25.4).
        GameObject go = CrearGrupo("Bloqueo_Ruta_PasilloEste", raiz, new Vector3(35.4f, 0f, 7.6f));
        NavMeshModifier mod = go.AddComponent<NavMeshModifier>();
        mod.ignoreFromBuild = true;
        mod.applyToChildren = true;

        NavMeshObstacle obst = go.AddComponent<NavMeshObstacle>();
        obst.shape = NavMeshObstacleShape.Box;
        obst.center = new Vector3(0f, 1.5f, 0f);
        obst.size = new Vector3(3.8f, 3.0f, 2.8f);
        obst.carving = true;
        obst.carveOnlyStationary = false;
        obst.enabled = false;

        GameObject escombros = CrearGrupo("Visual_Derrumbe", go.transform);
        CrearCaja("Bloque_Derrumbe_1", escombros.transform, new Vector3(-0.75f, 0.55f, 0.25f), new Vector3(1.5f, 1.1f, 1.3f), matEscombros).transform.localRotation = Quaternion.Euler(4f, 14f, -8f);
        CrearCaja("Bloque_Derrumbe_2", escombros.transform, new Vector3(0.85f, 0.48f, -0.2f), new Vector3(1.4f, 0.96f, 1.4f), matEscombros).transform.localRotation = Quaternion.Euler(-6f, -18f, 7f);
        CrearCaja("Viga_Caida", escombros.transform, new Vector3(0f, 1.28f, 0f), new Vector3(3.45f, 0.36f, 0.48f), matPortalGris).transform.localRotation = Quaternion.Euler(0f, 8f, -11f);
        CrearCaja("Bloque_Derrumbe_3", escombros.transform, new Vector3(0.1f, 0.42f, 0.65f), new Vector3(1.2f, 0.85f, 0.9f), matEscombros).transform.localRotation = Quaternion.Euler(10f, 26f, 5f);

        GameObject fuegoGo = InstanciarPrefab(RutaPrefabFuego, "Fuego_Bloqueo_PasilloEste", go.transform, new Vector3(0f, 0.2f, 0f), Quaternion.identity);
        Fuego fuegoComp = null;
        if (fuegoGo != null && fuegoGo.TryGetComponent<Fuego>(out fuegoComp))
        {
            SerializedObject soF = new SerializedObject(fuegoComp);
            var pGr = soF.FindProperty("esFuegoGrande");
            var pIn = soF.FindProperty("escalaInicial");
            var pMx = soF.FindProperty("escalaMaxima");
            if (pGr != null) pGr.boolValue = true;
            if (pIn != null) pIn.floatValue = 1.6f;
            if (pMx != null) pMx.floatValue = 2.3f;
            soF.ApplyModifiedPropertiesWithoutUndo();
        }

        escombros.SetActive(false);

        RutaBloqueada ruta = go.AddComponent<RutaBloqueada>();
        SerializedObject so = new SerializedObject(ruta);
        var pSeg = so.FindProperty("segundosHastaBloqueo");
        if (pSeg != null) pSeg.floatValue = 9f;
        var pObs = so.FindProperty("obstaculoNavMesh");
        if (pObs != null) pObs.objectReferenceValue = obst;
        var pVis = so.FindProperty("visualDerrumbe");
        if (pVis != null) pVis.objectReferenceValue = escombros;
        var pFue = so.FindProperty("fuegoBloqueo");
        if (pFue != null) pFue.objectReferenceValue = fuegoComp;
        var pSen = so.FindProperty("senalesAsociadas");
        if (pSen != null && senalAsociada != null)
        {
            pSen.arraySize = 1;
            pSen.GetArrayElementAtIndex(0).objectReferenceValue = senalAsociada;
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        return ruta;
    }

    static void AgregarLucesNivel(Transform padreNivel, Transform padreEmergencia, string prefijo, List<Light> lucesAlarma, List<Light> lucesNormales)
    {
        GameObject grupoLuz = CrearGrupo($"Iluminacion_{prefijo}", padreNivel);
        Vector3[] posAmb =
        {
            new Vector3(9.5f, 3.1f, 9.5f), new Vector3(28.5f, 3.1f, 9.5f),
            new Vector3(48.0f, 3.1f, 9.5f), new Vector3(68.0f, 3.1f, 9.5f)
        };
        for (int i = 0; i < posAmb.Length; i++)
            lucesNormales.Add(CrearLuz($"Luz_{prefijo}_{i + 1}", grupoLuz.transform, posAmb[i], new Color(1f, 0.96f, 0.88f), 1.4f, 20f, true));

        Vector3[] posAlarma =
        {
            new Vector3(27.0f, 3.1f, 9.5f), new Vector3(50.0f, 3.1f, 9.5f), new Vector3(70.0f, 3.1f, 10.5f)
        };
        for (int i = 0; i < posAlarma.Length; i++)
            lucesAlarma.Add(CrearLuz($"LuzAlarma_{prefijo}_{i + 1}", padreEmergencia, posAlarma[i], Color.red, 0f, 20f, false));
    }

    static void ConectarSistemaEmergencia(
        List<Fuego> fuegosIniciales,
        List<Light> lucesEmergencia,
        List<Light> lucesNormales,
        List<PersonaEvacuando> personas,
        List<SenalSalidaEmergencia> senales,
        PropagadorIncendio propagador,
        RutaBloqueada rutaBloqueada)
    {
        GameObject emergenciaRoot = GameObject.Find("Emergencia");
        if (emergenciaRoot != null)
        {
            foreach (Fuego fViejo in emergenciaRoot.GetComponentsInChildren<Fuego>(true))
            {
                Undo.RecordObject(fViejo.gameObject, "Desactivar fuego anterior");
                fViejo.gameObject.SetActive(false);
            }
        }

        LucesAlarma lucesAlarma = Object.FindAnyObjectByType<LucesAlarma>();
        if (lucesAlarma != null)
        {
            SerializedObject soLuces = new SerializedObject(lucesAlarma);
            SerializedProperty propEmer = soLuces.FindProperty("luces");
            if (propEmer != null && lucesEmergencia.Count > 0)
            {
                propEmer.arraySize = lucesEmergencia.Count;
                for (int i = 0; i < lucesEmergencia.Count; i++)
                    propEmer.GetArrayElementAtIndex(i).objectReferenceValue = lucesEmergencia[i];
            }
            SerializedProperty propNorm = soLuces.FindProperty("lucesNormales");
            if (propNorm != null && lucesNormales.Count > 0)
            {
                propNorm.arraySize = lucesNormales.Count;
                for (int i = 0; i < lucesNormales.Count; i++)
                    propNorm.GetArrayElementAtIndex(i).objectReferenceValue = lucesNormales[i];
            }
            soLuces.ApplyModifiedProperties();
            EditorUtility.SetDirty(lucesAlarma);
        }

        GestorEmergencia gestor = Object.FindAnyObjectByType<GestorEmergencia>();
        if (gestor != null)
        {
            // La alarma suena ~3 s después de empezar (examen en el auditorio interrumpido)
            SerializedObject soRetardo = new SerializedObject(gestor);
            SerializedProperty pRetardo = soRetardo.FindProperty("segundosAntesDeEmpezar");
            if (pRetardo != null)
            {
                pRetardo.floatValue = 3f;
                soRetardo.ApplyModifiedPropertiesWithoutUndo();
            }

            SerializedObject soGestor = new SerializedObject(gestor);
            SerializedProperty propEvento = soGestor.FindProperty("alIniciarEmergencia");
            SerializedProperty calls = propEvento?.FindPropertyRelative("m_PersistentCalls.m_Calls");
            if (calls != null)
            {
                for (int i = calls.arraySize - 1; i >= 0; i--)
                {
                    Object t = calls.GetArrayElementAtIndex(i).FindPropertyRelative("m_Target")?.objectReferenceValue;
                    if (t == null || t is Fuego || t is PersonaEvacuando || t is SenalSalidaEmergencia || t is PropagadorIncendio || t is RutaBloqueada)
                        calls.DeleteArrayElementAtIndex(i);
                }
                soGestor.ApplyModifiedProperties();
            }

            var field = typeof(GestorEmergencia).GetField("alIniciarEmergencia",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field?.GetValue(gestor) is UnityEvent evento)
            {
                foreach (Fuego f in fuegosIniciales) UnityEventTools.AddVoidPersistentListener(evento, f.Encender);
                foreach (PersonaEvacuando p in personas) UnityEventTools.AddVoidPersistentListener(evento, p.Evacuar);
                foreach (SenalSalidaEmergencia s in senales) UnityEventTools.AddVoidPersistentListener(evento, s.ActivarEmergencia);
                if (propagador != null) UnityEventTools.AddVoidPersistentListener(evento, propagador.IniciarPropagacion);
                if (rutaBloqueada != null) UnityEventTools.AddVoidPersistentListener(evento, rutaBloqueada.ProgramarBloqueo);
                EditorUtility.SetDirty(gestor);
            }
        }
    }

    static void UbicarJugadorYLimites()
    {
        ControladorPrimeraPersona jugador = Object.FindAnyObjectByType<ControladorPrimeraPersona>();
        if (jugador != null)
        {
            Undo.RecordObject(jugador.transform, "Ubicar Jugador");
            // Inicio: rindiendo examen en el Salón Auditorio del 4° piso (Y = 14.80)
            jugador.transform.position = new Vector3(12.0f, 4f * PasoPiso + 0.05f, 10.5f);
            jugador.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            if (jugador.GetComponent<ControladorExtintor>() == null)
            {
                jugador.gameObject.AddComponent<ControladorExtintor>();
                EditorUtility.SetDirty(jugador.gameObject);
            }
            if (jugador.GetComponent<ControladorPuertas>() == null)
            {
                jugador.gameObject.AddComponent<ControladorPuertas>();
                EditorUtility.SetDirty(jugador.gameObject);
            }

            // Humo m\u00e1s jugable: da\u00f1o m\u00e1s lento y escalado por piso (PB = 0, P1 < P2 < P3 < P4)
            SaludJugador salud = jugador.GetComponent<SaludJugador>();
            if (salud != null)
            {
                SerializedObject soS = new SerializedObject(salud);
                soS.FindProperty("danoHumoDePie").floatValue = 2.2f;
                soS.FindProperty("danoHumoAgachado").floatValue = 0.5f;
                SerializedProperty pMult = soS.FindProperty("multiplicadorPorPiso");
                float[] mults = { 0f, 0.35f, 0.65f, 1f, 1.25f };
                pMult.arraySize = mults.Length;
                for (int i = 0; i < mults.Length; i++) pMult.GetArrayElementAtIndex(i).floatValue = mults[i];
                soS.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(salud);
            }
        }

        // El humo se expande mucho m\u00e1s lento (150 s hasta el m\u00e1ximo y densidad menor)
        HumoAmbiente humo = Object.FindAnyObjectByType<HumoAmbiente>();
        if (humo != null)
        {
            SerializedObject soH = new SerializedObject(humo);
            soH.FindProperty("densidadMaxima").floatValue = 0.045f;
            soH.FindProperty("segundosHastaMaximo").floatValue = 150f;
            soH.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(humo);
        }

        LimiteEscenario limite = Object.FindAnyObjectByType<LimiteEscenario>();
        if (limite != null)
        {
            SerializedObject so = new SerializedObject(limite);
            SerializedProperty prop = so.FindProperty("limites");
            if (prop != null)
            {
                prop.boundsValue = new Bounds(new Vector3(41f, 12f, 6.0f), new Vector3(124f, 44f, 60f));
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(limite);
            }
        }
    }

    static void CrearLosaInclinada(string nombre, Transform padre, Vector3 inicio, Vector3 fin, float ancho, float espesor, Material mat)
    {
        float largo = Vector3.Distance(inicio, fin);
        Vector3 dir = (fin - inicio).normalized;
        GameObject losa = CrearCaja(nombre, padre, (inicio + fin) * 0.5f, new Vector3(ancho, espesor, largo), mat);
        losa.transform.localRotation = Quaternion.LookRotation(dir);
    }

    static void CrearBarandalTerraza(string nombre, Transform padre, Vector3 inicio, Vector3 fin)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        float longitud = Vector3.Distance(inicio, fin);
        Quaternion rot = Quaternion.LookRotation((fin - inicio).normalized);
        int segmentos = Mathf.Max(1, Mathf.RoundToInt(longitud / 2.5f));
        for (int i = 0; i <= segmentos; i++)
        {
            Vector3 p = Vector3.Lerp(inicio, fin, (float)i / segmentos);
            CrearCaja($"{nombre}_Poste_{i}", grupo.transform, new Vector3(p.x, 0.58f, p.z), new Vector3(0.09f, 1.16f, 0.09f), matBarroteTerraza);
        }
        GameObject top = CrearCaja(nombre + "_Pasamanos", grupo.transform,
            new Vector3((inicio.x + fin.x) * 0.5f, 1.12f, (inicio.z + fin.z) * 0.5f),
            new Vector3(0.14f, 0.14f, longitud + 0.1f), matBarroteTerraza);
        top.transform.localRotation = rot;

        float[] ys = { 0.30f, 0.58f, 0.85f };
        for (int b = 0; b < ys.Length; b++)
        {
            GameObject r = CrearCaja($"{nombre}_Barrote_{b + 1}", grupo.transform,
                new Vector3((inicio.x + fin.x) * 0.5f, ys[b], (inicio.z + fin.z) * 0.5f),
                new Vector3(0.04f, 0.04f, longitud + 0.04f), matBarandal);
            r.transform.localRotation = rot;
        }
    }

    static void CrearMuroHorizontal(string nombre, Transform padre, float x1, float x2, float z, Material mat)
    {
        float largo = Mathf.Abs(x2 - x1);
        if (largo < 0.02f) return;
        CrearCaja(nombre, padre, new Vector3((x1 + x2) * 0.5f, AlturaLibre * 0.5f, z), new Vector3(largo + GrosorPared, AlturaLibre, GrosorPared), mat);
    }

    static void CrearMuroVertical(string nombre, Transform padre, float x, float z1, float z2, Material mat)
    {
        float largo = Mathf.Abs(z2 - z1);
        if (largo < 0.02f) return;
        CrearCaja(nombre, padre, new Vector3(x, AlturaLibre * 0.5f, (z1 + z2) * 0.5f), new Vector3(GrosorPared, AlturaLibre, largo + GrosorPared), mat);
    }

    static void CrearMuroHorizontalConPuerta(string nombre, Transform padre, float x1, float x2, float z, float px1, float px2, Material mat, Material marco, Material matHoja, bool abrirNorte)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        if (px1 > x1 + 0.02f) CrearMuroHorizontal(nombre + "_Izq", grupo.transform, x1, px1, z, mat);
        if (x2 > px2 + 0.02f) CrearMuroHorizontal(nombre + "_Der", grupo.transform, px2, x2, z, mat);

        float ancho = px2 - px1;
        float cx = (px1 + px2) * 0.5f;
        float altoDintel = AlturaLibre - AlturaPuerta;
        CrearCaja(nombre + "_Dintel", grupo.transform, new Vector3(cx, AlturaPuerta + altoDintel * 0.5f, z), new Vector3(ancho, altoDintel, GrosorPared), mat);
        CrearCaja(nombre + "_Marco", grupo.transform, new Vector3(cx, AlturaPuerta - 0.03f, z), new Vector3(ancho, 0.06f, GrosorPared + 0.04f), marco);

        if (matHoja != null)
        {
            GameObject pivote = CrearGrupo(nombre + "_PuertaPivote", grupo.transform, new Vector3(px1 + 0.04f, 0f, z));
            NavMeshModifier modPuerta = pivote.AddComponent<NavMeshModifier>();
            modPuerta.ignoreFromBuild = true;
            modPuerta.applyToChildren = true;

            if (matHoja == matPuertaMadera)
            {
                // Puerta de madera con mirilla (mini ventana) en ambas caras
                ConstruirHojaMadera(nombre, pivote.transform, ancho - 0.08f, 1f, matHoja);
            }
            else
            {
                GameObject hoja = CrearCaja(nombre + "_HojaMadera", pivote.transform,
                    new Vector3(ancho * 0.48f, AlturaPuerta * 0.5f, 0f), new Vector3(ancho * 0.94f, AlturaPuerta - 0.06f, 0.05f), matHoja);
                CrearCaja(nombre + "_ManijaFront", hoja.transform, new Vector3(0.36f, -0.15f, 0.5f), new Vector3(0.10f, 0.08f, 1.4f), marco);
            }

            // Abre siempre hacia el interior del ambiente (lado indicado por abrirNorte)
            float angAbierta = abrirNorte ? -85f : 85f;
            PuertaInteractiva puertaComp = pivote.AddComponent<PuertaInteractiva>();
            SerializedObject soP = new SerializedObject(puertaComp);
            soP.FindProperty("tipo").enumValueIndex = (int)PuertaInteractiva.TipoMovimiento.Giratoria;
            soP.FindProperty("abiertaAlInicio").boolValue = false;
            soP.FindProperty("anguloCerrada").floatValue = 0f;
            soP.FindProperty("anguloAbierta").floatValue = angAbierta;
            soP.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // Hoja de madera con mirilla vidriada, marco de aluminio y manijas en ambas caras.
    // signoX = +1: la hoja se extiende hacia +X desde el pivote; -1: hacia -X.
    static void ConstruirHojaMadera(string nombre, Transform pivote, float anchoHoja, float signoX, Material matHoja)
    {
        float cx = signoX * anchoHoja * 0.5f;
        CrearCaja(nombre + "_HojaMadera", pivote, new Vector3(cx, AlturaPuerta * 0.5f, 0f),
            new Vector3(anchoHoja - 0.02f, AlturaPuerta - 0.06f, 0.05f), matHoja);

        float anchoMir = Mathf.Clamp(anchoHoja * 0.36f, 0.18f, 0.32f);
        float altoMir = 0.50f;
        float yMir = AlturaPuerta * 0.72f;
        Material matMarcoMir = matBarandal != null ? matBarandal : matMarco;
        Decorativo(CrearCaja(nombre + "_Mirilla_Vidrio", pivote, new Vector3(cx, yMir, 0f), new Vector3(anchoMir, altoMir, 0.058f), matVidrioVentana));
        Decorativo(CrearCaja(nombre + "_Mirilla_MSup", pivote, new Vector3(cx, yMir + altoMir * 0.5f + 0.02f, 0f), new Vector3(anchoMir + 0.08f, 0.04f, 0.066f), matMarcoMir));
        Decorativo(CrearCaja(nombre + "_Mirilla_MInf", pivote, new Vector3(cx, yMir - altoMir * 0.5f - 0.02f, 0f), new Vector3(anchoMir + 0.08f, 0.04f, 0.066f), matMarcoMir));
        Decorativo(CrearCaja(nombre + "_Mirilla_MIzq", pivote, new Vector3(cx - anchoMir * 0.5f - 0.02f, yMir, 0f), new Vector3(0.04f, altoMir, 0.066f), matMarcoMir));
        Decorativo(CrearCaja(nombre + "_Mirilla_MDer", pivote, new Vector3(cx + anchoMir * 0.5f + 0.02f, yMir, 0f), new Vector3(0.04f, altoMir, 0.066f), matMarcoMir));

        float xManija = signoX * (anchoHoja - 0.14f);
        Decorativo(CrearCaja(nombre + "_Manija_Frente", pivote, new Vector3(xManija, 1.0f, 0.055f), new Vector3(0.14f, 0.03f, 0.03f), matMarcoMir));
        Decorativo(CrearCaja(nombre + "_Manija_Dorso", pivote, new Vector3(xManija, 1.0f, -0.055f), new Vector3(0.14f, 0.03f, 0.03f), matMarcoMir));
    }

    static GameObject Decorativo(GameObject go)
    {
        if (go != null && go.TryGetComponent<Collider>(out var c)) UnityEngine.Object.DestroyImmediate(c);
        return go;
    }

    // Puerta doble de madera (dos hojas con mirilla) que abre hacia el lado indicado.
    static void CrearMuroHorizontalConPuertaDoble(string nombre, Transform padre, float x1, float x2, float z, float px1, float px2, Material mat, Material marco, Material matHoja, bool abrirNorte)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        if (px1 > x1 + 0.02f) CrearMuroHorizontal(nombre + "_Izq", grupo.transform, x1, px1, z, mat);
        if (x2 > px2 + 0.02f) CrearMuroHorizontal(nombre + "_Der", grupo.transform, px2, x2, z, mat);

        float ancho = px2 - px1;
        float cx = (px1 + px2) * 0.5f;
        float altoDintel = AlturaLibre - AlturaPuerta;
        CrearCaja(nombre + "_Dintel", grupo.transform, new Vector3(cx, AlturaPuerta + altoDintel * 0.5f, z), new Vector3(ancho, altoDintel, GrosorPared), mat);
        CrearCaja(nombre + "_Marco", grupo.transform, new Vector3(cx, AlturaPuerta - 0.03f, z), new Vector3(ancho, 0.06f, GrosorPared + 0.04f), marco);

        GameObject conjunto = CrearGrupo(nombre + "_PuertaDoble", grupo.transform);
        NavMeshModifier mod = conjunto.AddComponent<NavMeshModifier>();
        mod.ignoreFromBuild = true;
        mod.applyToChildren = true;

        float anchoHoja = (ancho - 0.06f) * 0.5f - 0.01f;
        GameObject pivIzq = CrearGrupo(nombre + "_PivoteIzq", conjunto.transform, new Vector3(px1 + 0.03f, 0f, z));
        GameObject pivDer = CrearGrupo(nombre + "_PivoteDer", conjunto.transform, new Vector3(px2 - 0.03f, 0f, z));
        ConstruirHojaMadera(nombre + "_HIzq", pivIzq.transform, anchoHoja, 1f, matHoja);
        ConstruirHojaMadera(nombre + "_HDer", pivDer.transform, anchoHoja, -1f, matHoja);

        // Hoja izquierda (+X) abre al norte con -85; la derecha (-X) con +85.
        float angIzq = abrirNorte ? -85f : 85f;
        PuertaInteractiva comp = conjunto.AddComponent<PuertaInteractiva>();
        SerializedObject so = new SerializedObject(comp);
        so.FindProperty("tipo").enumValueIndex = (int)PuertaInteractiva.TipoMovimiento.Giratoria;
        so.FindProperty("abiertaAlInicio").boolValue = false;
        so.FindProperty("anguloCerrada").floatValue = 0f;
        so.FindProperty("anguloAbierta").floatValue = angIzq;
        so.FindProperty("pivoteGiro").objectReferenceValue = pivIzq.transform;
        so.FindProperty("pivoteSecundario").objectReferenceValue = pivDer.transform;
        so.FindProperty("anguloAbiertaSecundaria").floatValue = -angIzq;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void CrearMuroVerticalConPuerta(string nombre, Transform padre, float x, float z1, float z2, float pz1, float pz2, Material mat, Material marco)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        if (pz1 > z1 + 0.02f) CrearMuroVertical(nombre + "_Sur", grupo.transform, x, z1, pz1, mat);
        if (z2 > pz2 + 0.02f) CrearMuroVertical(nombre + "_Norte", grupo.transform, x, pz2, z2, mat);

        float ancho = pz2 - pz1;
        float cz = (pz1 + pz2) * 0.5f;
        float altoDintel = AlturaLibre - AlturaPuerta;
        CrearCaja(nombre + "_Dintel", grupo.transform, new Vector3(x, AlturaPuerta + altoDintel * 0.5f, cz), new Vector3(GrosorPared, altoDintel, ancho), mat);
        CrearCaja(nombre + "_Marco", grupo.transform, new Vector3(x, AlturaPuerta - 0.03f, cz), new Vector3(GrosorPared + 0.04f, 0.06f, ancho), marco);
    }

    static void CrearMuroHorizontalConVentana(string nombre, Transform padre, float x1, float x2, float z, float vx1, float vx2, Material mat, Material marco, Material vidrio)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        if (vx1 > x1 + 0.02f) CrearMuroHorizontal(nombre + "_Izq", grupo.transform, x1, vx1, z, mat);
        if (x2 > vx2 + 0.02f) CrearMuroHorizontal(nombre + "_Der", grupo.transform, vx2, x2, z, mat);
        AgregarVentanaHorizontal(nombre, grupo.transform, vx1, vx2, z, mat, marco, vidrio);
    }

    static void CrearMuroHorizontalConDosVentanas(string nombre, Transform padre, float x1, float x2, float z, float v1x1, float v1x2, float v2x1, float v2x2, Material mat, Material marco, Material vidrio)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        CrearMuroHorizontal(nombre + "_T1", grupo.transform, x1, v1x1, z, mat);
        CrearMuroHorizontal(nombre + "_T2", grupo.transform, v1x2, v2x1, z, mat);
        CrearMuroHorizontal(nombre + "_T3", grupo.transform, v2x2, x2, z, mat);
        AgregarVentanaHorizontal(nombre + "_V1", grupo.transform, v1x1, v1x2, z, mat, marco, vidrio);
        AgregarVentanaHorizontal(nombre + "_V2", grupo.transform, v2x1, v2x2, z, mat, marco, vidrio);
    }

    static void AgregarVentanaHorizontal(string prefijo, Transform padre, float vx1, float vx2, float z, Material mat, Material marco, Material vidrio)
    {
        float ancho = vx2 - vx1;
        float cx = (vx1 + vx2) * 0.5f;
        float altoV = AlturaSupVentana - AlturaAntepecho;
        CrearCaja(prefijo + "_Antep", padre, new Vector3(cx, AlturaAntepecho * 0.5f, z), new Vector3(ancho, AlturaAntepecho, GrosorPared), mat);
        CrearCaja(prefijo + "_Dintel", padre, new Vector3(cx, AlturaSupVentana + (AlturaLibre - AlturaSupVentana) * 0.5f, z), new Vector3(ancho, AlturaLibre - AlturaSupVentana, GrosorPared), mat);
        CrearCaja(prefijo + "_MInf", padre, new Vector3(cx, AlturaAntepecho + 0.03f, z), new Vector3(ancho, 0.06f, GrosorPared + 0.04f), marco);
        CrearCaja(prefijo + "_MSup", padre, new Vector3(cx, AlturaSupVentana - 0.03f, z), new Vector3(ancho, 0.06f, GrosorPared + 0.04f), marco);
        CrearCaja(prefijo + "_Vidrio", padre, new Vector3(cx, AlturaAntepecho + altoV * 0.5f, z), new Vector3(ancho - 0.08f, altoV - 0.08f, 0.04f), vidrio);
    }

    static void CrearMuroVerticalConVentana(string nombre, Transform padre, float x, float z1, float z2, float vz1, float vz2, Material mat, Material marco, Material vidrio)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        if (vz1 > z1 + 0.02f) CrearMuroVertical(nombre + "_Sur", grupo.transform, x, z1, vz1, mat);
        if (z2 > vz2 + 0.02f) CrearMuroVertical(nombre + "_Norte", grupo.transform, x, vz2, z2, mat);

        float ancho = vz2 - vz1;
        float cz = (vz1 + vz2) * 0.5f;
        float altoV = AlturaSupVentana - AlturaAntepecho;
        CrearCaja(nombre + "_Antep", grupo.transform, new Vector3(x, AlturaAntepecho * 0.5f, cz), new Vector3(GrosorPared, AlturaAntepecho, ancho), mat);
        CrearCaja(nombre + "_Dintel", grupo.transform, new Vector3(x, AlturaSupVentana + (AlturaLibre - AlturaSupVentana) * 0.5f, cz), new Vector3(GrosorPared, AlturaLibre - AlturaSupVentana, ancho), mat);
        CrearCaja(nombre + "_MInf", grupo.transform, new Vector3(x, AlturaAntepecho + 0.03f, cz), new Vector3(GrosorPared + 0.04f, 0.06f, ancho), marco);
        CrearCaja(nombre + "_MSup", grupo.transform, new Vector3(x, AlturaSupVentana - 0.03f, cz), new Vector3(GrosorPared + 0.04f, 0.06f, ancho), marco);
        CrearCaja(nombre + "_Vidrio", grupo.transform, new Vector3(x, AlturaAntepecho + altoV * 0.5f, cz), new Vector3(0.04f, altoV - 0.08f, ancho - 0.08f), vidrio);
    }

    static void CrearPuertaCorredizaVidrio(string nombre, Transform padre, float x, float z1, float z2, float pz1, float pz2, Material mat, Material marco, Material vidrio)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        if (pz1 > z1 + 0.02f) CrearMuroVertical(nombre + "_Sur", grupo.transform, x, z1, pz1, mat);
        if (z2 > pz2 + 0.02f) CrearMuroVertical(nombre + "_Norte", grupo.transform, x, pz2, z2, mat);

        float ancho = pz2 - pz1;
        float cz = (pz1 + pz2) * 0.5f;
        float altoDintel = AlturaLibre - AlturaPuerta;
        CrearCaja(nombre + "_Dintel", grupo.transform, new Vector3(x, AlturaPuerta + altoDintel * 0.5f, cz), new Vector3(GrosorPared, altoDintel, ancho), mat);
        CrearCaja(nombre + "_Riel", grupo.transform, new Vector3(x, AlturaPuerta - 0.04f, cz), new Vector3(GrosorPared + 0.06f, 0.08f, ancho), marco);

        float hojaAncho = ancho * 0.28f;
        Vector3 posAbiertaS = new Vector3(x - 0.03f, AlturaPuerta * 0.5f, pz1 + hojaAncho * 0.5f);
        Vector3 posCerradaS = new Vector3(x - 0.03f, AlturaPuerta * 0.5f, cz - hojaAncho * 0.5f);
        Vector3 posAbiertaN = new Vector3(x + 0.03f, AlturaPuerta * 0.5f, pz2 - hojaAncho * 0.5f);
        Vector3 posCerradaN = new Vector3(x + 0.03f, AlturaPuerta * 0.5f, cz + hojaAncho * 0.5f);

        GameObject conjunto = CrearGrupo(nombre + "_CorredizaInteractiva", grupo.transform);
        conjunto.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        conjunto.GetComponent<NavMeshModifier>().applyToChildren = true;

        GameObject h1 = CrearCaja(nombre + "_HojaSur", conjunto.transform, posAbiertaS, new Vector3(0.04f, AlturaPuerta - 0.08f, hojaAncho), vidrio);
        GameObject h2 = CrearCaja(nombre + "_HojaNorte", conjunto.transform, posAbiertaN, new Vector3(0.04f, AlturaPuerta - 0.08f, hojaAncho), vidrio);

        PuertaInteractiva corr = conjunto.AddComponent<PuertaInteractiva>();
        SerializedObject soC = new SerializedObject(corr);
        soC.FindProperty("tipo").enumValueIndex = (int)PuertaInteractiva.TipoMovimiento.Corrediza;
        soC.FindProperty("abiertaAlInicio").boolValue = true;
        soC.FindProperty("hojaPrimaria").objectReferenceValue = h1.transform;
        soC.FindProperty("hojaSecundaria").objectReferenceValue = h2.transform;
        soC.FindProperty("posCerradaA").vector3Value = posCerradaS;
        soC.FindProperty("posAbiertaA").vector3Value = posAbiertaS;
        soC.FindProperty("posCerradaB").vector3Value = posCerradaN;
        soC.FindProperty("posAbiertaB").vector3Value = posAbiertaN;
        soC.ApplyModifiedPropertiesWithoutUndo();
    }

    static void CrearPilarCircular(string nombre, Transform padre, float x, float z, float diametro, float altura, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = new Vector3(x, altura * 0.5f, z);
        go.transform.localScale = new Vector3(diametro, altura * 0.5f, diametro);
        if (mat != null && go.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = mat;
    }

    static void CrearBancaMadera(string nombre, Transform padre, Vector3 pos, Vector3 tam, Material mat)
    {
        GameObject grupo = CrearGrupo(nombre, padre, pos);
        CrearCaja(nombre + "_Asiento", grupo.transform, new Vector3(0f, tam.y - 0.05f, 0f), new Vector3(tam.x, 0.10f, tam.z), mat);
        float xp = tam.x * 0.35f;
        float[] zps = { -tam.z * 0.42f, 0f, tam.z * 0.42f };
        for (int i = 0; i < zps.Length; i++)
        {
            CrearCaja($"{nombre}_PI_{i}", grupo.transform, new Vector3(-xp, (tam.y - 0.10f) * 0.5f, zps[i]), new Vector3(0.12f, tam.y - 0.10f, 0.18f), mat);
            CrearCaja($"{nombre}_PD_{i}", grupo.transform, new Vector3(xp, (tam.y - 0.10f) * 0.5f, zps[i]), new Vector3(0.12f, tam.y - 0.10f, 0.18f), mat);
        }
    }

    static GameObject CrearGrupo(string nombre, Transform padre, Vector3? posLocal = null)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        if (posLocal.HasValue) go.transform.localPosition = posLocal.Value;
        return go;
    }

    static GameObject CrearCaja(string nombre, Transform padre, Vector3 pos, Vector3 escala, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        if (mat != null && go.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = mat;
        return go;
    }

    static GameObject InstanciarPrefab(string ruta, string nombre, Transform padre, Vector3 pos, Quaternion rot)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
        if (prefab == null) return null;
        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        inst.name = nombre;
        inst.transform.localPosition = pos;
        inst.transform.localRotation = rot;
        return inst;
    }

    static Light CrearLuz(string nombre, Transform padre, Vector3 pos, Color color, float intensidad, float rango, bool encendida)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        Light luz = go.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = color;
        luz.intensity = intensidad;
        luz.range = rango;
        luz.enabled = encendida;
        return luz;
    }

    static void CrearEtiqueta(string nombre, Transform padre, string texto, Vector3 pos, float rotY, float tam = 3.8f)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.text = texto;
        tmp.fontSize = tam;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.15f, 0.15f, 0.18f);
        tmp.rectTransform.sizeDelta = new Vector2(5f, 1.5f);
    }

    static void AsegurarCarpetaMateriales()
    {
        if (!AssetDatabase.IsValidFolder(CarpetaMatEdificio))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materiales"))
                AssetDatabase.CreateFolder("Assets", "Materiales");
            AssetDatabase.CreateFolder("Assets/Materiales", "Edificio");
        }
    }

    static Material ObtenerOCrearMaterial(string nombre, Color color, float metallic = 0f, float smoothness = 0.25f)
    {
        AsegurarCarpetaMateriales();
        string ruta = $"{CarpetaMatEdificio}/{nombre}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(mat, ruta);
        return mat;
    }

    static Material ObtenerOCrearMaterialVidrio(string nombre, Color color)
    {
        AsegurarCarpetaMateriales();
        string ruta = $"{CarpetaMatEdificio}/{nombre}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.9f);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
        AssetDatabase.CreateAsset(mat, ruta);
        return mat;
    }
}
