using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

/// <summary>
/// Genera la Planta Baja del edificio de 4 pisos a partir del plano ampliado,
/// integrando pilares circulares, bancas de madera, ventanas, puerta corrediza de vidrio,
/// baño, nuevo cuarto izquierdo y el sistema de incendio existente.
/// </summary>
public static class ConstruirPlantaBaja
{
    // Dimensiones ampliadas del edificio (72m x 21m, proporción ~3.43:1 fiel al plano)
    const float AnchoTotal = 72.0f;
    const float FondoTotal = 21.0f;
    const float AlturaPiso = 3.5f;
    const float GrosorPared = 0.22f;
    const float GrosorPiso = 0.20f;
    const float AlturaPuerta = 2.35f;
    const float AlturaAntepechoVentana = 1.05f;
    const float AlturaSuperiorVentana = 2.55f;

    // Rutas de assets existentes del proyecto
    const string RutaMatPared = "Assets/Materiales/Mat_Pared.mat";
    const string RutaMatPiso = "Assets/Materiales/Mat_Piso.mat";
    const string RutaPrefabFuego = "Assets/Prefabs/Fuego.prefab";
    const string RutaPrefabAlarma = "Assets/Prefabs/Marcador_Alarma.prefab";
    const string RutaPrefabSalida = "Assets/Prefabs/Marcador_Salida.prefab";
    const string CarpetaMatEdificio = "Assets/Materiales/Edificio";

    [MenuItem("Evacuaciones/Construir Planta Baja (Edificio 4 Pisos)")]
    public static void Construir()
    {
        if (!EditorUtility.DisplayDialog(
            "Construir Planta Baja",
            "Se creará/actualizará 'Edificio_4Pisos/Planta_Baja' en la escena activa con la distribución ampliada del plano, pilares, sillas de madera, ventanas, puerta corrediza de vidrio, baño y focos de incendio.",
            "Construir",
            "Cancelar"))
        {
            return;
        }

        EjecutarConstruccion(true);
    }

