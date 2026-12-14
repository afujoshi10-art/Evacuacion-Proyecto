using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class ConstruirEdificioFICCT
{
    private const float FloorHeight = 4.0f;
    private const float SlabThickness = 0.20f;
    private const float ClearHeight = FloorHeight - SlabThickness; // 3.80 m
    private const float WallThick = 0.20f;
    private const float WidthX = 64.0f;
    private const float DepthZ = 20.0f;

    private static Material _matSalmon;
    private static Material _matMuroCrema;
    private static Material _matZocaloGris;
    private static Material _matPisoBaldosa;
    private static Material _matPilarBlanco;
    private static Material _matGranito;
    private static Material _matEstructuraBlanca;
    private static Material _matPasamanosMadera;
    private static Material _matMetalGris;
    private static Material _matAluminio;
    private static Material _matVidrio;
    private static Material _matPuertaMadera;
    private static Material _matBancaMadera;
    private static Material _matBarandaNaranja;
    private static Material _matLedBlanco;
    private static Material _matAscensor;
    private static Material _matCortinaAzul;
    private static Material _matCortinaRoja;
    private static Material _matMesaClara;
    private static Material _matSillaAzul;
    private static Material _matBordeAzul;
    private static Material _matPizarraBlanca;
    private static Material _matCeramicaBlanca;
    private static Material _matMesonPiedra;
    private static Material _matEspejo;
    private static Material _matPcBlanca;
    private static Material _matPantallaOscura;
    private static Material _matTecladoOscuro;
    private static Material _matEscaleraMadera;

    [MenuItem("Tools/FICCT/Construir Edificio Completo")]
    public static void ConstruirTodo()
    {
        EnsureFolder("Assets/Materials");
        CreateAllMaterials();

        GameObject existing = GameObject.Find("Edificio_FICCT");
        if (existing != null)
            Object.DestroyImmediate(existing);

        GameObject root = new GameObject("Edificio_FICCT");
        GameObject pb = CreateEmpty("Planta_Baja", root.transform);
        GameObject p1 = CreateEmpty("Primer_Piso", root.transform);
        GameObject p2 = CreateEmpty("Segundo_Piso", root.transform);
        GameObject p3 = CreateEmpty("Tercer_Piso", root.transform);
        GameObject p4 = CreateEmpty("Cuarto_Piso", root.transform);
        GameObject escAsc = CreateEmpty("Escaleras_Y_Ascensores", root.transform);
        CreateEmpty("Materiales", root.transform);

        BuildSalmonStructure(root.transform);
        BuildStairsAndElevators(escAsc.transform);
        BuildPlantaBaja(pb.transform);
        BuildUpperFloor(p1.transform, 1, 4.0f, false, false, false, false);
        BuildUpperFloor(p2.transform, 2, 8.0f, true, false, false, false);
        BuildUpperFloor(p3.transform, 3, 12.0f, true, true, false, false);
        BuildUpperFloor(p4.transform, 4, 16.0f, false, true, true, true);

        // Roof above 4th floor (X = 0..64, Z = 0..20 at Y = 20.0)
        BuildSlabWithCutouts(p4.transform, "Techo_Edificio", 20.0f, SlabThickness, _matMuroCrema,
            0f, WidthX, 0f, DepthZ, new List<Rect>());

        AssetDatabase.SaveAssets();
        Debug.Log("[FICCT] Edificio_FICCT completo (PB + 4 Pisos) construido correctamente.");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string[] parts = path.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static void CreateAllMaterials()
    {
        _matSalmon = CreateUrpMat("Mat_Marco_Salmon", new Color(0.91f, 0.48f, 0.44f, 1f), 0f, 0.35f);
        _matMuroCrema = CreateUrpMat("Mat_Muro_Crema", new Color(0.95f, 0.93f, 0.87f, 1f), 0f, 0.25f);
        _matZocaloGris = CreateUrpMat("Mat_Zocalo_Gris", new Color(0.62f, 0.63f, 0.65f, 1f), 0.1f, 0.35f);
        _matPisoBaldosa = CreateUrpMat("Mat_Piso_Baldosa", new Color(0.85f, 0.84f, 0.80f, 1f), 0.05f, 0.78f);
        _matPilarBlanco = CreateUrpMat("Mat_Pilar_Blanco", new Color(0.97f, 0.97f, 0.96f, 1f), 0f, 0.40f);
        _matGranito = CreateUrpMat("Mat_Granito_Gris", new Color(0.78f, 0.79f, 0.81f, 1f), 0f, 0.45f);
        Texture2D graniteTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Materials/Tex_Granito.png");
        if (graniteTex != null)
        {
            _matGranito.SetTexture("_BaseMap", graniteTex);
            _matGranito.SetTextureScale("_BaseMap", new Vector2(3f, 1f));
            EditorUtility.SetDirty(_matGranito);
        }

        _matEstructuraBlanca = CreateUrpMat("Mat_Estructura_Zigzag_Blanca", new Color(0.95f, 0.95f, 0.95f, 1f), 0f, 0.40f);
        _matPasamanosMadera = CreateUrpMat("Mat_Pasamanos_Madera", new Color(0.48f, 0.20f, 0.12f, 1f), 0f, 0.55f);
        _matMetalGris = CreateUrpMat("Mat_Metal_Gris", new Color(0.45f, 0.48f, 0.52f, 1f), 0.85f, 0.65f);
        _matAluminio = CreateUrpMat("Mat_Aluminio", new Color(0.82f, 0.84f, 0.86f, 1f), 0.70f, 0.72f);
        _matVidrio = CreateGlassMat("Mat_Vidrio", new Color(0.65f, 0.85f, 0.95f, 0.30f));
        _matPuertaMadera = CreateUrpMat("Mat_Puerta_Madera_Clara", new Color(0.58f, 0.38f, 0.20f, 1f), 0f, 0.45f);
        _matBancaMadera = CreateUrpMat("Mat_Banca_Madera", new Color(0.52f, 0.31f, 0.16f, 1f), 0f, 0.45f);
        _matBarandaNaranja = CreateUrpMat("Mat_Baranda_Naranja", new Color(0.78f, 0.40f, 0.16f, 1f), 0f, 0.45f);
        _matLedBlanco = CreateEmissiveMat("Mat_LED_Blanco", new Color(1f, 1f, 0.98f, 1f), new Color(1.6f, 1.6f, 1.55f, 1f));
        _matAscensor = CreateUrpMat("Mat_Ascensor", new Color(0.55f, 0.58f, 0.62f, 1f), 0.65f, 0.60f);

        _matCortinaAzul = CreateUrpMat("Mat_Cortina_Azul", new Color(0.08f, 0.14f, 0.34f, 1f), 0f, 0.15f);
        _matCortinaRoja = CreateUrpMat("Mat_Cortina_Roja", new Color(0.58f, 0.08f, 0.10f, 1f), 0f, 0.15f);
        _matMesaClara = CreateUrpMat("Mat_Mesa_Clara", new Color(0.90f, 0.87f, 0.80f, 1f), 0f, 0.50f);
        _matSillaAzul = CreateUrpMat("Mat_Silla_Azul", new Color(0.14f, 0.34f, 0.70f, 1f), 0.05f, 0.45f);
        _matBordeAzul = CreateUrpMat("Mat_Borde_Azul", new Color(0.12f, 0.32f, 0.68f, 1f), 0.1f, 0.50f);
        _matPizarraBlanca = CreateUrpMat("Mat_Pizarra_Blanca", new Color(0.98f, 0.98f, 0.98f, 1f), 0f, 0.85f);
        _matCeramicaBlanca = CreateUrpMat("Mat_Ceramica_Blanca", new Color(0.96f, 0.97f, 0.98f, 1f), 0f, 0.82f);
        _matMesonPiedra = CreateUrpMat("Mat_Meson_Piedra", new Color(0.45f, 0.46f, 0.48f, 1f), 0.05f, 0.65f);
        _matEspejo = CreateUrpMat("Mat_Espejo", new Color(0.82f, 0.88f, 0.92f, 1f), 0.95f, 0.96f);
        _matPcBlanca = CreateUrpMat("Mat_PC_Blanca", new Color(0.94f, 0.95f, 0.96f, 1f), 0.1f, 0.60f);
        _matPantallaOscura = CreateUrpMat("Mat_Pantalla_Oscura", new Color(0.08f, 0.10f, 0.14f, 1f), 0.1f, 0.85f);
        _matTecladoOscuro = CreateUrpMat("Mat_Teclado_Oscuro", new Color(0.16f, 0.17f, 0.19f, 1f), 0.1f, 0.40f);
        _matEscaleraMadera = CreateUrpMat("Mat_Escalera_Madera", new Color(0.56f, 0.34f, 0.16f, 1f), 0f, 0.48f);
    }

    private static Material CreateUrpMat(string name, Color color, float metallic, float smoothness)
    {
        string path = "Assets/Materials/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }
        mat.SetColor("_BaseColor", color);
        mat.SetColor("_Color", color);
        mat.SetFloat("_Metallic", metallic);
        mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateGlassMat(string name, Color color)
    {
        Material mat = CreateUrpMat(name, color, 0f, 0.92f);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Cull", 0f);
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = 3000;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateEmissiveMat(string name, Color baseColor, Color emissionColor)
    {
        Material mat = CreateUrpMat(name, baseColor, 0f, 0.5f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emissionColor);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // ==================== STRUCTURE & SALMON FRAMES ====================
    private static void BuildSalmonStructure(Transform root)
    {
        GameObject frames = CreateEmpty("Marcos_Fachada_Salmon", root);
        float[] beamYs = { 3.85f, 7.85f, 11.85f, 15.85f, 19.85f };
        for (int i = 0; i < beamYs.Length; i++)
        {
            float y = beamYs[i];
            // Full perimeter at Y=3.85, 7.85..20; on P1 (i==1) terrace right is open above Y=4 except slab edge
            CreateCube("Viga_Sur_N" + i, frames.transform, new Vector3(32f, y, -0.15f), new Vector3(64.8f, 0.45f, 0.45f), _matSalmon);
            CreateCube("Viga_Norte_N" + i, frames.transform, new Vector3(32f, y, 20.15f), new Vector3(64.8f, 0.45f, 0.45f), _matSalmon);
            CreateCube("Viga_Oeste_N" + i, frames.transform, new Vector3(-0.15f, y, 10f), new Vector3(0.45f, 0.45f, 20.6f), _matSalmon);
            CreateCube("Viga_Este_N" + i, frames.transform, new Vector3(64.15f, y, 10f), new Vector3(0.45f, 0.45f, 20.6f), _matSalmon);
        }

        // Vertical corner & structural facade columns
        float[] colXs = { -0.15f, 12.5f, 25.5f, 32.0f, 42.0f, 54.0f, 64.15f };
        foreach (float cx in colXs)
        {
            float h = (cx > 42.1f && cx < 64.0f) ? 20f : 20f;
            CreateCube($"Col_Salmon_Sur_{cx:0}", frames.transform, new Vector3(cx, h * 0.5f, -0.15f), new Vector3(0.45f, h, 0.45f), _matSalmon);
            CreateCube($"Col_Salmon_Norte_{cx:0}", frames.transform, new Vector3(cx, h * 0.5f, 20.15f), new Vector3(0.45f, h, 0.45f), _matSalmon);
        }
    }

    // ==================== STAIRS & ELEVATORS (Y = 0..20) ====================
    private static void BuildStairsAndElevators(Transform parent)
    {
        GameObject stairs = CreateEmpty("Escaleras_Principales", parent);
        GameObject elevs = CreateEmpty("Ascensores", parent);

        // Elevators (2 adjacent shafts from Y=0 to Y=20 at X=35.1..38.9, Z=15.0..18.0)
        BuildElevatorShaft(elevs.transform, "Ascensor_1", 36.0f, 16.5f);
        BuildElevatorShaft(elevs.transform, "Ascensor_2", 38.0f, 16.5f);

        // 4 flights of U-stairs from PB (Y=0) to 4th floor (Y=16)
        // Footprint: X = 33.0..39.0, Z = 1.5..8.0
        for (int f = 0; f < 4; f++)
        {
            float yBase = f * FloorHeight;
            GameObject tramoFloor = CreateEmpty($"Escaleras_Piso_{f}_a_{f + 1}", stairs.transform);

            // Tramo 1: X=34.6 (width 2.4 -> 33.4..35.8), 10 steps from Z=8.0 going South to Z=4.70, Y rising 0..2.0
            for (int s = 0; s < 10; s++)
            {
                float stepY = yBase + (s + 0.5f) * 0.20f;
                float stepZ = 8.0f - (s + 0.5f) * 0.33f;
                CreateCube($"T1_Peldano_{s + 1:00}", tramoFloor.transform,
                    new Vector3(34.6f, stepY, stepZ), new Vector3(2.4f, 0.20f, 0.34f), _matGranito);
            }
            // White underside stringers for Tramo 1
            CreateCube("T1_Zanca_Izq", tramoFloor.transform, new Vector3(33.65f, yBase + 0.85f, 6.35f),
                new Vector3(0.22f, 0.26f, 3.85f), _matEstructuraBlanca, new Vector3(31.22f, 0f, 0f));
            CreateCube("T1_Zanca_Der", tramoFloor.transform, new Vector3(35.55f, yBase + 0.85f, 6.35f),
                new Vector3(0.22f, 0.26f, 3.85f), _matEstructuraBlanca, new Vector3(31.22f, 0f, 0f));

            // Descanso Intermedio at Y = yBase + 2.0, X=33.1..38.9, Z=1.6..4.7
            CreateCube("Descanso_Superficie", tramoFloor.transform,
                new Vector3(36.0f, yBase + 1.91f, 3.15f), new Vector3(5.8f, 0.18f, 3.1f), _matGranito);
            CreateCube("Descanso_Base_Blanca", tramoFloor.transform,
                new Vector3(36.0f, yBase + 1.73f, 3.15f), new Vector3(5.8f, 0.18f, 3.1f), _matEstructuraBlanca);

            // Tramo 2: X=37.4 (width 2.4 -> 36.2..38.6), 10 steps from Z=4.70 going North to Z=8.00, Y rising 2.0..4.0
            for (int s = 0; s < 10; s++)
            {
                float stepY = yBase + 2.0f + (s + 0.5f) * 0.20f;
                float stepZ = 4.70f + (s + 0.5f) * 0.33f;
                CreateCube($"T2_Peldano_{s + 1:00}", tramoFloor.transform,
                    new Vector3(37.4f, stepY, stepZ), new Vector3(2.4f, 0.20f, 0.34f), _matGranito);
            }
            // White underside stringers for Tramo 2
            CreateCube("T2_Zanca_Izq", tramoFloor.transform, new Vector3(36.45f, yBase + 2.85f, 6.35f),
                new Vector3(0.22f, 0.26f, 3.85f), _matEstructuraBlanca, new Vector3(-31.22f, 0f, 0f));
            CreateCube("T2_Zanca_Der", tramoFloor.transform, new Vector3(38.35f, yBase + 2.85f, 6.35f),
                new Vector3(0.22f, 0.26f, 3.85f), _matEstructuraBlanca, new Vector3(-31.22f, 0f, 0f));

            // Sloped handrails & vertical metal balusters
            BuildHandrailRun(tramoFloor.transform, "Baranda_T1_Ext", new Vector3(33.42f, yBase + 1.95f, 6.35f), 31.22f, 3.95f, 0.95f, yBase + 0.2f, 8.0f, 4.7f);
            BuildHandrailRun(tramoFloor.transform, "Baranda_T1_Int", new Vector3(35.78f, yBase + 1.95f, 6.35f), 31.22f, 3.95f, 0.95f, yBase + 0.2f, 8.0f, 4.7f);
            BuildHandrailRun(tramoFloor.transform, "Baranda_T2_Int", new Vector3(36.22f, yBase + 3.95f, 6.35f), -31.22f, 3.95f, 0.95f, yBase + 2.2f, 4.7f, 8.0f);
            BuildHandrailRun(tramoFloor.transform, "Baranda_T2_Ext", new Vector3(38.58f, yBase + 3.95f, 6.35f), -31.22f, 3.95f, 0.95f, yBase + 2.2f, 4.7f, 8.0f);

            // Half-landing back guardrail
            CreateCube("Pasamanos_Descanso_Sur", tramoFloor.transform, new Vector3(36.0f, yBase + 2.95f, 1.70f), new Vector3(5.2f, 0.07f, 0.07f), _matPasamanosMadera);
            for (int b = 0; b < 4; b++)
            {
                float bx = 33.6f + b * 1.6f;
                CreateCylinder($"Bal_Desc_{b}", tramoFloor.transform, new Vector3(bx, yBase + 2.47f, 1.70f), new Vector3(0.04f, 0.47f, 0.04f), _matMetalGris);
            }
        }

        // Stairwell perimeter walls (West X=33.0, South Z=1.5, East X=39.0) with windows on South exterior wall
        for (int f = 0; f <= 4; f++)
        {
            float y = f * FloorHeight;
            if (f > 0)
            {
                // Keep landing safety guardrail on Z=8.0 left half (X=33.0..36.0) leaving X=36.0..39.0 open to exit!
                CreateCube($"Guardrail_Desembarco_P{f}", stairs.transform, new Vector3(34.5f, y + 0.95f, 8.0f), new Vector3(2.9f, 0.07f, 0.07f), _matPasamanosMadera);
                CreateCylinder($"Guardrail_PostA_P{f}", stairs.transform, new Vector3(33.15f, y + 0.475f, 8.0f), new Vector3(0.04f, 0.475f, 0.04f), _matMetalGris);
                CreateCylinder($"Guardrail_PostB_P{f}", stairs.transform, new Vector3(35.85f, y + 0.475f, 8.0f), new Vector3(0.04f, 0.475f, 0.04f), _matMetalGris);
            }
            if (f < 5)
            {
                // Enclosing stairwell walls on floors 1..4; on PB keep X=33..39, Z=1.5..8.0 open at Z=8.0
                if (f > 0)
                {
                    CreateCube($"CajaEsc_Oeste_P{f}", stairs.transform, new Vector3(33.0f, y + ClearHeight * 0.5f, 4.75f), new Vector3(WallThick, ClearHeight, 6.5f), _matMuroCrema);
                    CreateCube($"CajaEsc_Este_P{f}", stairs.transform, new Vector3(39.0f, y + ClearHeight * 0.5f, 4.75f), new Vector3(WallThick, ClearHeight, 6.5f), _matMuroCrema);
                    BuildWallWithWindow(stairs.transform, $"CajaEsc_Sur_P{f}", new Vector3(33.0f, y, 0.1f), new Vector3(39.0f, y, 0.1f), ClearHeight, 1.0f, 2.8f, false);
                }
            }
        }
    }

    private static void BuildHandrailRun(Transform parent, string name, Vector3 centerPos, float rotX, float length, float heightOffset, float yStart, float zStart, float zEnd)
    {
        CreateCube(name, parent, centerPos, new Vector3(0.07f, 0.07f, length), _matPasamanosMadera, new Vector3(rotX, 0f, 0f));
        for (int i = 0; i < 4; i++)
        {
            float t = i / 3.0f;
            float z = Mathf.Lerp(zStart, zEnd, t);
            float yBase = yStart + t * 1.80f;
            CreateCylinder($"{name}_Bar_{i}", parent, new Vector3(centerPos.x, yBase + heightOffset * 0.5f, z), new Vector3(0.035f, heightOffset * 0.5f, 0.035f), _matMetalGris);
        }
    }

    private static void BuildElevatorShaft(Transform parent, string name, float cx, float cz)
    {
        GameObject shaft = CreateEmpty(name, parent);
        // Continuous structural shaft walls (X width 1.8, Z depth 3.0 -> Z=15.0..18.0)
        // Left, Right, Back walls full height 20m
        CreateCube("Pared_Izq", shaft.transform, new Vector3(cx - 0.9f, 10f, cz), new Vector3(0.16f, 20f, 3.0f), _matMuroCrema);
        CreateCube("Pared_Der", shaft.transform, new Vector3(cx + 0.9f, 10f, cz), new Vector3(0.16f, 20f, 3.0f), _matMuroCrema);
        CreateCube("Pared_Fondo", shaft.transform, new Vector3(cx, 10f, cz + 1.45f), new Vector3(1.8f, 20f, 0.16f), _matMuroCrema);

        for (int f = 0; f <= 4; f++)
        {
            float y = f * FloorHeight;
            // Solid floor inside shaft at every level + closed metallic elevator doors facing Z=15.0
            CreateCube($"Cabina_Piso_{f}", shaft.transform, new Vector3(cx, y - 0.1f, cz), new Vector3(1.7f, 0.2f, 2.9f), _matPisoBaldosa);
            CreateCube($"Marco_Sup_{f}", shaft.transform, new Vector3(cx, y + 3.05f, cz - 1.45f), new Vector3(1.8f, 1.5f, 0.16f), _matMuroCrema);
            CreateCube($"Puerta_Asc_{f}", shaft.transform, new Vector3(cx, y + 1.15f, cz - 1.45f), new Vector3(1.3f, 2.3f, 0.08f), _matAscensor);
            CreateCube($"Jamba_Izq_{f}", shaft.transform, new Vector3(cx - 0.78f, y + 1.15f, cz - 1.45f), new Vector3(0.24f, 2.3f, 0.16f), _matZocaloGris);
            CreateCube($"Jamba_Der_{f}", shaft.transform, new Vector3(cx + 0.78f, y + 1.15f, cz - 1.45f), new Vector3(0.24f, 2.3f, 0.16f), _matZocaloGris);
        }
    }

    // ==================== PLANTA BAJA (Y = 0) ====================
    private static void BuildPlantaBaja(Transform pb)
    {
        // Continuous floor + front/left exterior evacuation patio
        CreateCube("Piso_Planta_Baja", pb, new Vector3(32f, -0.10f, 10f), new Vector3(64f, 0.20f, 20f), _matPisoBaldosa);
        CreateCube("Patio_Evacuacion_Frontal", pb, new Vector3(32f, -0.12f, -2.5f), new Vector3(70f, 0.20f, 5.0f), _matZocaloGris);
        CreateCube("Patio_Evacuacion_Izquierdo", pb, new Vector3(-2.5f, -0.12f, 10f), new Vector3(5.0f, 0.20f, 20f), _matZocaloGris);

        // Open-front white circular pillars along Z=0.6
        GameObject pilares = CreateEmpty("Pilares_Circulares", pb);
        float[] pillarXs = { 1.5f, 9.5f, 17.5f, 25.5f, 33.0f, 41.5f, 49.5f, 57.5f };
        for (int i = 0; i < pillarXs.Length; i++)
            CreateCylinder($"Pilar_Frontal_{i + 1}", pilares.transform, new Vector3(pillarXs[i], 1.9f, 0.6f), new Vector3(0.55f, 1.9f, 0.55f), _matPilarBlanco);

        // Left open vestibule: 3 parallel vertical wooden benches + 1 circular pillar + corner closed room
        GameObject vest = CreateEmpty("Vestibulo_Izquierdo", pb);
        for (int i = 0; i < 3; i++)
            BuildBench(vest.transform, $"Banca_Vestibulo_{i + 1}", new Vector3(3.0f + i * 2.5f, 0f, 6.0f), true, 4.4f);
        CreateCylinder("Pilar_Vestibulo", pilares.transform, new Vector3(11.0f, 1.9f, 6.5f), new Vector3(0.55f, 1.9f, 0.55f), _matPilarBlanco);

        // Upper-left enclosed room (X=0..7, Z=13..20) with bench & open door
        GameObject esqIzq = CreateEmpty("Ambiente_Esquina_Sup_Izq", vest.transform);
        CreateCube("Muro_Oeste", esqIzq.transform, new Vector3(0.1f, 1.9f, 16.5f), new Vector3(WallThick, ClearHeight, 7.0f), _matMuroCrema);
        CreateCube("Muro_Norte", esqIzq.transform, new Vector3(3.5f, 1.9f, 19.9f), new Vector3(7.0f, ClearHeight, WallThick), _matMuroCrema);
        CreateCube("Muro_Este", esqIzq.transform, new Vector3(7.0f, 1.9f, 16.5f), new Vector3(WallThick, ClearHeight, 7.0f), _matMuroCrema);
        BuildWallWithDoor(esqIzq.transform, "Muro_Sur_Puerta", new Vector3(0f, 0f, 13.0f), new Vector3(7.0f, 0f, 13.0f), ClearHeight, 1.4f, true);
        BuildBench(esqIzq.transform, "Banca_Esquina", new Vector3(3.5f, 0f, 18.2f), false, 3.0f);

        // Central rooms: Sala Maestro (left of stairs) & Cuarto de Llaves (right of stairs)
        GameObject centro = CreateEmpty("Bloque_Central_PB", pb);
        // Sala Maestro: X=26.5..33.0, Z=2.0..8.0 (open door at Z=8.0 facing lobby)
        CreateCube("SalaMaestro_Oeste", centro.transform, new Vector3(26.5f, 1.9f, 5.0f), new Vector3(WallThick, ClearHeight, 6.0f), _matMuroCrema);
        CreateCube("SalaMaestro_Este", centro.transform, new Vector3(33.0f, 1.9f, 5.0f), new Vector3(WallThick, ClearHeight, 6.0f), _matMuroCrema);
        BuildWallWithWindow(centro.transform, "SalaMaestro_Sur", new Vector3(26.5f, 0f, 2.0f), new Vector3(33.0f, 0f, 2.0f), ClearHeight, 1.0f, 2.8f, false);
        BuildWallWithDoor(centro.transform, "SalaMaestro_Norte", new Vector3(26.5f, 0f, 8.0f), new Vector3(33.0f, 0f, 8.0f), ClearHeight, 1.4f, true);

        // Cuarto de Llaves: X=39.0..42.0, Z=2.0..8.0 (open door at Z=8.0)
        CreateCube("CuartoLlaves_Oeste", centro.transform, new Vector3(39.0f, 1.9f, 5.0f), new Vector3(WallThick, ClearHeight, 6.0f), _matMuroCrema);
        CreateCube("CuartoLlaves_Este", centro.transform, new Vector3(42.0f, 1.9f, 5.0f), new Vector3(WallThick, ClearHeight, 6.0f), _matMuroCrema);
        CreateCube("CuartoLlaves_Sur", centro.transform, new Vector3(40.5f, 1.9f, 2.0f), new Vector3(3.0f, ClearHeight, WallThick), _matMuroCrema);
        BuildWallWithDoor(centro.transform, "CuartoLlaves_Norte", new Vector3(39.0f, 0f, 8.0f), new Vector3(42.0f, 0f, 8.0f), ClearHeight, 1.2f, true);

        // Right Zone Offices & Services (X=42..64)
        GameObject der = CreateEmpty("Zona_Derecha_Oficinas", pb);
        // North Row (Z=12.0..20.0): CI_Sistemas (42..47.5), Biblioteca (47.5..53.5), CI_Info (53.5..58.0)
        BuildPBOffice(der.transform, "CI_Sistemas", 42.0f, 47.5f, 12.0f, 19.9f, true, true);
        BuildPBOffice(der.transform, "Biblioteca", 47.5f, 53.5f, 12.0f, 19.9f, true, true);
        BuildPBOffice(der.transform, "CI_Info", 53.5f, 58.0f, 12.0f, 19.9f, true, true);

        // South Row (Z=3.5..8.0): Ambiente_Contiguo (42..47.5), CI_Redes (47.5..53.0), Quiosco (53.0..58.0)
        BuildPBOffice(der.transform, "Ambiente_Contiguo_Sistemas", 42.0f, 47.5f, 3.5f, 8.0f, false, false);
        BuildPBOffice(der.transform, "CI_Redes", 47.5f, 53.0f, 3.5f, 8.0f, false, false);
        BuildPBOffice(der.transform, "Quiosco", 53.0f, 58.0f, 3.5f, 8.0f, false, false);
        CreateCube("Quiosco_Mostrador", der.transform, new Vector3(55.5f, 0.55f, 4.6f), new Vector3(2.2f, 1.1f, 0.6f), _matBancaMadera);

        // Sliding double glass door across interior corridor (X=58.0, Z=8.0..12.0) -> Open Hall -> Baño PB (X=60.0..64.0)
        BuildSlidingGlassDoor(der.transform, "Puerta_Corrediza_PB_Derecha", 58.0f, 0f, 8.0f, 12.0f, false);
        GameObject banoPB = CreateEmpty("Bano_Planta_Baja", der.transform);
        CreateCube("Muro_Norte", banoPB.transform, new Vector3(62.0f, 1.9f, 15.0f), new Vector3(4.0f, ClearHeight, WallThick), _matMuroCrema);
        CreateCube("Muro_Sur", banoPB.transform, new Vector3(62.0f, 1.9f, 5.0f), new Vector3(4.0f, ClearHeight, WallThick), _matMuroCrema);
        CreateCube("Muro_Este", banoPB.transform, new Vector3(63.9f, 1.9f, 10.0f), new Vector3(WallThick, ClearHeight, 10.0f), _matMuroCrema);
        BuildWallWithDoor(banoPB.transform, "Muro_Oeste", new Vector3(60.0f, 0f, 5.0f), new Vector3(60.0f, 0f, 15.0f), ClearHeight, 1.4f, true);

        // PB Lighting
        CreatePointLight("Luz_PB_Vestibulo", pb, new Vector3(14f, 3.4f, 9f), 2.4f, 22f);
        CreatePointLight("Luz_PB_Centro", pb, new Vector3(36f, 3.4f, 10f), 2.4f, 20f);
        CreatePointLight("Luz_PB_Derecha", pb, new Vector3(50f, 3.4f, 10f), 2.4f, 20f);
    }

    private static void BuildPBOffice(Transform parent, string name, float x0, float x1, float z0, float z1, bool northRow, bool backWindows)
    {
        GameObject room = CreateEmpty(name, parent);
        float zMid = (z0 + z1) * 0.5f;
        float depth = z1 - z0;
        CreateCube("Muro_Oeste", room.transform, new Vector3(x0, 1.9f, zMid), new Vector3(WallThick, ClearHeight, depth), _matMuroCrema);
        CreateCube("Muro_Este", room.transform, new Vector3(x1, 1.9f, zMid), new Vector3(WallThick, ClearHeight, depth), _matMuroCrema);
        if (northRow)
        {
            if (backWindows)
                BuildWallWithWindow(room.transform, "Muro_Norte_Ventana", new Vector3(x0, 0f, z1), new Vector3(x1, 0f, z1), ClearHeight, 1.0f, 2.8f, false);
            else
                CreateCube("Muro_Norte", room.transform, new Vector3((x0 + x1) * 0.5f, 1.9f, z1), new Vector3(x1 - x0, ClearHeight, WallThick), _matMuroCrema);
            BuildWallWithDoor(room.transform, "Muro_Sur_Puerta", new Vector3(x0, 0f, z0), new Vector3(x1, 0f, z0), ClearHeight, 1.4f, true);
        }
        else
        {
            CreateCube("Muro_Norte", room.transform, new Vector3((x0 + x1) * 0.5f, 1.9f, z1), new Vector3(x1 - x0, ClearHeight, WallThick), _matMuroCrema);
            BuildWallWithDoor(room.transform, "Muro_Sur_Puerta", new Vector3(x0, 0f, z0), new Vector3(x1, 0f, z0), ClearHeight, 1.4f, true);
        }
    }

    // ==================== UPPER FLOORS (Y = 4, 8, 12, 16) ====================
    private static void BuildUpperFloor(Transform floorRoot, int floorNum, float yBase,
        bool hasDeansArea, bool has8thAula, bool isComputerLabs, bool isAuditorium)
    {
        // Floor slab with cutouts: main stairwell always (X=33..39, Z=1.5..8.0); on 3rd floor also Dean's wooden stairs (X=51..54, Z=5..10.5)
        List<Rect> cutouts = new List<Rect> { new Rect(33.0f, 1.5f, 6.0f, 6.5f) };
        if (floorNum == 3)
            cutouts.Add(new Rect(51.0f, 5.0f, 3.0f, 5.5f));
        BuildSlabWithCutouts(floorRoot, $"Piso_Nivel_{floorNum}", yBase, SlabThickness, _matPisoBaldosa, cutouts);

        // Central lobby flanking glass-door rooms (Z=12.5..20.0, X=32..35 and X=39..42)
        GameObject lobby = CreateEmpty("Desembarco_Y_Salas_Vidrio", floorRoot);
        BuildGlassDoorRoom(lobby.transform, "Habitacion_Vidrio_Izq", 32.0f, 35.0f, 12.5f, 19.9f, yBase);
        BuildGlassDoorRoom(lobby.transform, "Habitacion_Vidrio_Der", 39.0f, 42.0f, 12.5f, 19.9f, yBase);

        // Main corridor LED lights (X=6..32, Z=10.0)
        GameObject leds = CreateEmpty("Iluminacion_Pasillo", floorRoot);
        for (float lx = 8f; lx <= 40f; lx += 6.5f)
        {
            GameObject led = CreateCube($"Tubo_LED_{lx:0}", leds.transform, new Vector3(lx, yBase + ClearHeight - 0.04f, 10.0f),
                new Vector3(2.4f, 0.06f, 0.16f), _matLedBlanco);
            DisableCollider(led);
        }
        CreatePointLight($"Luz_Pasillo_Oeste_P{floorNum}", leds.transform, new Vector3(14f, yBase + 3.4f, 10f), 2.5f, 22f);
        CreatePointLight($"Luz_Pasillo_Este_P{floorNum}", leds.transform, new Vector3(36f, yBase + 3.4f, 10f), 2.5f, 20f);

        // Left Wing: 7 or 8 Aulas/Labs + Bathrooms
        GameObject alaAulas = CreateEmpty(isComputerLabs ? "Ala_Laboratorios" : "Ala_Aulas", floorRoot);
        // South Side (Left when walking West from stairs): Aula 1, 2, 3 (X=25.5..32, 19..25.5, 12.5..19)
        BuildInstructionalRoom(alaAulas.transform, isComputerLabs ? "Lab_1" : "Aula_1", 25.5f, 32.0f, 0.1f, 8.0f, yBase, true, isComputerLabs);
        BuildInstructionalRoom(alaAulas.transform, isComputerLabs ? "Lab_2" : "Aula_2", 19.0f, 25.5f, 0.1f, 8.0f, yBase, true, isComputerLabs);
        BuildInstructionalRoom(alaAulas.transform, isComputerLabs ? "Lab_3" : "Aula_3", 12.5f, 19.0f, 0.1f, 8.0f, yBase, true, isComputerLabs);

        if (has8thAula)
        {
            BuildInstructionalRoom(alaAulas.transform, isComputerLabs ? "Lab_8" : "Aula_8", 6.0f, 12.5f, 0.1f, 8.0f, yBase, true, isComputerLabs);
        }
        else
        {
            // Open area at far-left South (X=6.0..12.5, Z=0.1..8.0): 3 horizontal wooden benches + 2 rows of 3 tables
            BuildOpenStudyArea(alaAulas.transform, yBase);
        }

        // North Side (Right when walking West from stairs): Aula 4, 5, 6, 7
        BuildInstructionalRoom(alaAulas.transform, isComputerLabs ? "Lab_4" : "Aula_4", 25.5f, 32.0f, 12.0f, 19.9f, yBase, false, isComputerLabs);
        BuildInstructionalRoom(alaAulas.transform, isComputerLabs ? "Lab_5" : "Aula_5", 19.0f, 25.5f, 12.0f, 19.9f, yBase, false, isComputerLabs);
        BuildInstructionalRoom(alaAulas.transform, isComputerLabs ? "Lab_6" : "Aula_6", 12.5f, 19.0f, 12.0f, 19.9f, yBase, false, isComputerLabs);
        BuildInstructionalRoom(alaAulas.transform, isComputerLabs ? "Lab_7" : "Aula_7", 6.0f, 12.5f, 12.0f, 19.9f, yBase, false, isComputerLabs);

        // Bathrooms at far West (X=0..6.0)
        BuildBathrooms(floorRoot, yBase);

        // Right Wing (X=42..64): Terraza (P1), Decanos (P2 & P3), Auditorio (P4)
        if (!hasDeansArea && !isAuditorium)
            BuildTerraza(floorRoot, yBase);
        else if (hasDeansArea)
            BuildDeansArea(floorRoot, yBase, floorNum == 2);
        else if (isAuditorium)
            BuildAuditorium(floorRoot, yBase);
    }

    private static void BuildGlassDoorRoom(Transform parent, string name, float x0, float x1, float z0, float z1, float yBase)
    {
        GameObject room = CreateEmpty(name, parent);
        float zMid = (z0 + z1) * 0.5f;
        float depth = z1 - z0;
        CreateCube("Muro_Oeste", room.transform, new Vector3(x0, yBase + ClearHeight * 0.5f, zMid), new Vector3(WallThick, ClearHeight, depth), _matMuroCrema);
        CreateCube("Muro_Este", room.transform, new Vector3(x1, yBase + ClearHeight * 0.5f, zMid), new Vector3(WallThick, ClearHeight, depth), _matMuroCrema);
        BuildWallWithWindow(room.transform, "Muro_Norte", new Vector3(x0, yBase, z1), new Vector3(x1, yBase, z1), ClearHeight, 1.0f, 2.8f, false);

        // Front wall (Z=12.5) with glass panel + inward-opening glass door!
        float xMid = (x0 + x1) * 0.5f;
        CreateCube("Frente_Izq_Aluminio", room.transform, new Vector3(x0 + 0.45f, yBase + 1.2f, z0), new Vector3(0.9f, 2.4f, 0.08f), _matVidrio);
        CreateCube("Frente_Der_Aluminio", room.transform, new Vector3(x1 - 0.45f, yBase + 1.2f, z0), new Vector3(0.9f, 2.4f, 0.08f), _matVidrio);
        CreateCube("Frente_Superior", room.transform, new Vector3(xMid, yBase + 3.1f, z0), new Vector3(x1 - x0, 1.4f, 0.14f), _matMuroCrema);
        // Glass door pushed inward (+Z)
        GameObject glassDoor = CreateCube("Puerta_Vidrio_Abierta_Adentro", room.transform,
            new Vector3(xMid - 0.25f, yBase + 1.15f, z0 + 0.55f), new Vector3(1.1f, 2.3f, 0.05f), _matVidrio, new Vector3(0f, -75f, 0f));
        CreateCube("Marco_Puerta_Vidrio", glassDoor.transform, Vector3.zero, new Vector3(1.05f, 1.02f, 1.4f), _matAluminio);
        DisableCollider(glassDoor);
    }

    private static void BuildOpenStudyArea(Transform parent, float yBase)
    {
        GameObject area = CreateEmpty("Area_Abierta_Bancas_Mesas", parent);
        // Exterior South wall with windows + dark blue curtains
        BuildWallWithWindow(area.transform, "Muro_Sur_Ventana", new Vector3(6.0f, yBase, 0.1f), new Vector3(12.5f, yBase, 0.1f), ClearHeight, 1.0f, 2.8f, true);
        // 3 horizontal wooden benches (along X)
        for (int i = 0; i < 3; i++)
            BuildBench(area.transform, $"Banca_Horizontal_{i + 1}", new Vector3(9.25f, yBase, 1.6f + i * 1.1f), false, 2.6f);
        // 2 rows of 3 tables each
        for (int r = 0; r < 2; r++)
        {
            for (int c = 0; c < 3; c++)
            {
                BuildSimpleTable(area.transform, $"Mesa_Estudio_F{r + 1}_{c + 1}",
                    new Vector3(7.1f + c * 2.1f, yBase, 5.1f + r * 1.6f), 1.4f, 0.75f);
            }
        }
    }

    // ==================== CLASSROOMS & COMPUTER LABS ====================
    private static void BuildInstructionalRoom(Transform parent, string name, float x0, float x1, float z0, float z1,
        float yBase, bool isSouthSide, bool isLab)
    {
        GameObject room = CreateEmpty(name, parent);
        float xMid = (x0 + x1) * 0.5f;
        float zMid = (z0 + z1) * 0.5f;
        float width = x1 - x0;
        float depth = z1 - z0;

        // Side walls (West X=x0, East X=x1)
        CreateCube("Muro_Oeste", room.transform, new Vector3(x0, yBase + ClearHeight * 0.5f, zMid), new Vector3(WallThick, ClearHeight, depth), _matMuroCrema);
        CreateCube("Muro_Este", room.transform, new Vector3(x1, yBase + ClearHeight * 0.5f, zMid), new Vector3(WallThick, ClearHeight, depth), _matMuroCrema);

        // Exterior window wall & corridor door wall
        float zExt = isSouthSide ? z0 : z1;
        float zCor = isSouthSide ? z1 : z0;
        BuildWallWithWindow(room.transform, "Muro_Exterior_Ventana", new Vector3(x0, yBase, zExt), new Vector3(x1, yBase, zExt), ClearHeight, 1.0f, 2.8f, true);
        BuildWallWithDoor(room.transform, "Muro_Pasillo_Puerta", new Vector3(x0, yBase, zCor), new Vector3(x1, yBase, zCor), ClearHeight, 1.4f, !isSouthSide);

        // Front whiteboard on West interior wall (X = x0 + 0.14), students face West (-X)
        GameObject board = CreateCube("Pizarra_Blanca_Frontal", room.transform, new Vector3(x0 + 0.14f, yBase + 1.65f, zMid),
            new Vector3(0.06f, 1.3f, 3.2f), _matPizarraBlanca);
        DisableCollider(board);

        // 2 Speakers flanking the whiteboard
        GameObject spk1 = CreateCube("Parlante_1", room.transform, new Vector3(x0 + 0.22f, yBase + 2.4f, zMid - 2.0f), new Vector3(0.22f, 0.35f, 0.22f), _matTecladoOscuro);
        GameObject spk2 = CreateCube("Parlante_2", room.transform, new Vector3(x0 + 0.22f, yBase + 2.4f, zMid + 2.0f), new Vector3(0.22f, 0.35f, 0.22f), _matTecladoOscuro);
        DisableCollider(spk1);
        DisableCollider(spk2);

        // Ceiling Projector & Ceiling Fan
        GameObject proj = CreateCube("Proyector", room.transform, new Vector3(xMid, yBase + ClearHeight - 0.35f, zMid), new Vector3(0.45f, 0.18f, 0.35f), _matEstructuraBlanca);
        DisableCollider(proj);
        BuildCeilingFan(room.transform, new Vector3(xMid + 0.8f, yBase + ClearHeight - 0.15f, zMid));

        // 3 columns x 3 rows of desks (2 students per desk -> facing West -X toward whiteboard)
        GameObject mobiliario = CreateEmpty("Mobiliario", room.transform);
        for (int col = 0; col < 3; col++)
        {
            float dx = x0 + 2.1f + col * 1.65f;
            for (int row = 0; row < 2; row++)
            {
                float dz = zMid - 1.65f + row * 3.30f;
                if (isLab)
                    BuildLabWorkstation(mobiliario.transform, $"Puesto_Lab_{col}_{row}", dx, yBase, dz);
                else
                    BuildClassroomDesk(mobiliario.transform, $"Pupitre_{col}_{row}", dx, yBase, dz);
            }
        }
    }

    private static void BuildClassroomDesk(Transform parent, string name, float x, float yBase, float z)
    {
        GameObject g = CreateEmpty(name, parent);
        // Light rectangular top (0.65m deep along X, 1.8m wide along Z)
        CreateCube("Tablero", g.transform, new Vector3(x, yBase + 0.74f, z), new Vector3(0.65f, 0.05f, 1.8f), _matMesaClara);
        CreateCube("Pata_1", g.transform, new Vector3(x - 0.25f, yBase + 0.36f, z - 0.8f), new Vector3(0.05f, 0.72f, 0.05f), _matMetalGris);
        CreateCube("Pata_2", g.transform, new Vector3(x - 0.25f, yBase + 0.36f, z + 0.8f), new Vector3(0.05f, 0.72f, 0.05f), _matMetalGris);
        CreateCube("Pata_3", g.transform, new Vector3(x + 0.25f, yBase + 0.36f, z - 0.8f), new Vector3(0.05f, 0.72f, 0.05f), _matMetalGris);
        CreateCube("Pata_4", g.transform, new Vector3(x + 0.25f, yBase + 0.36f, z + 0.8f), new Vector3(0.05f, 0.72f, 0.05f), _matMetalGris);
        // 2 blue chairs facing -X
        BuildBlueChair(g.transform, "Silla_1", new Vector3(x + 0.55f, yBase, z - 0.45f), -90f);
        BuildBlueChair(g.transform, "Silla_2", new Vector3(x + 0.55f, yBase, z + 0.45f), -90f);
    }

    private static void BuildLabWorkstation(Transform parent, string name, float x, float yBase, float z)
    {
        GameObject g = CreateEmpty(name, parent);
        // Desk with blue edges
        CreateCube("Tablero_Lab", g.transform, new Vector3(x, yBase + 0.74f, z), new Vector3(0.75f, 0.05f, 1.9f), _matMesaClara);
        CreateCube("Borde_Azul_Izq", g.transform, new Vector3(x - 0.39f, yBase + 0.74f, z), new Vector3(0.04f, 0.07f, 1.94f), _matBordeAzul);
        CreateCube("Borde_Azul_Der", g.transform, new Vector3(x + 0.39f, yBase + 0.74f, z), new Vector3(0.04f, 0.07f, 1.94f), _matBordeAzul);
        CreateCube("Soporte_1", g.transform, new Vector3(x, yBase + 0.36f, z - 0.85f), new Vector3(0.65f, 0.72f, 0.06f), _matMetalGris);
        CreateCube("Soporte_2", g.transform, new Vector3(x, yBase + 0.36f, z + 0.85f), new Vector3(0.65f, 0.72f, 0.06f), _matMetalGris);

        // 2 All-in-one white PCs + keyboards + blue chairs
        for (int s = 0; s < 2; s++)
        {
            float sz = z + (s == 0 ? -0.45f : 0.45f);
            GameObject pc = CreateCube($"PC_TodoEnUno_{s + 1}", g.transform, new Vector3(x - 0.14f, yBase + 0.98f, sz), new Vector3(0.05f, 0.36f, 0.56f), _matPcBlanca);
            GameObject scr = CreateCube($"Pantalla_{s + 1}", g.transform, new Vector3(x - 0.11f, yBase + 0.98f, sz), new Vector3(0.02f, 0.30f, 0.50f), _matPantallaOscura);
            GameObject stand = CreateCube($"Base_PC_{s + 1}", g.transform, new Vector3(x - 0.16f, yBase + 0.79f, sz), new Vector3(0.14f, 0.06f, 0.18f), _matPcBlanca);
            GameObject kb = CreateCube($"Teclado_{s + 1}", g.transform, new Vector3(x + 0.12f, yBase + 0.775f, sz - 0.05f), new Vector3(0.14f, 0.02f, 0.36f), _matTecladoOscuro);
            GameObject mouse = CreateCube($"Mouse_{s + 1}", g.transform, new Vector3(x + 0.12f, yBase + 0.775f, sz + 0.22f), new Vector3(0.09f, 0.02f, 0.06f), _matTecladoOscuro);
            DisableCollider(pc); DisableCollider(scr); DisableCollider(stand); DisableCollider(kb); DisableCollider(mouse);
            BuildBlueChair(g.transform, $"Silla_Lab_{s + 1}", new Vector3(x + 0.58f, yBase, sz), -90f);
        }
    }

    private static void BuildBlueChair(Transform parent, string name, Vector3 pos, float rotY)
    {
        GameObject chair = CreateEmpty(name, parent);
        chair.transform.position = pos;
        chair.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        CreateCube("Asiento", chair.transform, pos + new Vector3(0f, 0.44f, 0f), new Vector3(0.42f, 0.05f, 0.42f), _matSillaAzul);
        Vector3 backOffset = Quaternion.Euler(0f, rotY, 0f) * new Vector3(0f, 0.68f, -0.19f);
        CreateCube("Respaldo", chair.transform, pos + backOffset, new Vector3(0.42f, 0.42f, 0.05f), _matSillaAzul, new Vector3(0f, rotY, 0f));
        GameObject baseCol = CreateCylinder("Base", chair.transform, pos + new Vector3(0f, 0.22f, 0f), new Vector3(0.06f, 0.22f, 0.06f), _matMetalGris);
        DisableCollider(baseCol);
    }

    private static void BuildCeilingFan(Transform parent, Vector3 pos)
    {
        GameObject fan = CreateEmpty("Ventilador_Techo", parent);
        DisableCollider(CreateCylinder("Eje", fan.transform, pos, new Vector3(0.14f, 0.14f, 0.14f), _matEstructuraBlanca));
        for (int i = 0; i < 3; i++)
        {
            GameObject blade = CreateCube($"Aspa_{i + 1}", fan.transform, pos + new Vector3(0f, -0.05f, 0f),
                new Vector3(1.1f, 0.02f, 0.14f), _matEstructuraBlanca, new Vector3(0f, i * 120f, 0f));
            DisableCollider(blade);
        }
    }

    // ==================== BATHROOMS (M, F, ACCESSIBLE + WINDOW SPACE) ====================
    private static void BuildBathrooms(Transform floorRoot, float yBase)
    {
        GameObject banos = CreateEmpty("Banos_Fondo", floorRoot);

        // 1) Baño Masculino (X=0..6.0, Z=0.1..8.0)
        GameObject bm = CreateEmpty("Bano_Masculino", banos.transform);
        CreateCube("Muro_Oeste", bm.transform, new Vector3(0.1f, yBase + ClearHeight * 0.5f, 4.05f), new Vector3(WallThick, ClearHeight, 7.9f), _matMuroCrema);
        CreateCube("Muro_Este", bm.transform, new Vector3(6.0f, yBase + ClearHeight * 0.5f, 4.05f), new Vector3(WallThick, ClearHeight, 7.9f), _matMuroCrema);
        BuildWallWithWindow(bm.transform, "Muro_Fondo_Ventana", new Vector3(0f, yBase, 0.1f), new Vector3(6.0f, yBase, 0.1f), ClearHeight, 1.5f, 2.8f, false);
        BuildWallWithDoor(bm.transform, "Muro_Entrada", new Vector3(3.8f, yBase, 8.0f), new Vector3(6.0f, yBase, 8.0f), ClearHeight, 1.2f, false);
        // 4 Cubicles along West wall (X=0.2..2.0, Z=1.5..7.5)
        for (int c = 0; c < 4; c++)
            BuildToiletCubicle(bm.transform, $"Cubiculo_M_{c + 1}", 0.25f, 1.9f, yBase, 1.6f + c * 1.5f, true);
        // 3 Urinals & 3 Sinks on stone counter + large mirror along East wall (X=5.3..5.9)
        for (int u = 0; u < 3; u++)
            BuildUrinal(bm.transform, $"Urinario_{u + 1}", new Vector3(5.65f, yBase, 1.6f + u * 1.15f));
        BuildSinkCounter(bm.transform, "Meson_Lavamanos_M", 5.5f, yBase, 6.2f, 2.8f, 3);

        // 2) Baño Femenino (X=0..6.0, Z=12.0..19.9)
        GameObject bf = CreateEmpty("Bano_Femenino", banos.transform);
        CreateCube("Muro_Oeste", bf.transform, new Vector3(0.1f, yBase + ClearHeight * 0.5f, 15.95f), new Vector3(WallThick, ClearHeight, 7.9f), _matMuroCrema);
        CreateCube("Muro_Este", bf.transform, new Vector3(6.0f, yBase + ClearHeight * 0.5f, 15.95f), new Vector3(WallThick, ClearHeight, 7.9f), _matMuroCrema);
        BuildWallWithWindow(bf.transform, "Muro_Fondo_Ventana", new Vector3(0f, yBase, 19.9f), new Vector3(6.0f, yBase, 19.9f), ClearHeight, 1.5f, 2.8f, false);
        BuildWallWithDoor(bf.transform, "Muro_Entrada", new Vector3(3.8f, yBase, 12.0f), new Vector3(6.0f, yBase, 12.0f), ClearHeight, 1.2f, true);
        // 4 Cubicles along West wall (X=0.25..1.9, Z=12.6..18.6)
        for (int c = 0; c < 4; c++)
            BuildToiletCubicle(bf.transform, $"Cubiculo_F_{c + 1}", 0.25f, 1.9f, yBase, 12.8f + c * 1.5f, true);
        // Side-to-side stone counter with 4 sinks + mirrors along East wall
        BuildSinkCounter(bf.transform, "Meson_Lavamanos_F", 5.5f, yBase, 15.8f, 5.6f, 4);

        // 3) Baño Discapacitados (X=0..3.8, Z=8.0..10.2) + Small Space with Outer Window (X=0..4.5, Z=10.2..12.0)
        GameObject bd = CreateEmpty("Bano_Discapacitados", banos.transform);
        CreateCube("Muro_Oeste", bd.transform, new Vector3(0.1f, yBase + ClearHeight * 0.5f, 9.1f), new Vector3(WallThick, ClearHeight, 2.2f), _matMuroCrema);
        CreateCube("Muro_Norte", bd.transform, new Vector3(1.9f, yBase + ClearHeight * 0.5f, 10.2f), new Vector3(3.8f, ClearHeight, WallThick), _matMuroCrema);
        CreateCube("Muro_Sur", bd.transform, new Vector3(1.9f, yBase + ClearHeight * 0.5f, 8.0f), new Vector3(3.8f, ClearHeight, WallThick), _matMuroCrema);
        BuildWallWithDoor(bd.transform, "Muro_Entrada", new Vector3(3.8f, yBase, 8.0f), new Vector3(3.8f, yBase, 10.2f), ClearHeight, 1.2f, false);
        BuildToiletFixture(bd.transform, "Sanitario_Discapacitados", new Vector3(0.8f, yBase, 9.1f), 90f);

        GameObject espVent = CreateEmpty("Espacio_Ventana_Fondo", banos.transform);
        BuildWallWithWindow(espVent.transform, "Muro_Oeste_Ventana", new Vector3(0.1f, yBase, 10.2f), new Vector3(0.1f, yBase, 12.0f), ClearHeight, 1.1f, 2.7f, false);
    }

    private static void BuildToiletCubicle(Transform parent, string name, float xMin, float xMax, float yBase, float zCenter, bool openRight)
    {
        GameObject cub = CreateEmpty(name, parent);
        float w = xMax - xMin;
        CreateCube("Divisor_Norte", cub.transform, new Vector3((xMin + xMax) * 0.5f, yBase + 1.05f, zCenter + 0.72f), new Vector3(w, 2.0f, 0.05f), _matZocaloGris);
        CreateCube("Divisor_Sur", cub.transform, new Vector3((xMin + xMax) * 0.5f, yBase + 1.05f, zCenter - 0.72f), new Vector3(w, 2.0f, 0.05f), _matZocaloGris);
        GameObject door = CreateCube("Puerta_Cubiculo", cub.transform, new Vector3(xMax + 0.35f, yBase + 1.05f, zCenter - 0.35f),
            new Vector3(0.05f, 1.9f, 0.9f), _matPuertaMadera, new Vector3(0f, 65f, 0f));
        DisableCollider(door);
        BuildToiletFixture(cub.transform, "Inodoro", new Vector3(xMin + 0.45f, yBase, zCenter), 90f);
    }

    private static void BuildToiletFixture(Transform parent, string name, Vector3 pos, float rotY)
    {
        GameObject t = CreateEmpty(name, parent);
        CreateCube("Tanque", t.transform, pos + new Vector3(-0.18f, 0.65f, 0f), new Vector3(0.20f, 0.42f, 0.42f), _matCeramicaBlanca);
        CreateCylinder("Taza", t.transform, pos + new Vector3(0.08f, 0.22f, 0f), new Vector3(0.22f, 0.22f, 0.25f), _matCeramicaBlanca);
    }

    private static void BuildUrinal(Transform parent, string name, Vector3 pos)
    {
        GameObject u = CreateEmpty(name, parent);
        CreateCube("Cuerpo_Urinario", u.transform, pos + new Vector3(0f, 0.85f, 0f), new Vector3(0.28f, 0.55f, 0.36f), _matCeramicaBlanca);
    }

    private static void BuildSinkCounter(Transform parent, string name, float x, float yBase, float zCenter, float lengthZ, int sinkCount)
    {
        GameObject sc = CreateEmpty(name, parent);
        CreateCube("Meson_Piedra", sc.transform, new Vector3(x, yBase + 0.82f, zCenter), new Vector3(0.65f, 0.10f, lengthZ), _matMesonPiedra);
        GameObject mirror = CreateCube("Espejo", sc.transform, new Vector3(x + 0.34f, yBase + 1.55f, zCenter), new Vector3(0.03f, 0.95f, lengthZ - 0.2f), _matEspejo);
        DisableCollider(mirror);
        float zStart = zCenter - lengthZ * 0.5f + lengthZ / (sinkCount * 2f);
        float step = lengthZ / sinkCount;
        for (int i = 0; i < sinkCount; i++)
        {
            float sz = zStart + i * step;
            CreateCylinder($"Lavamanos_{i + 1}", sc.transform, new Vector3(x, yBase + 0.88f, sz), new Vector3(0.22f, 0.06f, 0.22f), _matCeramicaBlanca);
            DisableCollider(CreateCube($"Grifo_{i + 1}", sc.transform, new Vector3(x + 0.22f, yBase + 0.98f, sz), new Vector3(0.10f, 0.14f, 0.04f), _matMetalGris));
        }
    }

    // ==================== RIGHT WING: TERRAZA, DECANOS, AUDITORIO ====================
    private static void BuildTerraza(Transform floorRoot, float yBase)
    {
        GameObject ter = CreateEmpty("Terraza_1er_Piso", floorRoot);
        BuildSlidingGlassDoor(ter.transform, "Puerta_Corrediza_Terraza", 42.0f, yBase, 8.0f, 12.0f, true);
        CreateCube("Muro_Oeste_Sur", ter.transform, new Vector3(42.0f, yBase + ClearHeight * 0.5f, 4.0f), new Vector3(WallThick, ClearHeight, 8.0f), _matMuroCrema);
        CreateCube("Muro_Oeste_Norte", ter.transform, new Vector3(42.0f, yBase + ClearHeight * 0.5f, 16.0f), new Vector3(WallThick, ClearHeight, 8.0f), _matMuroCrema);

        // Perimeter horizontal railing on X=63.88, Z=0.12, Z=19.88
        for (int b = 0; b < 3; b++)
        {
            float ry = yBase + 0.35f + b * 0.35f;
            CreateCube($"Baranda_Este_{b + 1}", ter.transform, new Vector3(63.88f, ry, 10f), new Vector3(0.06f, 0.08f, 19.8f), _matBarandaNaranja);
            CreateCube($"Baranda_Sur_{b + 1}", ter.transform, new Vector3(53.0f, ry, 0.12f), new Vector3(21.8f, 0.08f, 0.06f), _matBarandaNaranja);
            CreateCube($"Baranda_Norte_{b + 1}", ter.transform, new Vector3(53.0f, ry, 19.88f), new Vector3(21.8f, 0.08f, 0.06f), _matBarandaNaranja);
        }
        // Terrace benches
        for (int i = 0; i < 3; i++)
            BuildBench(ter.transform, $"Banca_Terraza_Norte_{i + 1}", new Vector3(47.0f + i * 5.0f, yBase, 18.2f), false, 2.8f);
        BuildBench(ter.transform, "Banca_Terraza_Sur_1", new Vector3(48.0f, yBase, 1.8f), false, 2.8f);
        BuildBench(ter.transform, "Banca_Terraza_Sur_2", new Vector3(56.0f, yBase, 1.8f), false, 2.8f);
    }

    private static void BuildDeansArea(Transform floorRoot, float yBase, bool buildWoodenStairsUp)
    {
        GameObject dec = CreateEmpty("Area_De_Decanos", floorRoot);
        BuildSlidingGlassDoor(dec.transform, "Puerta_Corrediza_Decanos", 42.0f, yBase, 8.0f, 12.0f, true);
        CreateCube("Muro_Oeste_Sur", dec.transform, new Vector3(42.0f, yBase + ClearHeight * 0.5f, 4.0f), new Vector3(WallThick, ClearHeight, 8.0f), _matMuroCrema);
        CreateCube("Muro_Oeste_Norte", dec.transform, new Vector3(42.0f, yBase + ClearHeight * 0.5f, 16.0f), new Vector3(WallThick, ClearHeight, 8.0f), _matMuroCrema);
        BuildWallWithWindow(dec.transform, "Muro_Sur_Ext", new Vector3(42f, yBase, 0.1f), new Vector3(64f, yBase, 0.1f), ClearHeight, 1.0f, 2.8f, true);
        BuildWallWithWindow(dec.transform, "Muro_Norte_Ext", new Vector3(42f, yBase, 19.9f), new Vector3(64f, yBase, 19.9f), ClearHeight, 1.0f, 2.8f, true);
        BuildWallWithWindow(dec.transform, "Muro_Este_Ext", new Vector3(63.9f, yBase, 0.1f), new Vector3(63.9f, yBase, 19.9f), ClearHeight, 1.0f, 2.8f, false);

        // 3 smaller rooms: 2 along North side (X=44..51 and X=51..58, Z=13..19.9) and 1 at East front (X=58..63.9, Z=4..16)
        BuildSubRoom(dec.transform, "Oficina_Decano_1", 44.0f, 51.0f, 13.0f, 19.9f, yBase, false);
        BuildSubRoom(dec.transform, "Oficina_Decano_2", 51.0f, 58.0f, 13.0f, 19.9f, yBase, false);
        BuildSubRoom(dec.transform, "Oficina_Decano_Frente", 58.0f, 63.9f, 4.0f, 16.0f, yBase, true);

        // Small wooden staircase in middle-back (X=51..54, Z=5..10.5) rising from 2nd floor to 3rd floor
        if (buildWoodenStairsUp)
        {
            GameObject woodStairs = CreateEmpty("Escalera_Madera_Decanos", dec.transform);
            for (int s = 0; s < 16; s++)
            {
                float sy = yBase + (s + 0.5f) * 0.25f;
                float sz = 5.2f + (s + 0.5f) * 0.32f;
                CreateCube($"Peldano_Madera_{s + 1:00}", woodStairs.transform, new Vector3(52.5f, sy, sz), new Vector3(1.6f, 0.25f, 0.33f), _matEscaleraMadera);
            }
            CreateCube("Pasamanos_Madera_Izq", woodStairs.transform, new Vector3(51.68f, yBase + 2.85f, 7.75f), new Vector3(0.06f, 0.06f, 5.8f), _matEscaleraMadera, new Vector3(-38.0f, 0f, 0f));
            CreateCube("Pasamanos_Madera_Der", woodStairs.transform, new Vector3(53.32f, yBase + 2.85f, 7.75f), new Vector3(0.06f, 0.06f, 5.8f), _matEscaleraMadera, new Vector3(-38.0f, 0f, 0f));
        }
        else
        {
            // On 3rd floor, wooden safety railing around the stairwell opening (X=51..54, Z=5..10.5)
            CreateCube("Baranda_Llegada_Izq", dec.transform, new Vector3(51.0f, yBase + 0.95f, 7.75f), new Vector3(0.08f, 0.95f, 5.5f), _matEscaleraMadera);
            CreateCube("Baranda_Llegada_Der", dec.transform, new Vector3(54.0f, yBase + 0.95f, 7.75f), new Vector3(0.08f, 0.95f, 5.5f), _matEscaleraMadera);
            CreateCube("Baranda_Llegada_Sur", dec.transform, new Vector3(52.5f, yBase + 0.95f, 5.0f), new Vector3(3.0f, 0.95f, 0.08f), _matEscaleraMadera);
        }
    }

    private static void BuildSubRoom(Transform parent, string name, float x0, float x1, float z0, float z1, float yBase, bool doorOnWest)
    {
        GameObject r = CreateEmpty(name, parent);
        float zMid = (z0 + z1) * 0.5f;
        float xMid = (x0 + x1) * 0.5f;
        if (doorOnWest)
        {
            CreateCube("Muro_Norte", r.transform, new Vector3(xMid, yBase + ClearHeight * 0.5f, z1), new Vector3(x1 - x0, ClearHeight, WallThick), _matMuroCrema);
            CreateCube("Muro_Sur", r.transform, new Vector3(xMid, yBase + ClearHeight * 0.5f, z0), new Vector3(x1 - x0, ClearHeight, WallThick), _matMuroCrema);
            BuildWallWithDoor(r.transform, "Muro_Oeste_Puerta", new Vector3(x0, yBase, z0), new Vector3(x0, yBase, z1), ClearHeight, 1.3f, true);
        }
        else
        {
            CreateCube("Muro_Oeste", r.transform, new Vector3(x0, yBase + ClearHeight * 0.5f, zMid), new Vector3(WallThick, ClearHeight, z1 - z0), _matMuroCrema);
            CreateCube("Muro_Este", r.transform, new Vector3(x1, yBase + ClearHeight * 0.5f, zMid), new Vector3(WallThick, ClearHeight, z1 - z0), _matMuroCrema);
            BuildWallWithDoor(r.transform, "Muro_Sur_Puerta", new Vector3(x0, yBase, z0), new Vector3(x1, yBase, z0), ClearHeight, 1.3f, true);
        }
    }

    private static void BuildAuditorium(Transform floorRoot, float yBase)
    {
        GameObject aud = CreateEmpty("Auditorio", floorRoot);
        BuildSlidingGlassDoor(aud.transform, "Puerta_Vidrio_Auditorio", 42.0f, yBase, 8.0f, 12.0f, true);
        CreateCube("Muro_Oeste_Sur", aud.transform, new Vector3(42.0f, yBase + ClearHeight * 0.5f, 4.0f), new Vector3(WallThick, ClearHeight, 8.0f), _matMuroCrema);
        CreateCube("Muro_Oeste_Norte", aud.transform, new Vector3(42.0f, yBase + ClearHeight * 0.5f, 16.0f), new Vector3(WallThick, ClearHeight, 8.0f), _matMuroCrema);
        CreateCube("Muro_Sur", aud.transform, new Vector3(53.0f, yBase + ClearHeight * 0.5f, 0.1f), new Vector3(22.0f, ClearHeight, WallThick), _matMuroCrema);
        CreateCube("Muro_Norte", aud.transform, new Vector3(53.0f, yBase + ClearHeight * 0.5f, 19.9f), new Vector3(22.0f, ClearHeight, WallThick), _matMuroCrema);
        CreateCube("Muro_Este_Frontal", aud.transform, new Vector3(63.9f, yBase + ClearHeight * 0.5f, 10.0f), new Vector3(WallThick, ClearHeight, 19.8f), _matMuroCrema);

        // Front whiteboard & podium
        DisableCollider(CreateCube("Pizarra_Auditorio", aud.transform, new Vector3(63.76f, yBase + 1.9f, 10.0f), new Vector3(0.08f, 1.8f, 6.0f), _matPizarraBlanca));
        CreateCube("Tarima_Frontal", aud.transform, new Vector3(62.2f, yBase + 0.12f, 10.0f), new Vector3(2.8f, 0.24f, 12.0f), _matEscaleraMadera);

        // Red curtains along both side walls
        for (int c = 0; c < 4; c++)
        {
            float cx = 45.0f + c * 4.8f;
            DisableCollider(CreateCube($"Cortina_Roja_Sur_{c + 1}", aud.transform, new Vector3(cx, yBase + 1.9f, 0.28f), new Vector3(3.2f, 3.4f, 0.10f), _matCortinaRoja));
            DisableCollider(CreateCube($"Cortina_Roja_Norte_{c + 1}", aud.transform, new Vector3(cx, yBase + 1.9f, 19.72f), new Vector3(3.2f, 3.4f, 0.10f), _matCortinaRoja));
        }

        // 7 rows of tables and chairs facing East (+X), split by center aisle (Z=9..11)
        for (int r = 0; r < 7; r++)
        {
            float rx = 44.8f + r * 2.15f;
            BuildAuditorioRowHalf(aud.transform, $"Fila_{r + 1}_Sur", rx, yBase, 3.0f, 8.2f);
            BuildAuditorioRowHalf(aud.transform, $"Fila_{r + 1}_Norte", rx, yBase, 11.8f, 17.0f);
        }
        CreatePointLight("Luz_Auditorio_1", aud.transform, new Vector3(50f, yBase + 3.4f, 10f), 2.8f, 24f);
        CreatePointLight("Luz_Auditorio_2", aud.transform, new Vector3(59f, yBase + 3.4f, 10f), 2.8f, 24f);
    }

    private static void BuildAuditorioRowHalf(Transform parent, string name, float x, float yBase, float zStart, float zEnd)
    {
        GameObject half = CreateEmpty(name, parent);
        float zMid = (zStart + zEnd) * 0.5f;
        float len = zEnd - zStart;
        // Two separate tables per side
        float tLen = len * 0.45f;
        CreateCube("Mesa_A", half.transform, new Vector3(x + 0.45f, yBase + 0.74f, zMid - len * 0.25f), new Vector3(0.6f, 0.05f, tLen), _matMesaClara);
        CreateCube("Mesa_B", half.transform, new Vector3(x + 0.45f, yBase + 0.74f, zMid + len * 0.25f), new Vector3(0.6f, 0.05f, tLen), _matMesaClara);
        for (int i = 0; i < 4; i++)
        {
            float cz = Mathf.Lerp(zStart + 0.45f, zEnd - 0.45f, i / 3.0f);
            BuildBlueChair(half.transform, $"Silla_{i + 1}", new Vector3(x - 0.10f, yBase, cz), 90f);
        }
    }

    // ==================== GENERIC ARCHITECTURAL & FURNITURE HELPERS ====================
    private static void BuildSlabWithCutouts(Transform parent, string name, float yTop, float thick, Material mat, List<Rect> cutouts)
    {
        GameObject container = CreateEmpty(name, parent);
        BuildSlabWithCutouts(container.transform, name, yTop, thick, mat, 0f, WidthX, 0f, DepthZ, cutouts);
    }

    private static void BuildSlabWithCutouts(Transform parent, string name, float yTop, float thick, Material mat,
        float xMin, float xMax, float zMin, float zMax, List<Rect> cutouts)
    {
        List<float> xs = new List<float> { xMin, xMax };
        List<float> zs = new List<float> { zMin, zMax };
        foreach (Rect r in cutouts)
        {
            if (r.xMin > xMin && r.xMin < xMax && !xs.Contains(r.xMin)) xs.Add(r.xMin);
            if (r.xMax > xMin && r.xMax < xMax && !xs.Contains(r.xMax)) xs.Add(r.xMax);
            if (r.yMin > zMin && r.yMin < zMax && !zs.Contains(r.yMin)) zs.Add(r.yMin);
            if (r.yMax > zMin && r.yMax < zMax && !zs.Contains(r.yMax)) zs.Add(r.yMax);
        }
        xs.Sort();
        zs.Sort();
        int idx = 0;
        for (int ix = 0; ix < xs.Count - 1; ix++)
        {
            for (int iz = 0; iz < zs.Count - 1; iz++)
            {
                float cx = (xs[ix] + xs[ix + 1]) * 0.5f;
                float cz = (zs[iz] + zs[iz + 1]) * 0.5f;
                bool insideCutout = false;
                foreach (Rect r in cutouts)
                {
                    if (cx > r.xMin + 0.01f && cx < r.xMax - 0.01f && cz > r.yMin + 0.01f && cz < r.yMax - 0.01f)
                    {
                        insideCutout = true;
                        break;
                    }
                }
                if (insideCutout) continue;
                idx++;
                CreateCube($"{name}_{idx}", parent, new Vector3(cx, yTop - thick * 0.5f, cz),
                    new Vector3(xs[ix + 1] - xs[ix], thick, zs[iz + 1] - zs[iz]), mat);
            }
        }
    }

    private static void BuildWallWithDoor(Transform parent, string name, Vector3 a, Vector3 b, float h, float doorW, bool swingPositive)
    {
        GameObject g = CreateEmpty(name, parent);
        Vector3 dir = (b - a);
        float len = dir.magnitude;
        Vector3 n = dir.normalized;
        float sideLen = (len - doorW) * 0.5f;
        float doorH = 2.25f;
        bool alongX = Mathf.Abs(n.x) > 0.5f;

        Vector3 pLeft = a + n * (sideLen * 0.5f);
        Vector3 pRight = b - n * (sideLen * 0.5f);
        Vector3 pMid = (a + b) * 0.5f;

        Vector3 sSide = alongX ? new Vector3(sideLen, h, WallThick) : new Vector3(WallThick, h, sideLen);
        Vector3 sLint = alongX ? new Vector3(doorW, h - doorH, WallThick) : new Vector3(WallThick, h - doorH, doorW);

        if (sideLen > 0.05f)
        {
            CreateCube("Lado_A", g.transform, pLeft + Vector3.up * (h * 0.5f), sSide, _matMuroCrema);
            CreateCube("Lado_B", g.transform, pRight + Vector3.up * (h * 0.5f), sSide, _matMuroCrema);
        }
        CreateCube("Dintel", g.transform, pMid + Vector3.up * (doorH + (h - doorH) * 0.5f), sLint, _matMuroCrema);

        // Open wooden door swung out of the passage (non-blocking collider disabled on leaf)
        float swingSign = swingPositive ? 1f : -1f;
        Vector3 leafPos = alongX
            ? pMid + new Vector3(-doorW * 0.30f, doorH * 0.5f, swingSign * 0.55f)
            : pMid + new Vector3(swingSign * 0.55f, doorH * 0.5f, -doorW * 0.30f);
        float rotY = alongX ? (swingPositive ? -75f : 75f) : (swingPositive ? 15f : 165f);
        GameObject leaf = CreateCube("Puerta_Abierta", g.transform, leafPos, new Vector3(doorW - 0.1f, doorH - 0.05f, 0.05f), _matPuertaMadera, new Vector3(0f, rotY, 0f));
        DisableCollider(leaf);
    }

    private static void BuildWallWithWindow(Transform parent, string name, Vector3 a, Vector3 b, float h, float sillH, float topH, bool withCurtains)
    {
        GameObject g = CreateEmpty(name, parent);
        Vector3 dir = b - a;
        float len = dir.magnitude;
        Vector3 n = dir.normalized;
        bool alongX = Mathf.Abs(n.x) > 0.5f;
        Vector3 pMid = (a + b) * 0.5f;
        float winH = topH - sillH;
        float pier = Mathf.Min(0.9f, len * 0.18f);
        float winW = len - 2f * pier;

        CreateCube("Antepecho", g.transform, pMid + Vector3.up * (sillH * 0.5f),
            alongX ? new Vector3(len, sillH, WallThick) : new Vector3(WallThick, sillH, len), _matMuroCrema);
        CreateCube("Superior", g.transform, pMid + Vector3.up * (topH + (h - topH) * 0.5f),
            alongX ? new Vector3(len, h - topH, WallThick) : new Vector3(WallThick, h - topH, len), _matMuroCrema);
        CreateCube("Pilar_A", g.transform, a + n * (pier * 0.5f) + Vector3.up * (sillH + winH * 0.5f),
            alongX ? new Vector3(pier, winH, WallThick) : new Vector3(WallThick, winH, pier), _matMuroCrema);
        CreateCube("Pilar_B", g.transform, b - n * (pier * 0.5f) + Vector3.up * (sillH + winH * 0.5f),
            alongX ? new Vector3(pier, winH, WallThick) : new Vector3(WallThick, winH, pier), _matMuroCrema);

        CreateCube("Vidrio", g.transform, pMid + Vector3.up * (sillH + winH * 0.5f),
            alongX ? new Vector3(winW, winH, 0.04f) : new Vector3(0.04f, winH, winW), _matVidrio);
        CreateCube("Parteluz_Aluminio", g.transform, pMid + Vector3.up * (sillH + winH * 0.5f),
            alongX ? new Vector3(0.08f, winH, 0.10f) : new Vector3(0.10f, winH, 0.08f), _matAluminio);

        if (withCurtains && winW > 1.8f)
        {
            float cW = Mathf.Min(0.65f, winW * 0.16f);
            Vector3 inward = alongX ? new Vector3(0f, 0f, (pMid.z < 10f ? 0.16f : -0.16f)) : new Vector3((pMid.x < 32f ? 0.16f : -0.16f), 0f, 0f);
            DisableCollider(CreateCube("Cortina_Azul_A", g.transform, pMid - n * (winW * 0.5f - cW * 0.5f) + inward + Vector3.up * (sillH + winH * 0.5f),
                alongX ? new Vector3(cW, winH + 0.25f, 0.06f) : new Vector3(0.06f, winH + 0.25f, cW), _matCortinaAzul));
            DisableCollider(CreateCube("Cortina_Azul_B", g.transform, pMid + n * (winW * 0.5f - cW * 0.5f) + inward + Vector3.up * (sillH + winH * 0.5f),
                alongX ? new Vector3(cW, winH + 0.25f, 0.06f) : new Vector3(0.06f, winH + 0.25f, cW), _matCortinaAzul));
        }
    }

    private static void BuildSlidingGlassDoor(Transform parent, string name, float x, float yBase, float z0, float z1, bool singlePair)
    {
        GameObject g = CreateEmpty(name, parent);
        float zMid = (z0 + z1) * 0.5f;
        float span = z1 - z0;
        CreateCube("Marco_Superior", g.transform, new Vector3(x, yBase + 3.1f, zMid), new Vector3(0.14f, 1.4f, span), _matAluminio);
        CreateCube("Jamba_Sur", g.transform, new Vector3(x, yBase + 1.2f, z0 + 0.06f), new Vector3(0.14f, 2.4f, 0.12f), _matAluminio);
        CreateCube("Jamba_Norte", g.transform, new Vector3(x, yBase + 1.2f, z1 - 0.06f), new Vector3(0.14f, 2.4f, 0.12f), _matAluminio);
        // Slid open to the sides leaving ~2.2 m clear center opening
        CreateCube("Hoja_Vidrio_Sur", g.transform, new Vector3(x + 0.04f, yBase + 1.2f, z0 + 0.50f), new Vector3(0.04f, 2.35f, 0.78f), _matVidrio);
        CreateCube("Hoja_Vidrio_Norte", g.transform, new Vector3(x + 0.04f, yBase + 1.2f, z1 - 0.50f), new Vector3(0.04f, 2.35f, 0.78f), _matVidrio);
    }

    private static void BuildBench(Transform parent, string name, Vector3 pos, bool verticalZ, float length)
    {
        Vector3 scale = verticalZ ? new Vector3(0.55f, 0.50f, length) : new Vector3(length, 0.50f, 0.55f);
        CreateCube(name, parent, pos + Vector3.up * 0.25f, scale, _matBancaMadera);
    }

    private static void BuildSimpleTable(Transform parent, string name, Vector3 pos, float wX, float dZ)
    {
        GameObject t = CreateEmpty(name, parent);
        CreateCube("Tablero", t.transform, pos + Vector3.up * 0.74f, new Vector3(wX, 0.06f, dZ), _matMesaClara);
        CreateCube("Soporte", t.transform, pos + Vector3.up * 0.36f, new Vector3(wX * 0.8f, 0.70f, dZ * 0.7f), _matBancaMadera);
    }

    private static GameObject CreateEmpty(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        return go;
    }

    private static GameObject CreateCube(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3? rot = null)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        if (rot.HasValue) go.transform.rotation = Quaternion.Euler(rot.Value);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    private static GameObject CreateCylinder(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    private static void DisableCollider(GameObject go)
    {
        Collider c = go.GetComponent<Collider>();
        if (c != null) Object.DestroyImmediate(c);
    }

    private static void CreatePointLight(string name, Transform parent, Vector3 pos, float intensity, float range)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.intensity = intensity;
        l.range = range;
    }
}
