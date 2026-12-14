using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

/// <summary>
/// Genera el Segundo Piso (nivel sobre Planta Baja) dentro de Edificio_4Pisos/Segundo_Piso:
/// Terraza abierta a la izquierda con barrotes horizontales de madera sobre la zona ampliada,
/// puerta corrediza de vidrio al pasillo, escaleras y descanso, Dirección x2, Aulas 1..7 con
/// puertas de madera y ventanas, zona de sillas de madera, Baño M y Baño F, e integración de fuego.
/// </summary>
public static class ConstruirSegundoPiso
{
    const float AnchoTotal = 72.0f;
    const float FondoTotal = 21.0f;
    const float XInicioEdificio = 19.0f; // 0..19.0 es la Terraza sobre la ampliación de Planta Baja
    const float BaseY = 3.70f;           // Superficie superior de Losa_Techo_Piso2 (3.50 + 0.20)
    const float AlturaPiso = 3.50f;
    const float GrosorPared = 0.22f;
    const float GrosorPiso = 0.20f;
    const float AlturaPuerta = 2.35f;
    const float AlturaAntepechoVentana = 1.05f;
    const float AlturaSuperiorVentana = 2.55f;

    const string RutaMatPared = "Assets/Materiales/Mat_Pared.mat";
    const string RutaMatPiso = "Assets/Materiales/Mat_Piso.mat";
    const string RutaPrefabFuego = "Assets/Prefabs/Fuego.prefab";
    const string RutaPrefabAlarma = "Assets/Prefabs/Marcador_Alarma.prefab";
    const string RutaPrefabSalida = "Assets/Prefabs/Marcador_Salida.prefab";
    const string CarpetaMatEdificio = "Assets/Materiales/Edificio";

    [MenuItem("Evacuaciones/Construir Segundo Piso (Edificio 4 Pisos)")]
    public static void Construir()
    {
        if (!EditorUtility.DisplayDialog(
            "Construir Segundo Piso",
            "Se creará/actualizará 'Edificio_4Pisos/Segundo_Piso' encima de Planta Baja, con la Terraza a la izquierda, Puerta Corrediza de Vidrio, Escaleras/Descanso, Dirección, Aulas 1 a 7, Baño M/F y focos de incendio.",
            "Construir",
            "Cancelar"))
        {
            return;
        }

        EjecutarConstruccion(true);
    }