    public static void EjecutarConstruccion(bool mostrarDialogo = false)
    {
        // Materiales del proyecto y materiales auxiliares
        Material matPared = AssetDatabase.LoadAssetAtPath<Material>(RutaMatPared);
        Material matPiso = AssetDatabase.LoadAssetAtPath<Material>(RutaMatPiso);
        Material matEscalera = ObtenerOCrearMaterial("Mat_Escalera", new Color(0.58f, 0.58f, 0.60f));
        Material matBarandal = ObtenerOCrearMaterial("Mat_Barandal", new Color(0.22f, 0.24f, 0.27f));
        Material matAscensor = ObtenerOCrearMaterial("Mat_Ascensor_Puerta", new Color(0.45f, 0.48f, 0.52f), 0.7f, 0.6f);
        Material matMarco = ObtenerOCrearMaterial("Mat_Marco", new Color(0.25f, 0.25f, 0.28f));
        Material matMadera = ObtenerOCrearMaterial("Mat_Mobiliario_Madera", new Color(0.55f, 0.37f, 0.21f));
        Material matTecho = ObtenerOCrearMaterial("Mat_Techo", new Color(0.86f, 0.86f, 0.88f));
        Material matPilar = ObtenerOCrearMaterial("Mat_Pilar", new Color(0.76f, 0.75f, 0.73f));
        Material matVidrioVentana = ObtenerOCrearMaterialVidrio("Mat_Vidrio_Ventana", new Color(0.60f, 0.50f, 0.85f, 0.42f));
        Material matVidrioCorrediza = ObtenerOCrearMaterialVidrio("Mat_Vidrio_PuertaCorrediza", new Color(0.45f, 0.78f, 0.96f, 0.48f));

        if (matPared == null) matPared = ObtenerOCrearMaterial("Mat_Pared_Fallback", new Color(0.88f, 0.87f, 0.84f));
        if (matPiso == null) matPiso = ObtenerOCrearMaterial("Mat_Piso_Fallback", new Color(0.68f, 0.68f, 0.66f));

        // Desactivar edificio anterior para no perderlo
        GameObject edificioAnterior = GameObject.Find("Edificio");
        if (edificioAnterior != null)
        {
            Undo.RecordObject(edificioAnterior, "Desactivar Edificio anterior");
            edificioAnterior.SetActive(false);
        }

        GameObject raizEdificio = GameObject.Find("Edificio_4Pisos");
        if (raizEdificio == null)
        {
            raizEdificio = new GameObject("Edificio_4Pisos");
            Undo.RegisterCreatedObjectUndo(raizEdificio, "Crear Edificio_4Pisos");
        }

        Transform plantaExistente = raizEdificio.transform.Find("Planta_Baja");
        if (plantaExistente != null)
        {
            Undo.DestroyObjectImmediate(plantaExistente.gameObject);
        }

        GameObject plantaBaja = CrearGrupo("Planta_Baja", raizEdificio.transform);
        GameObject grupoEstructura = CrearGrupo("Estructura", plantaBaja.transform);
        GameObject grupoExteriores = CrearGrupo("Muros_Exteriores", grupoEstructura.transform);
        GameObject grupoInteriores = CrearGrupo("Muros_Interiores", grupoEstructura.transform);
        GameObject grupoPilares = CrearGrupo("Pilares", plantaBaja.transform);
        GameObject grupoEscaleras = CrearGrupo("Escaleras", plantaBaja.transform);
        GameObject grupoAscensores = CrearGrupo("Ascensores", plantaBaja.transform);
        GameObject grupoEtiquetas = CrearGrupo("Etiquetas_Ambientes", plantaBaja.transform);
        GameObject grupoMobiliario = CrearGrupo("Mobiliario_Basico", plantaBaja.transform);
        GameObject grupoEmergencia = CrearGrupo("Emergencia_PlantaBaja", plantaBaja.transform);

        // =====================================================================
        // 1. PISO PRINCIPAL (SUELO COMPLETO SIN PAREDES ALREDEDOR DE ZONAS ABIERTAS)
        // =====================================================================
        CrearCaja("Piso_PlantaBaja", grupoEstructura.transform,
            new Vector3(AnchoTotal * 0.5f, -GrosorPiso * 0.5f, FondoTotal * 0.5f),
            new Vector3(AnchoTotal + 0.4f, GrosorPiso, FondoTotal + 0.4f),
            matPiso);

        // =====================================================================
        // 2. MUROS PERIMETRALES SOLO EN CUARTOS DEFINIDOS DEL PLANO
        //    (Sur, Oeste abierto, pasillo entre Anexo y Baño, y Este abierto sin paredes)
        // =====================================================================
        // Norte (Z = 21.0) para Cuarto Izquierdo + Sala Maestro + Escaleras + Cuarto de Llaves (X = 6.4..36.2)
        CrearMuroHorizontal("Muro_Ext_Norte_OesteCentro", grupoExteriores.transform, 6.4f, 36.2f, FondoTotal, matPared);

        // Norte (Z = 21.0) para CI Sistemas con VENTANAS (X = 36.2..43.2)
        CrearMuroHorizontalConVentana("Muro_Ext_Norte_CISistemas_Ventana", grupoExteriores.transform, 36.2f, 43.2f, FondoTotal, 38.0f, 41.4f, matPared, matMarco, matVidrioVentana);

        // Norte (Z = 21.0) para Biblioteca (X = 43.2..55.2)
        CrearMuroHorizontal("Muro_Ext_Norte_Biblioteca", grupoExteriores.transform, 43.2f, 55.2f, FondoTotal, matPared);

        // Norte (Z = 21.0) para CI Info con VENTANA (X = 55.2..58.8)
        CrearMuroHorizontalConVentana("Muro_Ext_Norte_CIInfo_Ventana", grupoExteriores.transform, 55.2f, 58.8f, FondoTotal, 56.2f, 58.0f, matPared, matMarco, matVidrioVentana);

        // Norte (Z = 21.0) para Anexo derecho de CI Info con VENTANA (X = 58.8..61.8)
        CrearMuroHorizontalConVentana("Muro_Ext_Norte_AnexoCIInfo_Ventana", grupoExteriores.transform, 58.8f, 61.8f, FondoTotal, 59.5f, 61.1f, matPared, matMarco, matVidrioVentana);

        // Norte (Z = 21.0) y Este (X = 72.0) SOLO para el nuevo BAÑO (X = 65.8..72.0, Z = 13.8..21.0)
        CrearMuroHorizontal("Muro_Ext_Norte_Bano", grupoExteriores.transform, 65.8f, AnchoTotal, FondoTotal, matPared);
        CrearMuroVertical("Muro_Ext_Este_Bano", grupoExteriores.transform, AnchoTotal, 13.8f, FondoTotal, matPared);

        // =====================================================================
        // 3. MUROS INTERIORES (DISTRIBUCIÓN FIEL AL NUEVO PLANO)
        // =====================================================================

        // --- NUEVO CUARTO IZQUIERDO (X: 6.4..19.0, Z: 13.0..21.0) ---
        CrearMuroVertical("Muro_CuartoIzquierdo_Oeste", grupoInteriores.transform, 6.4f, 13.0f, FondoTotal, matPared);
        CrearMuroHorizontalConPuerta("Muro_CuartoIzquierdo_Sur", grupoInteriores.transform, 6.4f, 19.0f, 13.0f, 8.8f, 10.4f, matPared, matMarco);

        // --- SALA MAESTRO (X: 19.0..25.2, Z: 13.0..21.0) ---
        CrearMuroVertical("Muro_SalaMaestro_Oeste", grupoInteriores.transform, 19.0f, 13.0f, FondoTotal, matPared);
        CrearMuroHorizontal("Muro_SalaMaestro_Sur", grupoInteriores.transform, 19.0f, 25.2f, 13.0f, matPared);
        // Muro Este compartido con Escaleras (Z: 14.4..21.0) y puerta hacia el hall debajo de las escaleras (Z: 13.0..14.4)
        CrearMuroVerticalConPuerta("Muro_SalaMaestro_Este", grupoInteriores.transform, 25.2f, 13.0f, FondoTotal, 13.15f, 14.35f, matPared, matMarco);

        // --- ESCALERAS (X: 25.2..30.6, Z: 14.4..21.0) ---
        CrearMuroVertical("Muro_Escaleras_Este", grupoInteriores.transform, 30.6f, 14.4f, FondoTotal, matPared);

        // --- CUARTO DE LLAVES (X: 30.6..36.2, Z: 16.4..21.0) ---
        CrearMuroVertical("Muro_CuartoLlaves_Este", grupoInteriores.transform, 36.2f, 16.4f, FondoTotal, matPared);
        CrearMuroHorizontalConPuerta("Muro_CuartoLlaves_Sur", grupoInteriores.transform, 30.6f, 36.2f, 16.4f, 32.6f, 34.1f, matPared, matMarco);

        // --- CI SISTEMAS (X: 36.2..43.2, Z: 15.0..21.0) ---
        CrearMuroVerticalConPuerta("Muro_CISistemas_Oeste", grupoInteriores.transform, 36.2f, 15.0f, 16.4f, 15.1f, 16.25f, matPared, matMarco);
        CrearMuroHorizontal("Muro_CISistemas_Sur", grupoInteriores.transform, 36.2f, 43.2f, 15.0f, matPared);

        // --- SALA AUXILIAR DEBAJO DE CI SISTEMAS (X: 36.2..43.2, Z: 7.4..15.0) ---
        CrearMuroVerticalConPuerta("Muro_SalaAuxiliar_Oeste", grupoInteriores.transform, 36.2f, 7.4f, 15.0f, 8.8f, 10.4f, matPared, matMarco);
        CrearMuroHorizontal("Muro_SalaAuxiliar_Sur", grupoInteriores.transform, 36.2f, 43.2f, 7.4f, matPared);

        // Muro divisorio completo entre CI Sistemas/Auxiliar y Biblioteca (X: 43.2, Z: 7.4..21.0)
        CrearMuroVertical("Muro_Biblioteca_Oeste", grupoInteriores.transform, 43.2f, 7.4f, FondoTotal, matPared);

        // --- BIBLIOTECA (X: 43.2..55.2, Z: 7.4..21.0) ---
        CrearMuroHorizontalConPuerta("Muro_Biblioteca_Sur", grupoInteriores.transform, 43.2f, 55.2f, 7.4f, 47.8f, 50.6f, matPared, matMarco);
        CrearMuroVertical("Muro_Biblioteca_Este", grupoInteriores.transform, 55.2f, 7.4f, FondoTotal, matPared);

        // --- CI INFO (X: 55.2..58.8, Z: 13.8..21.0) ---
        CrearMuroHorizontal("Muro_CIInfo_Sur", grupoInteriores.transform, 55.2f, 61.8f, 13.8f, matPared);
        CrearMuroVerticalConPuerta("Muro_CIInfo_Este", grupoInteriores.transform, 58.8f, 13.8f, FondoTotal, 18.2f, 19.6f, matPared, matMarco);

        // --- ANEXO DERECHO DE CI INFO CON PUERTA CORREDIZA DE VIDRIO (X: 58.8..61.8, Z: 13.8..21.0) ---
        CrearPuertaCorredizaVidrio("Muro_AnexoCIInfo_PuertaCorrediza", grupoInteriores.transform, 61.8f, 13.8f, FondoTotal, 15.4f, 18.8f, matPared, matMarco, matVidrioCorrediza);

        // --- CI REDES (X: 55.2..58.8, Z: 7.4..13.8) ---
        CrearMuroHorizontalConPuerta("Muro_CIRedes_Sur", grupoInteriores.transform, 55.2f, 58.8f, 7.4f, 56.2f, 57.8f, matPared, matMarco);
        CrearMuroVertical("Muro_CIRedes_Quiosco_Divisor", grupoInteriores.transform, 58.8f, 7.4f, 13.8f, matPared);

        // --- QUIOSCO (X: 58.8..61.8, Z: 7.4..13.8) ---
        CrearMuroHorizontalConPuerta("Muro_Quiosco_Sur", grupoInteriores.transform, 58.8f, 61.8f, 7.4f, 59.6f, 61.0f, matPared, matMarco);
        CrearMuroVertical("Muro_Quiosco_Este", grupoInteriores.transform, 61.8f, 7.4f, 13.8f, matPared);

        // --- BAÑO (X: 65.8..72.0, Z: 13.8..21.0) ---
        CrearMuroVertical("Muro_Bano_Oeste", grupoInteriores.transform, 65.8f, 13.8f, FondoTotal, matPared);
        CrearMuroHorizontalConPuerta("Muro_Bano_Sur", grupoInteriores.transform, 65.8f, AnchoTotal, 13.8f, 68.1f, 69.6f, matPared, matMarco);

        // =====================================================================
        // 4. LOSA DE TECHO (PISO 2) CON HUECO PARA ESCALERAS
        // =====================================================================
        GameObject grupoTecho = CrearGrupo("Losa_Techo_Piso2", grupoEstructura.transform);
        float yTecho = AlturaPiso + GrosorPiso * 0.5f;

        // Franja Sur completa (Z: 0..14.4, X: 0..72.0)
        CrearCaja("Losa_Sur", grupoTecho.transform,
            new Vector3(AnchoTotal * 0.5f, yTecho, 7.2f),
            new Vector3(AnchoTotal, GrosorPiso, 14.4f), matTecho);

        // Franja Norte Oeste (X: 0..25.2, Z: 14.4..21.0)
        CrearCaja("Losa_Norte_Oeste", grupoTecho.transform,
            new Vector3(12.6f, yTecho, 17.7f),
            new Vector3(25.2f, GrosorPiso, 6.6f), matTecho);

        // Franja Norte Este (X: 30.6..72.0, Z: 14.4..21.0)
        CrearCaja("Losa_Norte_Este", grupoTecho.transform,
            new Vector3((30.6f + AnchoTotal) * 0.5f, yTecho, 17.7f),
            new Vector3(AnchoTotal - 30.6f, GrosorPiso, 6.6f), matTecho);

        // =====================================================================
        // 5. PILARES (2 CUADRADOS EN BORDE OESTE + 7 PILARES CIRCULARES)
        // =====================================================================
        // 2 pilares cuadrados en el borde izquierdo (X = 0.5)
        CrearCaja("Pilar_Cuadrado_Oeste_1", grupoPilares.transform,
            new Vector3(0.55f, AlturaPiso * 0.5f, 8.6f), new Vector3(0.95f, AlturaPiso, 0.95f), matPilar);
        CrearCaja("Pilar_Cuadrado_Oeste_2", grupoPilares.transform,
            new Vector3(0.55f, AlturaPiso * 0.5f, 13.8f), new Vector3(0.95f, AlturaPiso, 0.95f), matPilar);

        // 7 pilares circulares según los círculos rojos del plano
        Vector2[] posPilaresCirculares = new Vector2[]
        {
            new Vector2(21.8f, 10.6f), // Pilar frente a Sala Maestro / Ascensor 1
            new Vector2(11.4f, 2.6f),  // Entre sillas de madera
            new Vector2(22.2f, 2.6f),  // Zona sillas de madera / hall
            new Vector2(36.2f, 2.6f),  // Centro suelo sin paredes
            new Vector2(47.6f, 2.6f),  // Frente a Biblioteca
            new Vector2(55.4f, 2.6f),  // Frente a CI Redes
            new Vector2(62.8f, 2.6f)   // Frente a Quiosco / ala derecha
        };
        for (int i = 0; i < posPilaresCirculares.Length; i++)
        {
            CrearPilarCircular($"Pilar_Circular_{i + 1}", grupoPilares.transform,
                posPilaresCirculares[i].x, posPilaresCirculares[i].y, 0.95f, AlturaPiso, matPilar);
        }

        // =====================================================================
        // 6. ESCALERAS CAMINABLES HACIA EL PISO 2 (X: 25.2..30.6, Z: 14.4..21.0)
        // =====================================================================
        ConstruirEscaleras(grupoEscaleras.transform, 25.32f, 30.48f, 14.4f, FondoTotal, AlturaPiso, matEscalera, matBarandal);

        // =====================================================================
        // 7. ASCENSOR 1 Y ASCENSOR 2 (PUERTAS MIRANDO HACIA LAS ESCALERAS)
        // =====================================================================
        ConstruirBloqueAscensores(grupoAscensores.transform, 26.2f, 34.4f, 7.4f, 11.0f, matPared, matAscensor, matMarco);

        // =====================================================================
        // 8. ETIQUETAS 3D DE AMBIENTES
        // =====================================================================
        CrearEtiqueta("Label_CuartoIzquierdo", grupoEtiquetas.transform, "SALA MULTIUSO", new Vector3(12.7f, 2.8f, 17.0f), 0f);
        CrearEtiqueta("Label_SalaMaestro", grupoEtiquetas.transform, "SALA MAESTRO", new Vector3(22.1f, 2.8f, 17.0f), 0f);
        CrearEtiqueta("Label_Escaleras", grupoEtiquetas.transform, "ESCALERAS ↑", new Vector3(27.9f, 2.8f, 14.1f), 0f);
        CrearEtiqueta("Label_CuartoLlaves", grupoEtiquetas.transform, "CUARTO DE LLAVES", new Vector3(33.4f, 2.8f, 18.7f), 0f);
        CrearEtiqueta("Label_CISistemas", grupoEtiquetas.transform, "CI SISTEMAS", new Vector3(39.7f, 2.8f, 18.0f), 0f);
        CrearEtiqueta("Label_SalaAuxiliar", grupoEtiquetas.transform, "SALA AUXILIAR", new Vector3(39.7f, 2.8f, 11.2f), 0f);
        CrearEtiqueta("Label_Biblioteca", grupoEtiquetas.transform, "BIBLIOTECA", new Vector3(49.2f, 2.9f, 14.2f), 0f);
        CrearEtiqueta("Label_CIInfo", grupoEtiquetas.transform, "CI INFO", new Vector3(57.0f, 2.8f, 17.4f), 0f);
        CrearEtiqueta("Label_CIRedes", grupoEtiquetas.transform, "CI REDES", new Vector3(57.0f, 2.8f, 10.6f), 0f);
        CrearEtiqueta("Label_Quiosco", grupoEtiquetas.transform, "QUIOSCO", new Vector3(60.3f, 2.8f, 10.6f), 0f);
        CrearEtiqueta("Label_Bano", grupoEtiquetas.transform, "BAÑO", new Vector3(68.9f, 2.8f, 17.4f), 0f);
        CrearEtiqueta("Label_PuertaCorrediza", grupoEtiquetas.transform, "PUERTA CORREDIZA", new Vector3(62.2f, 2.75f, 17.1f), -90f, 3.0f);
        CrearEtiqueta("Label_Ascensor1", grupoEtiquetas.transform, "ASCENSOR 1\n(NO USAR EN INCENDIO)", new Vector3(28.25f, 2.6f, 11.18f), 180f, 2.8f);
        CrearEtiqueta("Label_Ascensor2", grupoEtiquetas.transform, "ASCENSOR 2\n(NO USAR EN INCENDIO)", new Vector3(32.35f, 2.6f, 11.18f), 180f, 2.8f);

        // =====================================================================
        // 9. MOBILIARIO BÁSICO Y SILLAS/BANCAS DE MADERA (LADO IZQUIERDO)
        // =====================================================================
        // 3 bancas largas de madera en zona inferior izquierda + 1 junto al cuarto superior izquierdo
        CrearBancaMadera("Sillas_Madera_1", grupoMobiliario.transform, new Vector3(3.8f, 0f, 6.0f), new Vector3(1.5f, 0.55f, 6.8f), matMadera);
        CrearBancaMadera("Sillas_Madera_2", grupoMobiliario.transform, new Vector3(8.2f, 0f, 6.0f), new Vector3(1.5f, 0.55f, 6.8f), matMadera);
        CrearBancaMadera("Sillas_Madera_3", grupoMobiliario.transform, new Vector3(14.8f, 0f, 6.0f), new Vector3(1.5f, 0.55f, 6.8f), matMadera);
        CrearBancaMadera("Sillas_Madera_Superior", grupoMobiliario.transform, new Vector3(5.2f, 0f, 17.0f), new Vector3(1.1f, 0.55f, 6.8f), matMadera);

        // Estanterías y mesa en Biblioteca
        CrearCaja("Estante_Biblio_1", grupoMobiliario.transform, new Vector3(45.5f, 1.1f, 18.0f), new Vector3(3.2f, 2.2f, 0.5f), matMadera);
        CrearCaja("Estante_Biblio_2", grupoMobiliario.transform, new Vector3(45.5f, 1.1f, 14.5f), new Vector3(3.2f, 2.2f, 0.5f), matMadera);
        CrearCaja("Estante_Biblio_3", grupoMobiliario.transform, new Vector3(52.8f, 1.1f, 18.0f), new Vector3(3.2f, 2.2f, 0.5f), matMadera);
        CrearCaja("Estante_Biblio_4", grupoMobiliario.transform, new Vector3(52.8f, 1.1f, 14.5f), new Vector3(3.2f, 2.2f, 0.5f), matMadera);
        CrearCaja("Mesa_Biblio_Centro", grupoMobiliario.transform, new Vector3(49.2f, 0.4f, 16.2f), new Vector3(2.8f, 0.8f, 1.3f), matMadera);

        // Mostrador en Quiosco y mesas en Sala Maestro / CI Sistemas / Cuarto Izquierdo
        CrearCaja("Mostrador_Quiosco", grupoMobiliario.transform, new Vector3(60.3f, 0.5f, 9.8f), new Vector3(2.0f, 1.0f, 0.6f), matMadera);
        CrearCaja("Mesa_SalaMaestro", grupoMobiliario.transform, new Vector3(22.0f, 0.4f, 17.2f), new Vector3(2.4f, 0.8f, 1.2f), matMadera);
        CrearCaja("Mesa_CISistemas", grupoMobiliario.transform, new Vector3(39.7f, 0.4f, 18.0f), new Vector3(3.0f, 0.8f, 1.0f), matMadera);
        CrearCaja("Mesa_CuartoIzquierdo", grupoMobiliario.transform, new Vector3(12.7f, 0.4f, 17.2f), new Vector3(3.8f, 0.8f, 1.3f), matMadera);

        // =====================================================================
        // 10. TEMÁTICA DE INCENDIO Y EVACUACIÓN
        // =====================================================================
        List<Fuego> fuegosCreados = new List<Fuego>();
        List<Light> lucesAlarmaCreadas = new List<Light>();

        Vector3[] posicionesFuego = new Vector3[]
        {
            new Vector3(51.4f, 0f, 16.4f),  // Biblioteca
            new Vector3(39.7f, 0f, 16.8f),  // CI Sistemas
            new Vector3(57.0f, 0f, 9.8f),   // CI Redes
            new Vector3(34.8f, 0f, 11.8f),  // Cerca de ascensores
            new Vector3(63.8f, 0f, 12.2f),  // Pasillo hacia Baño / Puerta corrediza
            new Vector3(10.5f, 0f, 8.6f)    // Zona sillas de madera (ala oeste)
        };

        for (int i = 0; i < posicionesFuego.Length; i++)
        {
            GameObject fuegoObj = InstanciarPrefab(RutaPrefabFuego, $"Fuego_PB_{i + 1}", grupoEmergencia.transform, posicionesFuego[i], Quaternion.identity);
            if (fuegoObj != null)
            {
                Fuego compFuego = fuegoObj.GetComponent<Fuego>();
                if (compFuego != null) fuegosCreados.Add(compFuego);
            }
        }

        // Marcadores de Alarma
        InstanciarPrefab(RutaPrefabAlarma, "Marcador_Alarma_Lobby", grupoEmergencia.transform, new Vector3(30.75f, 1.45f, 16.25f), Quaternion.identity);
        InstanciarPrefab(RutaPrefabAlarma, "Marcador_Alarma_Biblioteca", grupoEmergencia.transform, new Vector3(46.8f, 1.45f, 7.25f), Quaternion.identity);
        InstanciarPrefab(RutaPrefabAlarma, "Marcador_Alarma_PasilloBano", grupoEmergencia.transform, new Vector3(65.65f, 1.45f, 15.0f), Quaternion.Euler(0f, 90f, 0f));

        // Marcadores de Salida colgados bajo la losa en bordes abiertos y escaleras
        InstanciarPrefab(RutaPrefabSalida, "Marcador_Salida_Sur", grupoEmergencia.transform, new Vector3(31.0f, AlturaPiso - 0.2f, 0.25f), Quaternion.identity);
        InstanciarPrefab(RutaPrefabSalida, "Marcador_Salida_Este", grupoEmergencia.transform, new Vector3(AnchoTotal - 0.25f, AlturaPiso - 0.2f, 6.5f), Quaternion.Euler(0f, 90f, 0f));
        InstanciarPrefab(RutaPrefabSalida, "Marcador_Salida_Oeste", grupoEmergencia.transform, new Vector3(0.25f, AlturaPiso - 0.2f, 4.5f), Quaternion.Euler(0f, 90f, 0f));
        InstanciarPrefab(RutaPrefabSalida, "Marcador_Salida_Escaleras", grupoEmergencia.transform, new Vector3(27.9f, AlturaPiso - 0.2f, 14.3f), Quaternion.identity);

        // Iluminación interior distribuida en todo el primer piso ampliado
        Vector3[] posicionesLucesAmbiente = new Vector3[]
        {
            new Vector3(9.0f, 3.1f, 6.0f),
            new Vector3(12.7f, 3.1f, 17.0f),
            new Vector3(27.0f, 3.1f, 4.5f),
            new Vector3(32.0f, 3.1f, 13.0f),
            new Vector3(49.2f, 3.1f, 14.2f),
            new Vector3(49.2f, 3.1f, 4.5f),
            new Vector3(64.5f, 3.1f, 10.5f),
            new Vector3(68.9f, 3.1f, 17.4f)
        };
        GameObject grupoLucesAmbiente = CrearGrupo("Iluminacion_Interior", plantaBaja.transform);
        for (int i = 0; i < posicionesLucesAmbiente.Length; i++)
        {
            CrearLuz($"Luz_Interior_{i + 1}", grupoLucesAmbiente.transform, posicionesLucesAmbiente[i], new Color(1f, 0.96f, 0.88f), 1.4f, 16f, true);
        }

        Vector3[] posicionesLucesAlarma = new Vector3[]
        {
            new Vector3(12.0f, 3.1f, 10.0f),
            new Vector3(28.0f, 3.1f, 12.5f),
            new Vector3(49.2f, 3.1f, 14.0f),
            new Vector3(63.8f, 3.1f, 11.0f)
        };
        for (int i = 0; i < posicionesLucesAlarma.Length; i++)
        {
            Light luzAlarma = CrearLuz($"LuzAlarma_PB_{i + 1}", grupoEmergencia.transform, posicionesLucesAlarma[i], Color.red, 0f, 16f, false);
            lucesAlarmaCreadas.Add(luzAlarma);
        }

        // =====================================================================
        // 11. CONECTAR EMERGENCIA, JUGADOR Y LÍMITES DEL ESCENARIO
        // =====================================================================
        ConectarSistemaEmergencia(fuegosCreados, lucesAlarmaCreadas);
        UbicarJugadorYLimites();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = plantaBaja;

        Debug.Log("[Evacuaciones] Planta Baja ampliada construida correctamente con " + fuegosCreados.Count + " focos de fuego, pilares, bancas, ventanas, puerta corrediza y baño.");
        if (mostrarDialogo)
        {
            EditorUtility.DisplayDialog(
                "Planta Baja Ampliada Lista",
                "Se construyó 'Edificio_4Pisos/Planta_Baja' ampliada (72m x 21m) con el cuarto izquierdo, baño, ventanas, puerta corrediza de vidrio, sillas de madera, pilares circulares, escaleras, ascensores hacia las escaleras y focos de incendio.\n\nGuarda la escena (Ctrl+S) y presiona Play.",
                "Entendido");
        }
    }

    static void ConstruirEscaleras(Transform padre, float xMin, float xMax, float zInicio, float zFin, float altura, Material matEscalera, Material matBarandal)
    {
        float ancho = xMax - xMin;
        float centroX = (xMin + xMax) * 0.5f;
        float profundidadDescanso = 1.4f;
        float zFinTramo = zFin - profundidadDescanso;
        int numEscalones = 16;
        float huella = (zFinTramo - zInicio) / numEscalones;
        float contrahuella = altura / numEscalones;

        for (int i = 0; i < numEscalones; i++)
        {
            float yAlto = (i + 1) * contrahuella;
            float zCentro = zInicio + (i + 0.5f) * huella;
            CrearCaja($"Escalon_{i + 1:00}", padre,
                new Vector3(centroX, yAlto * 0.5f, zCentro),
                new Vector3(ancho, yAlto, huella + 0.02f),
                matEscalera);
        }

        CrearCaja("Descanso_Superior_Piso2", padre,
            new Vector3(centroX, altura - 0.1f, zFinTramo + profundidadDescanso * 0.5f),
            new Vector3(ancho, 0.2f, profundidadDescanso),
            matEscalera);

        float longitudTramo = Vector3.Distance(new Vector3(0, 0, zInicio), new Vector3(0, altura, zFinTramo));
        float angulo = Mathf.Atan2(altura, zFinTramo - zInicio) * Mathf.Rad2Deg;

        for (int lado = 0; lado < 2; lado++)
        {
            float xBarandal = lado == 0 ? xMin + 0.08f : xMax - 0.08f;
            GameObject barandal = CrearCaja($"Barandal_{(lado == 0 ? "Oeste" : "Este")}", padre,
                new Vector3(xBarandal, altura * 0.5f + 0.9f, (zInicio + zFinTramo) * 0.5f),
                new Vector3(0.06f, 0.06f, longitudTramo),
                matBarandal);
            barandal.transform.localRotation = Quaternion.Euler(-angulo, 0f, 0f);
        }
    }