    public static void EjecutarConstruccion(bool mostrarDialogo = false)
    {
        GameObject raizEdificio = GameObject.Find("Edificio_4Pisos");
        if (raizEdificio == null)
        {
            raizEdificio = new GameObject("Edificio_4Pisos");
            Undo.RegisterCreatedObjectUndo(raizEdificio, "Crear Edificio_4Pisos");
        }

        Transform pisoExistente = raizEdificio.transform.Find("Segundo_Piso");
        if (pisoExistente != null)
        {
            Undo.DestroyObjectImmediate(pisoExistente.gameObject);
        }

        Material matPared = AssetDatabase.LoadAssetAtPath<Material>(RutaMatPared);
        Material matPiso = AssetDatabase.LoadAssetAtPath<Material>(RutaMatPiso);
        Material matEscalera = ObtenerOCrearMaterial("Mat_Escalera", new Color(0.58f, 0.58f, 0.60f));
        Material matBarandal = ObtenerOCrearMaterial("Mat_Barandal", new Color(0.22f, 0.24f, 0.27f));
        Material matMarco = ObtenerOCrearMaterial("Mat_Marco", new Color(0.25f, 0.25f, 0.28f));
        Material matMadera = ObtenerOCrearMaterial("Mat_Mobiliario_Madera", new Color(0.55f, 0.37f, 0.21f));
        Material matBarroteNaranja = ObtenerOCrearMaterial("Mat_Barrote_Terraza", new Color(0.76f, 0.42f, 0.16f));
        Material matPuertaMadera = ObtenerOCrearMaterial("Mat_Puerta_Madera", new Color(0.82f, 0.64f, 0.22f));
        Material matTecho = ObtenerOCrearMaterial("Mat_Techo", new Color(0.86f, 0.86f, 0.88f));
        Material matVidrioVentana = ObtenerOCrearMaterialVidrio("Mat_Vidrio_Ventana", new Color(0.60f, 0.50f, 0.85f, 0.42f));
        Material matVidrioCorrediza = ObtenerOCrearMaterialVidrio("Mat_Vidrio_PuertaCorrediza", new Color(0.45f, 0.78f, 0.96f, 0.48f));

        if (matPared == null) matPared = ObtenerOCrearMaterial("Mat_Pared_Fallback", new Color(0.88f, 0.87f, 0.84f));
        if (matPiso == null) matPiso = ObtenerOCrearMaterial("Mat_Piso_Fallback", new Color(0.68f, 0.68f, 0.66f));

        GameObject segundoPiso = CrearGrupo("Segundo_Piso", raizEdificio.transform, new Vector3(0f, BaseY, 0f));
        GameObject grupoEstructura = CrearGrupo("Estructura", segundoPiso.transform);
        GameObject grupoExteriores = CrearGrupo("Muros_Exteriores", grupoEstructura.transform);
        GameObject grupoInteriores = CrearGrupo("Muros_Interiores", grupoEstructura.transform);
        GameObject grupoTerraza = CrearGrupo("Terraza_Azotea", segundoPiso.transform);
        GameObject grupoEscaleras = CrearGrupo("Escaleras_Descanso", segundoPiso.transform);
        GameObject grupoEtiquetas = CrearGrupo("Etiquetas_Ambientes", segundoPiso.transform);
        GameObject grupoMobiliario = CrearGrupo("Mobiliario_Basico", segundoPiso.transform);
        GameObject grupoEmergencia = CrearGrupo("Emergencia_SegundoPiso", segundoPiso.transform);

        // =====================================================================
        // 1. TERRAZA / AZOTEA IZQUIERDA (X: 0..19.0, Z: 0..21.0)
        //    Encima de la ampliación de Planta Baja, sin techo, con barrotes
        //    horizontales de madera y 5 sillas/bancas largas de madera.
        // =====================================================================
        // Piso visual de terraza (ligera capa sobre Losa_Techo_Piso2)
        CrearCaja("Piso_Terraza", grupoTerraza.transform,
            new Vector3(XInicioEdificio * 0.5f, 0.01f, FondoTotal * 0.5f),
            new Vector3(XInicioEdificio - 0.1f, 0.02f, FondoTotal - 0.1f), matEscalera);

        // Barandales horizontales de madera alrededor de toda la terraza
        CrearBarandalMaderaHorizontal("Barrote_Terraza_Oeste", grupoTerraza.transform,
            new Vector3(0.15f, 0f, 0.15f), new Vector3(0.15f, 0f, FondoTotal - 0.15f), matBarroteNaranja);
        CrearBarandalMaderaHorizontal("Barrote_Terraza_Norte", grupoTerraza.transform,
            new Vector3(0.15f, 0f, FondoTotal - 0.15f), new Vector3(XInicioEdificio - 0.15f, 0f, FondoTotal - 0.15f), matBarroteNaranja);
        CrearBarandalMaderaHorizontal("Barrote_Terraza_Sur", grupoTerraza.transform,
            new Vector3(0.15f, 0f, 0.15f), new Vector3(XInicioEdificio - 0.15f, 0f, 0.15f), matBarroteNaranja);

        // 5 bancas de madera en la terraza (3 arriba, 2 abajo como en el plano)
        CrearBancaMadera("Silla_Terraza_Sup_1", grupoTerraza.transform, new Vector3(2.2f, 0f, 16.5f), new Vector3(1.5f, 0.55f, 7.2f), matMadera);
        CrearBancaMadera("Silla_Terraza_Sup_2", grupoTerraza.transform, new Vector3(9.2f, 0f, 16.5f), new Vector3(1.5f, 0.55f, 7.2f), matMadera);
        CrearBancaMadera("Silla_Terraza_Sup_3", grupoTerraza.transform, new Vector3(16.6f, 0f, 16.5f), new Vector3(1.5f, 0.55f, 7.2f), matMadera);
        CrearBancaMadera("Silla_Terraza_Inf_1", grupoTerraza.transform, new Vector3(2.2f, 0f, 4.6f), new Vector3(1.5f, 0.55f, 7.6f), matMadera);
        CrearBancaMadera("Silla_Terraza_Inf_2", grupoTerraza.transform, new Vector3(16.6f, 0f, 4.6f), new Vector3(1.5f, 0.55f, 7.6f), matMadera);

        // =====================================================================
        // 2. MUROS EXTERIORES DEL CUERPO CERRADO (X: 19.0..72.0, Z: 0..21.0)
        // =====================================================================
        // Oeste (X = 19.0): separa la Terraza del interior
        // Tramo Norte (Escaleras/Descanso): Z = 11.4..21.0
        CrearMuroVertical("Muro_Ext_Oeste_Escaleras", grupoExteriores.transform, 19.0f, 11.4f, FondoTotal, matPared);
        // Pasillo hacia la Terraza (Z = 7.4..11.4): PUERTA CORREDIZA DE VIDRIO
        CrearPuertaCorredizaVidrio("Puerta_Corrediza_Terraza", grupoExteriores.transform, 19.0f, 7.4f, 11.4f, 7.8f, 11.0f, matPared, matMarco, matVidrioCorrediza);
        // Tramo Sur (Dirección): Z = 0..7.4
        CrearMuroVertical("Muro_Ext_Oeste_Direccion", grupoExteriores.transform, 19.0f, 0f, 7.4f, matPared);

        // Este (X = 72.0): completo cerrando Baño M, Pasillo y Baño F
        CrearMuroVertical("Muro_Ext_Este_Piso2", grupoExteriores.transform, AnchoTotal, 0f, FondoTotal, matPared);

        // Norte (Z = 21.0): Descanso/Escaleras + Aulas 1, 3, 5 + Zona sillas (2 ventanas) + Baño M
        CrearMuroHorizontal("Muro_Ext_Norte_Descanso", grupoExteriores.transform, 19.0f, 31.2f, FondoTotal, matPared);
        CrearMuroHorizontalConVentana("Muro_Ext_Norte_Aula1", grupoExteriores.transform, 31.2f, 39.0f, FondoTotal, 33.4f, 36.8f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Ext_Norte_Aula3", grupoExteriores.transform, 39.0f, 47.0f, FondoTotal, 41.3f, 44.7f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Ext_Norte_Aula5", grupoExteriores.transform, 47.0f, 56.0f, FondoTotal, 49.6f, 53.4f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConDosVentanas("Muro_Ext_Norte_ZonaSillas", grupoExteriores.transform, 56.0f, 66.2f, FondoTotal, 57.6f, 60.2f, 62.0f, 64.6f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Ext_Norte_BanoM", grupoExteriores.transform, 66.2f, AnchoTotal, FondoTotal, 68.3f, 69.9f, matPared, matMarco, matVidrioVentana);

        // Sur (Z = 0.0): Dirección x2 + Aulas 2, 4, 6, 7 + Baño F (todos con ventanas moradas)
        CrearMuroHorizontalConVentana("Muro_Ext_Sur_Direccion1", grupoExteriores.transform, 19.0f, 26.2f, 0f, 21.2f, 24.0f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Ext_Sur_Direccion2", grupoExteriores.transform, 26.2f, 34.0f, 0f, 28.4f, 31.6f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Ext_Sur_Aula2", grupoExteriores.transform, 34.0f, 41.8f, 0f, 36.2f, 39.6f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Ext_Sur_Aula4", grupoExteriores.transform, 41.8f, 49.6f, 0f, 44.0f, 47.4f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Ext_Sur_Aula6", grupoExteriores.transform, 49.6f, 58.0f, 0f, 52.0f, 55.6f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Ext_Sur_Aula7", grupoExteriores.transform, 58.0f, 66.2f, 0f, 60.4f, 64.0f, matPared, matMarco, matVidrioVentana);
        CrearMuroHorizontalConVentana("Muro_Ext_Sur_BanoF", grupoExteriores.transform, 66.2f, AnchoTotal, 0f, 68.5f, 69.7f, matPared, matMarco, matVidrioVentana);

        // =====================================================================
        // 3. MUROS INTERIORES Y PUERTAS DE MADERA (PASILLO Z = 7.4..11.4)
        // =====================================================================

        // --- BLOQUE ESCALERAS / DESCANSO (X: 19.0..31.2, Z: 11.4..21.0) ---
        // Pared Sur hacia Pasillo: abierta en X = 23.6..25.2 para comunicar Descanso con Pasillo
        CrearMuroHorizontal("Muro_Escaleras_Sur_Izq", grupoInteriores.transform, 19.0f, 23.6f, 11.4f, matPared);
        CrearMuroHorizontal("Muro_Escaleras_Sur_Der", grupoInteriores.transform, 25.2f, 31.2f, 11.4f, matPared);
        CrearMuroVertical("Muro_Escaleras_Este", grupoInteriores.transform, 31.2f, 11.4f, FondoTotal, matPared);

        // --- AULA 1 (X: 31.2..39.0, Z: 11.4..21.0) ---
        CrearMuroHorizontalConPuerta("Muro_Aula1_Sur", grupoInteriores.transform, 31.2f, 39.0f, 11.4f, 36.2f, 37.6f, matPared, matMarco, matPuertaMadera, true);
        CrearMuroVertical("Muro_Aula1_Aula3_Divisor", grupoInteriores.transform, 39.0f, 11.4f, FondoTotal, matPared);

        // --- AULA 3 (X: 39.0..47.0, Z: 11.4..21.0) ---
        CrearMuroHorizontalConPuerta("Muro_Aula3_Sur", grupoInteriores.transform, 39.0f, 47.0f, 11.4f, 40.4f, 41.8f, matPared, matMarco, matPuertaMadera, true);
        CrearMuroVertical("Muro_Aula3_Aula5_Divisor", grupoInteriores.transform, 47.0f, 11.4f, FondoTotal, matPared);

        // --- AULA 5 (X: 47.0..56.0, Z: 11.4..21.0) ---
        CrearMuroHorizontalConPuerta("Muro_Aula5_Sur", grupoInteriores.transform, 47.0f, 56.0f, 11.4f, 53.6f, 55.0f, matPared, matMarco, matPuertaMadera, true);
        CrearMuroVertical("Muro_Aula5_Este", grupoInteriores.transform, 56.0f, 11.4f, FondoTotal, matPared);

        // --- ZONA SILLAS DE MADERA (X: 56.0..66.2, Z: 11.4..21.0): ABIERTA AL PASILLO ---

        // --- BAÑO M (X: 66.2..72.0, Z: 11.4..21.0) ---
        CrearMuroVertical("Muro_BanoM_Oeste", grupoInteriores.transform, 66.2f, 11.4f, FondoTotal, matPared);
        CrearMuroHorizontalConPuerta("Muro_BanoM_Sur", grupoInteriores.transform, 66.2f, AnchoTotal, 11.4f, 68.2f, 69.6f, matPared, matMarco, matPuertaMadera, true);

        // --- FILA SUR: DIRECCIÓN x2, AULAS 2, 4, 6, 7 Y BAÑO F (Z: 0..7.4) ---
        CrearMuroHorizontalConPuerta("Muro_Direccion1_Norte", grupoInteriores.transform, 19.0f, 26.2f, 7.4f, 24.0f, 25.3f, matPared, matMarco, matPuertaMadera, false);
        CrearMuroVertical("Muro_Dir1_Dir2_Divisor", grupoInteriores.transform, 26.2f, 0f, 7.4f, matPared);

        CrearMuroHorizontalConPuerta("Muro_Direccion2_Norte", grupoInteriores.transform, 26.2f, 34.0f, 7.4f, 31.2f, 32.5f, matPared, matMarco, matPuertaMadera, false);
        CrearMuroVertical("Muro_Dir2_Aula2_Divisor", grupoInteriores.transform, 34.0f, 0f, 7.4f, matPared);

        CrearMuroHorizontalConPuerta("Muro_Aula2_Norte", grupoInteriores.transform, 34.0f, 41.8f, 7.4f, 39.2f, 40.6f, matPared, matMarco, matPuertaMadera, false);
        CrearMuroVertical("Muro_Aula2_Aula4_Divisor", grupoInteriores.transform, 41.8f, 0f, 7.4f, matPared);

        CrearMuroHorizontalConPuerta("Muro_Aula4_Norte", grupoInteriores.transform, 41.8f, 49.6f, 7.4f, 43.2f, 44.6f, matPared, matMarco, matPuertaMadera, false);
        CrearMuroVertical("Muro_Aula4_Aula6_Divisor", grupoInteriores.transform, 49.6f, 0f, 7.4f, matPared);

        CrearMuroHorizontalConPuerta("Muro_Aula6_Norte", grupoInteriores.transform, 49.6f, 58.0f, 7.4f, 55.6f, 57.0f, matPared, matMarco, matPuertaMadera, false);
        CrearMuroVertical("Muro_Aula6_Aula7_Divisor", grupoInteriores.transform, 58.0f, 0f, 7.4f, matPared);

        CrearMuroHorizontalConPuerta("Muro_Aula7_Norte", grupoInteriores.transform, 58.0f, 66.2f, 7.4f, 59.4f, 60.8f, matPared, matMarco, matPuertaMadera, false);
        CrearMuroVertical("Muro_Aula7_BanoF_Divisor", grupoInteriores.transform, 66.2f, 0f, 7.4f, matPared);

        CrearMuroHorizontalConPuerta("Muro_BanoF_Norte", grupoInteriores.transform, 66.2f, AnchoTotal, 7.4f, 68.2f, 69.6f, matPared, matMarco, matPuertaMadera, false);

        // =====================================================================
        // 4. ESCALERAS Y DESCANSO CONECTADOS CON PLANTA BAJA Y LISTOS PARA PISO 3
        // =====================================================================
        // Empalme suave de llegada desde Planta Baja (X: 25.2..30.6, Z: 19.3..21.0)
        CrearCaja("Descanso_Llegada_PB", grupoEscaleras.transform,
            new Vector3(27.9f, -0.1f, 20.15f),
            new Vector3(5.3f, 0.2f, 1.7f), matEscalera);

        // Barandal alrededor del hueco que baja a Planta Baja (X: 25.2..30.6, Z: 14.4..19.3)
        CrearBarandalMetalico("Barandal_HuecoPB_Oeste", grupoEscaleras.transform,
            new Vector3(25.25f, 0f, 14.4f), new Vector3(25.25f, 0f, 19.3f), matBarandal);
        CrearBarandalMetalico("Barandal_HuecoPB_Sur", grupoEscaleras.transform,
            new Vector3(25.25f, 0f, 14.4f), new Vector3(30.6f, 0f, 14.4f), matBarandal);
        CrearBarandalMetalico("Barandal_HuecoPB_Este", grupoEscaleras.transform,
            new Vector3(30.6f, 0f, 14.4f), new Vector3(30.6f, 0f, 19.3f), matBarandal);

        // Escalera de subida hacia el 3er Piso (lado oeste del cubo: X: 19.12..23.5, Z: 12.6..18.0)
        ConstruirEscalerasSubida(grupoEscaleras.transform, 19.15f, 23.45f, 12.6f, 17.8f, AlturaPiso, matEscalera, matBarandal);

        // =====================================================================
        // 5. LOSA DE TECHO (PISO 3) SOLO SOBRE CUERPO CERRADO (NO SOBRE TERRAZA)
        //    Deja abierto el hueco de la escalera que sube al 3er piso (X: 19.0..23.6, Z: 12.6..17.8)
        // =====================================================================
        GameObject grupoTecho = CrearGrupo("Losa_Techo_Piso3", grupoEstructura.transform);
        float yTecho = AlturaPiso + GrosorPiso * 0.5f;

        // Franja Sur completa del cuerpo cerrado (X: 19.0..72.0, Z: 0..12.6)
        CrearCaja("Losa_P3_Sur", grupoTecho.transform,
            new Vector3((XInicioEdificio + AnchoTotal) * 0.5f, yTecho, 6.3f),
            new Vector3(AnchoTotal - XInicioEdificio, GrosorPiso, 12.6f), matTecho);

        // Franja Norte detrás de la escalera de subida (X: 19.0..23.6, Z: 17.8..21.0)
        CrearCaja("Losa_P3_Norte_Descanso", grupoTecho.transform,
            new Vector3(21.3f, yTecho, 19.4f),
            new Vector3(4.6f, GrosorPiso, 3.2f), matTecho);

        // Franja Norte Este completa (X: 23.6..72.0, Z: 12.6..21.0)
        CrearCaja("Losa_P3_Norte_Este", grupoTecho.transform,
            new Vector3((23.6f + AnchoTotal) * 0.5f, yTecho, 16.8f),
            new Vector3(AnchoTotal - 23.6f, GrosorPiso, 8.4f), matTecho);

        // =====================================================================
        // 6. MOBILIARIO: 3 BANCAS DE MADERA JUNTO A BAÑO M Y MESAS EN AULAS
        // =====================================================================
        CrearBancaMadera("Silla_Madera_P2_1", grupoMobiliario.transform, new Vector3(57.8f, 0f, 16.4f), new Vector3(1.5f, 0.55f, 6.8f), matMadera);
        CrearBancaMadera("Silla_Madera_P2_2", grupoMobiliario.transform, new Vector3(61.1f, 0f, 16.4f), new Vector3(1.5f, 0.55f, 6.8f), matMadera);
        CrearBancaMadera("Silla_Madera_P2_3", grupoMobiliario.transform, new Vector3(64.4f, 0f, 16.4f), new Vector3(1.5f, 0.55f, 6.8f), matMadera);

        // Mesas de referencia en Dirección y Aulas
        CrearCaja("Escritorio_Direccion_1", grupoMobiliario.transform, new Vector3(22.6f, 0.4f, 3.2f), new Vector3(2.2f, 0.8f, 1.0f), matMadera);
        CrearCaja("Escritorio_Direccion_2", grupoMobiliario.transform, new Vector3(30.0f, 0.4f, 3.2f), new Vector3(2.2f, 0.8f, 1.0f), matMadera);
        CrearCaja("Mesa_Aula1", grupoMobiliario.transform, new Vector3(35.1f, 0.4f, 16.2f), new Vector3(2.4f, 0.8f, 1.1f), matMadera);
        CrearCaja("Mesa_Aula2", grupoMobiliario.transform, new Vector3(37.9f, 0.4f, 3.6f), new Vector3(2.4f, 0.8f, 1.1f), matMadera);
        CrearCaja("Mesa_Aula3", grupoMobiliario.transform, new Vector3(43.0f, 0.4f, 16.2f), new Vector3(2.4f, 0.8f, 1.1f), matMadera);
        CrearCaja("Mesa_Aula4", grupoMobiliario.transform, new Vector3(45.7f, 0.4f, 3.6f), new Vector3(2.4f, 0.8f, 1.1f), matMadera);
        CrearCaja("Mesa_Aula5", grupoMobiliario.transform, new Vector3(51.5f, 0.4f, 16.2f), new Vector3(2.4f, 0.8f, 1.1f), matMadera);
        CrearCaja("Mesa_Aula6", grupoMobiliario.transform, new Vector3(53.8f, 0.4f, 3.6f), new Vector3(2.4f, 0.8f, 1.1f), matMadera);
        CrearCaja("Mesa_Aula7", grupoMobiliario.transform, new Vector3(62.1f, 0.4f, 3.6f), new Vector3(2.4f, 0.8f, 1.1f), matMadera);

        // =====================================================================
        // 7. ETIQUETAS 3D DE AMBIENTES
        // =====================================================================
        CrearEtiqueta("Label_Terraza", grupoEtiquetas.transform, "TERRAZA / AZOTEA", new Vector3(9.5f, 2.5f, 10.5f), 0f);
        CrearEtiqueta("Label_PuertaCorrediza_P2", grupoEtiquetas.transform, "PUERTA CORREDIZA", new Vector3(19.4f, 2.75f, 9.4f), -90f, 3.0f);
        CrearEtiqueta("Label_Descanso", grupoEtiquetas.transform, "DESCANSO ↓", new Vector3(27.5f, 2.8f, 19.2f), 0f);
        CrearEtiqueta("Label_Escaleras_P2", grupoEtiquetas.transform, "ESCALERAS", new Vector3(21.3f, 2.8f, 12.2f), 0f);
        CrearEtiqueta("Label_Pasillo", grupoEtiquetas.transform, "PASILLO", new Vector3(45.0f, 2.8f, 9.4f), 0f);
        CrearEtiqueta("Label_Direccion_1", grupoEtiquetas.transform, "DIRECCION", new Vector3(22.6f, 2.8f, 4.0f), 180f);
        CrearEtiqueta("Label_Direccion_2", grupoEtiquetas.transform, "DIRECCION", new Vector3(30.1f, 2.8f, 4.0f), 180f);
        CrearEtiqueta("Label_Aula1", grupoEtiquetas.transform, "AULA 1", new Vector3(35.1f, 2.8f, 16.2f), 0f);
        CrearEtiqueta("Label_Aula2", grupoEtiquetas.transform, "AULA 2", new Vector3(37.9f, 2.8f, 3.7f), 180f);
        CrearEtiqueta("Label_Aula3", grupoEtiquetas.transform, "AULA 3", new Vector3(43.0f, 2.8f, 16.2f), 0f);
        CrearEtiqueta("Label_Aula4", grupoEtiquetas.transform, "AULA 4", new Vector3(45.7f, 2.8f, 3.7f), 180f);
        CrearEtiqueta("Label_Aula5", grupoEtiquetas.transform, "AULA 5", new Vector3(51.5f, 2.8f, 16.2f), 0f);
        CrearEtiqueta("Label_Aula6", grupoEtiquetas.transform, "AULA 6", new Vector3(53.8f, 2.8f, 3.7f), 180f);
        CrearEtiqueta("Label_Aula7", grupoEtiquetas.transform, "AULA 7", new Vector3(62.1f, 2.8f, 3.7f), 180f);
        CrearEtiqueta("Label_BanoM", grupoEtiquetas.transform, "BAÑO M", new Vector3(69.1f, 2.8f, 16.2f), 0f);
        CrearEtiqueta("Label_BanoF", grupoEtiquetas.transform, "BAÑO F", new Vector3(69.1f, 2.8f, 3.7f), 180f);

        // =====================================================================
        // 8. TEMÁTICA DE INCENDIO EN SEGUNDO PISO (FUEGOS, ALARMAS, SALIDAS, LUCES)
        // =====================================================================
        List<Fuego> fuegosP2 = new List<Fuego>();
        List<Light> lucesAlarmaP2 = new List<Light>();

        Vector3[] posicionesFuego = new Vector3[]
        {
            new Vector3(43.0f, 0f, 15.0f),  // Aula 3
            new Vector3(53.8f, 0f, 4.5f),   // Aula 6
            new Vector3(61.1f, 0f, 12.6f),  // Zona sillas de madera
            new Vector3(35.0f, 0f, 9.4f)    // Pasillo central
        };

        for (int i = 0; i < posicionesFuego.Length; i++)
        {
            GameObject fuegoObj = InstanciarPrefab(RutaPrefabFuego, $"Fuego_P2_{i + 1}", grupoEmergencia.transform, posicionesFuego[i], Quaternion.identity);
            if (fuegoObj != null && fuegoObj.TryGetComponent<Fuego>(out var compFuego))
            {
                fuegosP2.Add(compFuego);
            }
        }

        // Marcadores de alarma y salida
        InstanciarPrefab(RutaPrefabAlarma, "Marcador_Alarma_P2_Pasillo", grupoEmergencia.transform, new Vector3(31.35f, 1.45f, 11.25f), Quaternion.identity);
        InstanciarPrefab(RutaPrefabAlarma, "Marcador_Alarma_P2_Este", grupoEmergencia.transform, new Vector3(66.05f, 1.45f, 11.25f), Quaternion.identity);
        InstanciarPrefab(RutaPrefabSalida, "Marcador_Salida_P2_Escaleras", grupoEmergencia.transform, new Vector3(24.4f, 2.75f, 11.4f), Quaternion.identity);
        InstanciarPrefab(RutaPrefabSalida, "Marcador_Salida_P2_Terraza", grupoEmergencia.transform, new Vector3(19.2f, 2.75f, 9.4f), Quaternion.Euler(0f, 90f, 0f));

        // Iluminación interior y luces rojas de alarma
        Vector3[] posLucesAmbiente = new Vector3[]
        {
            new Vector3(27.0f, 3.1f, 9.4f),
            new Vector3(42.0f, 3.1f, 9.4f),
            new Vector3(58.0f, 3.1f, 9.4f),
            new Vector3(61.1f, 3.1f, 16.4f),
            new Vector3(35.1f, 3.1f, 16.2f),
            new Vector3(51.5f, 3.1f, 16.2f),
            new Vector3(37.9f, 3.1f, 3.7f),
            new Vector3(53.8f, 3.1f, 3.7f)
        };
        GameObject grupoLucesAmbiente = CrearGrupo("Iluminacion_Interior_P2", segundoPiso.transform);
        for (int i = 0; i < posLucesAmbiente.Length; i++)
        {
            CrearLuz($"Luz_P2_{i + 1}", grupoLucesAmbiente.transform, posLucesAmbiente[i], new Color(1f, 0.96f, 0.88f), 1.4f, 16f, true);
        }

        Vector3[] posLucesAlarma = new Vector3[]
        {
            new Vector3(25.0f, 3.1f, 9.4f),
            new Vector3(41.0f, 3.1f, 9.4f),
            new Vector3(57.0f, 3.1f, 9.4f),
            new Vector3(63.0f, 3.1f, 13.0f)
        };
        for (int i = 0; i < posLucesAlarma.Length; i++)
        {
            lucesAlarmaP2.Add(CrearLuz($"LuzAlarma_P2_{i + 1}", grupoEmergencia.transform, posLucesAlarma[i], Color.red, 0f, 16f, false));
        }

        // Conectar sin borrar los de Planta Baja
        IntegrarEmergenciaSegundoPiso(fuegosP2, lucesAlarmaP2);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = segundoPiso;

        Debug.Log("[Evacuaciones] Segundo Piso construido correctamente con Terraza, Dirección x2, Aulas 1..7, Baño M/F, " + fuegosP2.Count + " focos de fuego y " + lucesAlarmaP2.Count + " luces de alarma.");
        if (mostrarDialogo)
        {
            EditorUtility.DisplayDialog(
                "Segundo Piso Listo",
                "Se construyó 'Edificio_4Pisos/Segundo_Piso' encima de Planta Baja con la Terraza a la izquierda, Puerta Corrediza de Vidrio, Escaleras/Descanso, Dirección x2, Aulas 1..7, Baño M/F y focos de incendio.",
                "Entendido");
        }
    }

    static void ConstruirEscalerasSubida(Transform padre, float xMin, float xMax, float zInicio, float zFin, float altura, Material matEscalera, Material matBarandal)
    {
        float ancho = xMax - xMin;
        float centroX = (xMin + xMax) * 0.5f;
        float profundidadDescanso = 1.2f;
        float zFinTramo = zFin - profundidadDescanso;
        int numEscalones = 16;
        float huella = (zFinTramo - zInicio) / numEscalones;
        float contrahuella = altura / numEscalones;

        for (int i = 0; i < numEscalones; i++)
        {
            float yAlto = (i + 1) * contrahuella;
            float zCentro = zInicio + (i + 0.5f) * huella;
            CrearCaja($"Escalon_P2_{i + 1:00}", padre,
                new Vector3(centroX, yAlto * 0.5f, zCentro),
                new Vector3(ancho, yAlto, huella + 0.02f), matEscalera);
        }

        CrearCaja("Descanso_Superior_Piso3", padre,
            new Vector3(centroX, altura - 0.1f, zFinTramo + profundidadDescanso * 0.5f),
            new Vector3(ancho, 0.2f, profundidadDescanso), matEscalera);

        float longitudTramo = Vector3.Distance(new Vector3(0, 0, zInicio), new Vector3(0, altura, zFinTramo));
        float angulo = Mathf.Atan2(altura, zFinTramo - zInicio) * Mathf.Rad2Deg;

        for (int lado = 0; lado < 2; lado++)
        {
            float xBarandal = lado == 0 ? xMin + 0.08f : xMax - 0.08f;
            GameObject barandal = CrearCaja($"Barandal_Subida_{(lado == 0 ? "Oeste" : "Este")}", padre,
                new Vector3(xBarandal, altura * 0.5f + 0.9f, (zInicio + zFinTramo) * 0.5f),
                new Vector3(0.06f, 0.06f, longitudTramo), matBarandal);
            barandal.transform.localRotation = Quaternion.Euler(-angulo, 0f, 0f);
        }
    }

    static void IntegrarEmergenciaSegundoPiso(List<Fuego> fuegosP2, List<Light> lucesP2)
    {
        // Preservar luces de otros pisos (Planta Baja, etc.) y añadir las de Segundo Piso
        LucesAlarma lucesAlarma = Object.FindAnyObjectByType<LucesAlarma>();
        if (lucesAlarma != null)
        {
            SerializedObject soLuces = new SerializedObject(lucesAlarma);
            SerializedProperty propLuces = soLuces.FindProperty("luces");
            if (propLuces != null)
            {
                List<Light> combinadas = new List<Light>();
                for (int i = 0; i < propLuces.arraySize; i++)
                {
                    Light existente = propLuces.GetArrayElementAtIndex(i).objectReferenceValue as Light;
                    if (existente != null && !existente.name.StartsWith("LuzAlarma_P2_"))
                    {
                        combinadas.Add(existente);
                    }
                }
                combinadas.AddRange(lucesP2);

                propLuces.arraySize = combinadas.Count;
                for (int i = 0; i < combinadas.Count; i++)
                {
                    propLuces.GetArrayElementAtIndex(i).objectReferenceValue = combinadas[i];
                }
                soLuces.ApplyModifiedProperties();
                EditorUtility.SetDirty(lucesAlarma);
            }
        }

        // Preservar listeners existentes (Planta Baja, luces, humo) y añadir los nuevos fuegos de Piso 2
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
                        Object targetObj = calls.GetArrayElementAtIndex(i).FindPropertyRelative("m_Target")?.objectReferenceValue;
                        if (targetObj == null || (targetObj is Fuego f && f.name.StartsWith("Fuego_P2_")))
                        {
                            calls.DeleteArrayElementAtIndex(i);
                        }
                    }
                    soGestor.ApplyModifiedProperties();
                }

                var field = typeof(GestorEmergencia).GetField("alIniciarEmergencia",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field != null && field.GetValue(gestor) is UnityEvent evento)
                {
                    foreach (Fuego fuego in fuegosP2)
                    {
                        UnityEventTools.AddVoidPersistentListener(evento, fuego.Encender);
                    }
                    EditorUtility.SetDirty(gestor);
                }
            }
        }
    }

    // =========================================================================
    // UTILIDADES DE CONSTRUCCIÓN
    // =========================================================================

    static void CrearBarandalMaderaHorizontal(string nombre, Transform padre, Vector3 inicio, Vector3 fin, Material mat)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        float longitud = Vector3.Distance(inicio, fin);
        if (longitud < 0.1f) return;

        Vector3 dir = (fin - inicio).normalized;
        Quaternion rot = Quaternion.LookRotation(dir);
        float alturaBarandal = 1.15f;

        // Postes verticales cada ~2.5m
        int segmentos = Mathf.Max(1, Mathf.RoundToInt(longitud / 2.5f));
        for (int i = 0; i <= segmentos; i++)
        {
            float t = (float)i / segmentos;
            Vector3 p = Vector3.Lerp(inicio, fin, t);
            CrearCaja($"{nombre}_Poste_{i}", grupo.transform,
                new Vector3(p.x, alturaBarandal * 0.5f, p.z),
                new Vector3(0.10f, alturaBarandal, 0.10f), mat);
        }

        // 3 barrotes horizontales de madera
        float[] alturas = { 0.35f, 0.70f, 1.08f };
        for (int b = 0; b < alturas.Length; b++)
        {
            GameObject barrote = CrearCaja($"{nombre}_Barrote_{b + 1}", grupo.transform,
                new Vector3((inicio.x + fin.x) * 0.5f, alturas[b], (inicio.z + fin.z) * 0.5f),
                new Vector3(0.08f, 0.08f, longitud + 0.08f), mat);
            barrote.transform.localRotation = rot;
        }
    }

    static void CrearBarandalMetalico(string nombre, Transform padre, Vector3 inicio, Vector3 fin, Material mat)
    {
        CrearBarandalMaderaHorizontal(nombre, padre, inicio, fin, mat);
    }

    static void CrearMuroHorizontal(string nombre, Transform padre, float x1, float x2, float z, Material mat)
    {
        float largo = Mathf.Abs(x2 - x1);
        if (largo < 0.02f) return;
        CrearCaja(nombre, padre,
            new Vector3((x1 + x2) * 0.5f, AlturaPiso * 0.5f, z),
            new Vector3(largo + GrosorPared, AlturaPiso, GrosorPared), mat);
    }

    static void CrearMuroVertical(string nombre, Transform padre, float x, float z1, float z2, Material mat)
    {
        float largo = Mathf.Abs(z2 - z1);
        if (largo < 0.02f) return;
        CrearCaja(nombre, padre,
            new Vector3(x, AlturaPiso * 0.5f, (z1 + z2) * 0.5f),
            new Vector3(GrosorPared, AlturaPiso, largo + GrosorPared), mat);
    }

    static void CrearMuroHorizontalConPuerta(string nombre, Transform padre, float x1, float x2, float z, float puertaX1, float puertaX2, Material mat, Material matMarco, Material matPuertaMadera, bool abrirHaciaNorte)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        if (puertaX1 > x1 + 0.02f)
            CrearMuroHorizontal(nombre + "_Izq", grupo.transform, x1, puertaX1, z, mat);
        if (x2 > puertaX2 + 0.02f)
            CrearMuroHorizontal(nombre + "_Der", grupo.transform, puertaX2, x2, z, mat);

        float anchoPuerta = puertaX2 - puertaX1;
        float centroX = (puertaX1 + puertaX2) * 0.5f;
        float altoDintel = AlturaPiso - AlturaPuerta;

        CrearCaja(nombre + "_Dintel", grupo.transform,
            new Vector3(centroX, AlturaPuerta + altoDintel * 0.5f, z),
            new Vector3(anchoPuerta, altoDintel, GrosorPared), mat);

        CrearCaja(nombre + "_Marco_Top", grupo.transform,
            new Vector3(centroX, AlturaPuerta - 0.03f, z),
            new Vector3(anchoPuerta, 0.06f, GrosorPared + 0.04f), matMarco);

        // Hoja de puerta de madera abierta ~60° para verla visualmente sin bloquear el paso
        GameObject pivote = CrearGrupo(nombre + "_PuertaMadera_Pivote", grupo.transform, new Vector3(puertaX1 + 0.04f, 0f, z));
        float angulo = abrirHaciaNorte ? -62f : 62f;
        pivote.transform.localRotation = Quaternion.Euler(0f, angulo, 0f);
        GameObject hoja = CrearCaja(nombre + "_HojaMadera", pivote.transform,
            new Vector3(anchoPuerta * 0.48f, AlturaPuerta * 0.5f, 0f),
            new Vector3(anchoPuerta * 0.94f, AlturaPuerta - 0.06f, 0.05f), matPuertaMadera);
        if (hoja.TryGetComponent<Collider>(out var col)) Object.DestroyImmediate(col);
    }

    static void CrearMuroHorizontalConVentana(string nombre, Transform padre, float x1, float x2, float z, float ventX1, float ventX2, Material mat, Material matMarco, Material matVidrio)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        if (ventX1 > x1 + 0.02f)
            CrearMuroHorizontal(nombre + "_Izq", grupo.transform, x1, ventX1, z, mat);
        if (x2 > ventX2 + 0.02f)
            CrearMuroHorizontal(nombre + "_Der", grupo.transform, ventX2, x2, z, mat);

        AgregarTramoVentana(nombre, grupo.transform, ventX1, ventX2, z, mat, matMarco, matVidrio);
    }

    static void CrearMuroHorizontalConDosVentanas(string nombre, Transform padre, float x1, float x2, float z, float v1x1, float v1x2, float v2x1, float v2x2, Material mat, Material matMarco, Material matVidrio)
    {
        GameObject grupo = CrearGrupo(nombre, padre);
        CrearMuroHorizontal(nombre + "_Tramo1", grupo.transform, x1, v1x1, z, mat);
        CrearMuroHorizontal(nombre + "_Tramo2", grupo.transform, v1x2, v2x1, z, mat);
        CrearMuroHorizontal(nombre + "_Tramo3", grupo.transform, v2x2, x2, z, mat);

        AgregarTramoVentana(nombre + "_V1", grupo.transform, v1x1, v1x2, z, mat, matMarco, matVidrio);
        AgregarTramoVentana(nombre + "_V2", grupo.transform, v2x1, v2x2, z, mat, matMarco, matVidrio);
    }

    static void AgregarTramoVentana(string prefijo, Transform padre, float vx1, float vx2, float z, Material mat, Material matMarco, Material matVidrio)
    {
        float ancho = vx2 - vx1;
        float centroX = (vx1 + vx2) * 0.5f;
        float altoVent = AlturaSuperiorVentana - AlturaAntepechoVentana;

        CrearCaja(prefijo + "_Antepecho", padre,
            new Vector3(centroX, AlturaAntepechoVentana * 0.5f, z),
            new Vector3(ancho, AlturaAntepechoVentana, GrosorPared), mat);
        CrearCaja(prefijo + "_Dintel", padre,
            new Vector3(centroX, AlturaSuperiorVentana + (AlturaPiso - AlturaSuperiorVentana) * 0.5f, z),
            new Vector3(ancho, AlturaPiso - AlturaSuperiorVentana, GrosorPared), mat);
        CrearCaja(prefijo + "_MarcoInf", padre,
            new Vector3(centroX, AlturaAntepechoVentana + 0.03f, z),
            new Vector3(ancho, 0.06f, GrosorPared + 0.04f), matMarco);
        CrearCaja(prefijo + "_MarcoSup", padre,
            new Vector3(centroX, AlturaSuperiorVentana - 0.03f, z),
            new Vector3(ancho, 0.06f, GrosorPared + 0.04f), matMarco);
        CrearCaja(prefijo + "_Vidrio", padre,
            new Vector3(centroX, AlturaAntepechoVentana + altoVent * 0.5f, z),
            new Vector3(ancho - 0.08f, altoVent - 0.08f, 0.04f), matVidrio);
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
        CrearCaja(nombre + "_Riel", grupo.transform,
            new Vector3(x, AlturaPuerta - 0.04f, centroZ),
            new Vector3(GrosorPared + 0.06f, 0.08f, anchoPuerta), matMarco);

        float anchoHoja = anchoPuerta * 0.28f;
        GameObject hojaSur = CrearCaja(nombre + "_HojaVidrio_Sur", grupo.transform,
            new Vector3(x - 0.03f, AlturaPuerta * 0.5f, puertaZ1 + anchoHoja * 0.5f),
            new Vector3(0.04f, AlturaPuerta - 0.08f, anchoHoja), matVidrio);
        GameObject hojaNorte = CrearCaja(nombre + "_HojaVidrio_Norte", grupo.transform,
            new Vector3(x + 0.03f, AlturaPuerta * 0.5f, puertaZ2 - anchoHoja * 0.5f),
            new Vector3(0.04f, AlturaPuerta - 0.08f, anchoHoja), matVidrio);

        if (hojaSur.TryGetComponent<Collider>(out var c1)) Object.DestroyImmediate(c1);
        if (hojaNorte.TryGetComponent<Collider>(out var c2)) Object.DestroyImmediate(c2);
    }

    static void CrearBancaMadera(string nombre, Transform padre, Vector3 posicionBase, Vector3 tamano, Material matMadera)
    {
        GameObject grupo = CrearGrupo(nombre, padre, posicionBase);
        CrearCaja(nombre + "_Asiento", grupo.transform,
            new Vector3(0f, tamano.y - 0.05f, 0f),
            new Vector3(tamano.x, 0.10f, tamano.z), matMadera);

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

    static GameObject CrearGrupo(string nombre, Transform padre, Vector3? posLocal = null)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        if (posLocal.HasValue) go.transform.localPosition = posLocal.Value;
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
        if (prefab == null) return null;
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