    static void ConstruirBloqueAscensores(Transform padre, float xMin, float xMax, float zMin, float zMax, Material matPared, Material matPuerta, Material matMarco)
    {
        float xCentro = (xMin + xMax) * 0.5f;
        float anchoCabina = (xMax - xMin) * 0.5f;

        // Espalda cerrada al Sur; puertas mirando al Norte (+Z) hacia las escaleras
        CrearMuroHorizontal("Ascensores_Muro_Sur", padre, xMin, xMax, zMin, matPared);
        CrearMuroVertical("Ascensores_Muro_Oeste", padre, xMin, zMin, zMax, matPared);
        CrearMuroVertical("Ascensores_Muro_Este", padre, xMax, zMin, zMax, matPared);
        CrearMuroVertical("Ascensores_Divisor_Central", padre, xCentro, zMin, zMax, matPared);

        float[] centrosX = { xMin + anchoCabina * 0.5f, xCentro + anchoCabina * 0.5f };
        for (int i = 0; i < 2; i++)
        {
            float cx = centrosX[i];
            float pMin = cx - 0.7f;
            float pMax = cx + 0.7f;
            float segMin = i == 0 ? xMin : xCentro;
            float segMax = i == 0 ? xCentro : xMax;

            CrearMuroHorizontalConPuerta($"Ascensor_{i + 1}_Frente", padre, segMin, segMax, zMax, pMin, pMax, matPared, matMarco);

            CrearCaja($"Ascensor_{i + 1}_Puerta_Izq", padre,
                new Vector3(cx - 0.34f, AlturaPuerta * 0.5f, zMax - 0.04f),
                new Vector3(0.66f, AlturaPuerta - 0.04f, 0.06f), matPuerta);

            CrearCaja($"Ascensor_{i + 1}_Puerta_Der", padre,
                new Vector3(cx + 0.34f, AlturaPuerta * 0.5f, zMax - 0.04f),
                new Vector3(0.66f, AlturaPuerta - 0.04f, 0.06f), matPuerta);
        }
    }

    static void ConectarSistemaEmergencia(List<Fuego> nuevosFuegos, List<Light> nuevasLuces)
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
        if (lucesAlarma != null && nuevasLuces.Count > 0)
        {
            SerializedObject soLuces = new SerializedObject(lucesAlarma);
            SerializedProperty propLuces = soLuces.FindProperty("luces");
            if (propLuces != null)
            {
                propLuces.arraySize = nuevasLuces.Count;
                for (int i = 0; i < nuevasLuces.Count; i++)
                {
                    propLuces.GetArrayElementAtIndex(i).objectReferenceValue = nuevasLuces[i];
                }
                soLuces.ApplyModifiedProperties();
                EditorUtility.SetDirty(lucesAlarma);
            }
        }

        GestorEmergencia gestor = Object.FindAnyObjectByType<GestorEmergencia>();
        if (gestor != null)
        {
            SerializedObject soGestor = new SerializedObject(gestor);
            SerializedProperty propEvento = soGestor.FindProperty("alIniciarEmergencia");
            if (propEvento != null)
            {
                SerializedProperty calls = propEvento.FindPropertyRelative("m_PersistentCalls.m_Calls");
                if (calls != null)
                {
                    for (int i = calls.arraySize - 1; i >= 0; i--)
                    {
                        SerializedProperty targetProp = calls.GetArrayElementAtIndex(i).FindPropertyRelative("m_Target");
                        if (targetProp != null && (targetProp.objectReferenceValue == null || targetProp.objectReferenceValue is Fuego))
                        {
                            calls.DeleteArrayElementAtIndex(i);
                        }
                    }
                    soGestor.ApplyModifiedProperties();
                }

                var field = typeof(GestorEmergencia).GetField("alIniciarEmergencia",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field != null)
                {
                    UnityEvent evento = field.GetValue(gestor) as UnityEvent;
                    if (evento != null)
                    {
                        foreach (Fuego fuego in nuevosFuegos)
                        {
                            UnityEventTools.AddVoidPersistentListener(evento, fuego.Encender);
                        }
                        EditorUtility.SetDirty(gestor);
                    }
                }
            }
        }
    }

    static void UbicarJugadorYLimites()
    {
        ControladorPrimeraPersona jugador = Object.FindAnyObjectByType<ControladorPrimeraPersona>();
        if (jugador != null)
        {
            Undo.RecordObject(jugador.transform, "Ubicar Jugador en Planta Baja");
            jugador.transform.position = new Vector3(22.5f, 0.05f, 4.8f);
            jugador.transform.rotation = Quaternion.Euler(0f, 35f, 0f);
        }

        LimiteEscenario limite = Object.FindAnyObjectByType<LimiteEscenario>();
        if (limite != null)
        {
            SerializedObject so = new SerializedObject(limite);
            SerializedProperty prop = so.FindProperty("limites");
            if (prop != null)
            {
                prop.boundsValue = new Bounds(new Vector3(36f, 8f, 10.5f), new Vector3(96f, 30f, 40f));
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(limite);
            }
        }
    }

    // =========================================================================
    // UTILIDADES DE MUROS, VENTANAS, PUERTA CORREDIZA, PILARES Y BANCAS
    // =====================================================================

    static void CrearMuroHorizontal(string nombre, Transform padre, float x1, float x2, float z, Material mat)
    {
        float largo = Mathf.Abs(x2 - x1);
        if (largo < 0.02f) return;
        CrearCaja(nombre, padre,
            new Vector3((x1 + x2) * 0.5f, AlturaPiso * 0.5f, z),
            new Vector3(largo + GrosorPared, AlturaPiso, GrosorPared),
            mat);
    }

    static void CrearMuroVertical(string nombre, Transform padre, float x, float z1, float z2, Material mat)
    {
        float largo = Mathf.Abs(z2 - z1);
        if (largo < 0.02f) return;
        CrearCaja(nombre, padre,
            new Vector3(x, AlturaPiso * 0.5f, (z1 + z2) * 0.5f),
            new Vector3(GrosorPared, AlturaPiso, largo + GrosorPared),
            mat);
    }

    static void CrearMuroHorizontalConPuerta(string nombre, Transform padre, float x1, float x2, float z, float puertaX1, float puertaX2, Material mat, Material matMarco)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        if (puertaX1 > x1 + 0.02f)
            CrearMuroHorizontal(nombre + "_Izq", grupo.transform, x1, puertaX1, z, mat);
        if (x2 > puertaX2 + 0.02f)
            CrearMuroHorizontal(nombre + "_Der", grupo.transform, puertaX2, x2, z, mat);

        float altoDintel = AlturaPiso - AlturaPuerta;
        CrearCaja(nombre + "_Dintel", grupo.transform,
            new Vector3((puertaX1 + puertaX2) * 0.5f, AlturaPuerta + altoDintel * 0.5f, z),
            new Vector3(puertaX2 - puertaX1, altoDintel, GrosorPared),
            mat);

        CrearCaja(nombre + "_Marco_Top", grupo.transform,
            new Vector3((puertaX1 + puertaX2) * 0.5f, AlturaPuerta - 0.03f, z),
            new Vector3(puertaX2 - puertaX1, 0.06f, GrosorPared + 0.04f),
            matMarco);
    }

    static void CrearMuroVerticalConPuerta(string nombre, Transform padre, float x, float z1, float z2, float puertaZ1, float puertaZ2, Material mat, Material matMarco)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        if (puertaZ1 > z1 + 0.02f)
            CrearMuroVertical(nombre + "_Sur", grupo.transform, x, z1, puertaZ1, mat);
        if (z2 > puertaZ2 + 0.02f)
            CrearMuroVertical(nombre + "_Norte", grupo.transform, x, puertaZ2, z2, mat);

        float altoDintel = AlturaPiso - AlturaPuerta;
        CrearCaja(nombre + "_Dintel", grupo.transform,
            new Vector3(x, AlturaPuerta + altoDintel * 0.5f, (puertaZ1 + puertaZ2) * 0.5f),
            new Vector3(GrosorPared, altoDintel, puertaZ2 - puertaZ1),
            mat);

        CrearCaja(nombre + "_Marco_Top", grupo.transform,
            new Vector3(x, AlturaPuerta - 0.03f, (puertaZ1 + puertaZ2) * 0.5f),
            new Vector3(GrosorPared + 0.04f, 0.06f, puertaZ2 - puertaZ1),
            matMarco);
    }

    static void CrearMuroHorizontalConVentana(string nombre, Transform padre, float x1, float x2, float z, float ventX1, float ventX2, Material mat, Material matMarco, Material matVidrio)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        if (ventX1 > x1 + 0.02f)
            CrearMuroHorizontal(nombre + "_Izq", grupo.transform, x1, ventX1, z, mat);
        if (x2 > ventX2 + 0.02f)
            CrearMuroHorizontal(nombre + "_Der", grupo.transform, ventX2, x2, z, mat);

        float anchoVent = ventX2 - ventX1;
        float centroX = (ventX1 + ventX2) * 0.5f;
        float altoVent = AlturaSuperiorVentana - AlturaAntepechoVentana;

        // Antepecho inferior y dintel superior
        CrearCaja(nombre + "_Antepecho", grupo.transform,
            new Vector3(centroX, AlturaAntepechoVentana * 0.5f, z),
            new Vector3(anchoVent, AlturaAntepechoVentana, GrosorPared), mat);
        CrearCaja(nombre + "_Dintel", grupo.transform,
            new Vector3(centroX, AlturaSuperiorVentana + (AlturaPiso - AlturaSuperiorVentana) * 0.5f, z),
            new Vector3(anchoVent, AlturaPiso - AlturaSuperiorVentana, GrosorPared), mat);

        // Marco y cristal de ventana
        CrearCaja(nombre + "_Marco_Inf", grupo.transform,
            new Vector3(centroX, AlturaAntepechoVentana + 0.03f, z),
            new Vector3(anchoVent, 0.06f, GrosorPared + 0.04f), matMarco);
        CrearCaja(nombre + "_Marco_Sup", grupo.transform,
            new Vector3(centroX, AlturaSuperiorVentana - 0.03f, z),
            new Vector3(anchoVent, 0.06f, GrosorPared + 0.04f), matMarco);
        CrearCaja(nombre + "_Vidrio", grupo.transform,
            new Vector3(centroX, AlturaAntepechoVentana + altoVent * 0.5f, z),
            new Vector3(anchoVent - 0.08f, altoVent - 0.08f, 0.04f), matVidrio);
    }

    static void CrearPuertaCorredizaVidrio(string nombre, Transform padre, float x, float z1, float z2, float puertaZ1, float puertaZ2, Material mat, Material matMarco, Material matVidrio)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        if (puertaZ1 > z1 + 0.02f)
            CrearMuroVertical(nombre + "_Sur", grupo.transform, x, z1, puertaZ1, mat);
        if (z2 > puertaZ2 + 0.02f)
            CrearMuroVertical(nombre + "_Norte", grupo.transform, x, puertaZ2, z2, mat);

        float anchoPuerta = puertaZ2 - puertaZ1;
        float centroZ = (puertaZ1 + puertaZ2) * 0.5f;
        float altoDintel = AlturaPiso - AlturaPuerta;

        CrearCaja(nombre + "_Dintel", grupo.transform,
            new Vector3(x, AlturaPuerta + altoDintel * 0.5f, centroZ),
            new Vector3(GrosorPared, altoDintel, anchoPuerta), mat);

        // Riel superior
        CrearCaja(nombre + "_Riel", grupo.transform,
            new Vector3(x, AlturaPuerta - 0.04f, centroZ),
            new Vector3(GrosorPared + 0.06f, 0.08f, anchoPuerta), matMarco);

        // Dos hojas de vidrio corredizas abiertas en los extremos para permitir el paso del jugador
        float anchoHoja = anchoPuerta * 0.28f;
        GameObject hojaSur = CrearCaja(nombre + "_HojaVidrio_Sur", grupo.transform,
            new Vector3(x - 0.03f, AlturaPuerta * 0.5f, puertaZ1 + anchoHoja * 0.5f),
            new Vector3(0.04f, AlturaPuerta - 0.08f, anchoHoja), matVidrio);
        GameObject hojaNorte = CrearCaja(nombre + "_HojaVidrio_Norte", grupo.transform,
            new Vector3(x + 0.03f, AlturaPuerta * 0.5f, puertaZ2 - anchoHoja * 0.5f),
            new Vector3(0.04f, AlturaPuerta - 0.08f, anchoHoja), matVidrio);

        // Mantener colisión solo en el paso cerrado, dejando libre el centro (~1.5m)
        if (hojaSur.TryGetComponent<Collider>(out var c1)) Object.DestroyImmediate(c1);
        if (hojaNorte.TryGetComponent<Collider>(out var c2)) Object.DestroyImmediate(c2);
    }

    static void CrearPilarCircular(string nombre, Transform padre, float x, float z, float diametro, float altura, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = new Vector3(x, altura * 0.5f, z);
        // En Unity, Cylinder tiene altura base = 2 y diámetro base = 1
        go.transform.localScale = new Vector3(diametro, altura * 0.5f, diametro);
        if (mat != null && go.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = mat;
    }

    static void CrearBancaMadera(string nombre, Transform padre, Vector3 posicionBase, Vector3 tamano, Material matMadera)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        grupo.transform.localPosition = posicionBase;

        // Tablero superior de la banca/silla de madera
        CrearCaja(nombre + "_Asiento", grupo.transform,
            new Vector3(0f, tamano.y - 0.05f, 0f),
            new Vector3(tamano.x, 0.10f, tamano.z), matMadera);

        // Patas de soporte en extremos y centro
        float xPata = tamano.x * 0.35f;
        float[] zPatas = { -tamano.z * 0.42f, 0f, tamano.z * 0.42f };
        for (int i = 0; i < zPatas.Length; i++)
        {
            CrearCaja($"{nombre}_PataIzq_{i}", grupo.transform,
                new Vector3(-xPata, (tamano.y - 0.10f) * 0.5f, zPatas[i]),
                new Vector3(0.12f, tamano.y - 0.10f, 0.18f), matMadera);
            CrearCaja($"{nombre}_PataDer_{i}", grupo.transform,
                new Vector3(xPata, (tamano.y - 0.10f) * 0.5f, zPatas[i]),
                new Vector3(0.12f, tamano.y - 0.10f, 0.18f), matMadera);
        }
    }

    static GameObject CrearGrupo(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        return go;
    }

    static GameObject CrearCaja(string nombre, Transform padre, Vector3 posicion, Vector3 escala, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = posicion;
        go.transform.localScale = escala;
        if (mat != null && go.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = mat;
        return go;
    }

    static GameObject InstanciarPrefab(string rutaPrefab, string nombre, Transform padre, Vector3 posicion, Quaternion rotacion)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(rutaPrefab);
        if (prefab == null)
        {
            Debug.LogWarning($"[Evacuaciones] No se encontró el prefab en {rutaPrefab}");
            return null;
        }

        GameObject instancia = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
        instancia.name = nombre;
        instancia.transform.localPosition = posicion;
        instancia.transform.localRotation = rotacion;
        return instancia;
    }

    static Light CrearLuz(string nombre, Transform padre, Vector3 posicion, Color color, float intensidad, float rango, bool encendida)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = posicion;
        Light luz = go.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = color;
        luz.intensity = intensidad;
        luz.range = rango;
        luz.enabled = encendida;
        return luz;
    }

    static void CrearEtiqueta(string nombre, Transform padre, string texto, Vector3 posicion, float rotacionY, float tamanoFuente = 4.0f)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = posicion;
        go.transform.localRotation = Quaternion.Euler(0f, rotacionY, 0f);

        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.text = texto;
        tmp.fontSize = tamanoFuente;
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

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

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

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");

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
