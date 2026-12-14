using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Genera el equipamiento interior realista del edificio:
/// - Aulas (Pisos 2 y 3): pizarra blanca, proyector, cortinas azules, ventilador, filas de mesas blancas con sillas azules y escritorio docente.
/// - Laboratorios (4to Piso): mesas largas de laboratorio, PCs de escritorio (case negro, monitor encendido, teclado), pizarra, proyector y cortinas azules.
/// - Salón Auditorio (4to Piso, ala oeste): entrada de vidrio con marco aluminio y puerta abierta, gabinete contra incendio, cortinas rojas, pantalla gigante, podio y filas de sillas azules con paleta.
/// </summary>
public static class MobiliarioEdificio
{
    const string CarpetaMat = "Assets/Materiales/Edificio";

    static Material matMesaBlanca, matSillaAzul, matMetalGris, matCortinaAzul, matCortinaRoja;
    static Material matPizarra, matProyeccion, matPcNegro, matPantallaEncendida, matAluminio, matRojoGabinete, matVidrioClaro;
    static Material matMacBlanco, matPantallaMac;

    public static void CargarMateriales()
    {
        matMesaBlanca = ObtenerOCrear("Mat_Mesa_Blanca", new Color(0.94f, 0.93f, 0.89f), 0f, 0.35f);
        matSillaAzul = ObtenerOCrear("Mat_Silla_Azul", new Color(0.08f, 0.32f, 0.78f), 0.05f, 0.5f);
        matMetalGris = ObtenerOCrear("Mat_Metal_Gris", new Color(0.62f, 0.64f, 0.67f), 0.65f, 0.55f);
        matCortinaAzul = ObtenerOCrear("Mat_Cortina_Azul", new Color(0.07f, 0.24f, 0.52f), 0f, 0.1f);
        matCortinaRoja = ObtenerOCrear("Mat_Cortina_Roja", new Color(0.68f, 0.09f, 0.11f), 0f, 0.1f);
        matPizarra = ObtenerOCrear("Mat_Pizarra_Blanca", new Color(0.97f, 0.98f, 0.99f), 0.05f, 0.75f);
        matProyeccion = ObtenerOCrear("Mat_Pantalla_Proyeccion", new Color(0.86f, 0.92f, 0.98f), 0f, 0.25f, new Color(0.18f, 0.28f, 0.42f));
        matPcNegro = ObtenerOCrear("Mat_PC_Negro", new Color(0.11f, 0.12f, 0.14f), 0.2f, 0.4f);
        matPantallaEncendida = ObtenerOCrear("Mat_Pantalla_Lab", new Color(0.10f, 0.48f, 0.82f), 0.1f, 0.65f, new Color(0.08f, 0.32f, 0.60f));
        matAluminio = ObtenerOCrear("Mat_Aluminio", new Color(0.76f, 0.78f, 0.80f), 0.75f, 0.7f);
        matRojoGabinete = ObtenerOCrear("Mat_Gabinete_Incendio", new Color(0.78f, 0.10f, 0.10f), 0.2f, 0.45f);
        matVidrioClaro = ObtenerOCrearVidrio("Mat_Vidrio_Auditorio", new Color(0.70f, 0.86f, 0.94f, 0.32f));
        matMacBlanco = ObtenerOCrear("Mat_iMac_Blanco", new Color(0.95f, 0.96f, 0.97f), 0.15f, 0.65f);
        matPantallaMac = ObtenerOCrear("Mat_iMac_Pantalla", new Color(0.18f, 0.55f, 0.86f), 0.1f, 0.75f, new Color(0.14f, 0.38f, 0.68f));
    }

    // =========================================================================
    // 1. AULAS DE PISOS 2 Y 3 (FOTOS 1 Y 2)
    //    Frente (pizarra + proyector) en el extremo opuesto a la puerta;
    //    las filas de pupitres terminan ANTES de la zona de la puerta.
    // =========================================================================
    public static void EquiparAula(Transform padre, string nombre, float xMin, float xMax, float zMin, float zMax, bool ventanaAlNorte, bool frenteEnXMin = true)
    {
        CargarMateriales();
        GameObject grupo = CrearGrupo($"Equip_{nombre}", padre);

        float anchoX = xMax - xMin;
        float fondoZ = zMax - zMin;
        float zCentro = (zMin + zMax) * 0.5f;

        // Frente del aula (pizarra + proyector) en xMin o xMax según dónde esté la puerta
        float xParedFrente = frenteEnXMin ? xMin + 0.16f : xMax - 0.16f;
        ConstruirFrenteClase(grupo.transform, xParedFrente, zCentro, fondoZ, frenteEnXMin);

        // Cortinas azules sobre la pared de ventana (Norte o Sur)
        float zCortina = ventanaAlNorte ? zMax - 0.18f : zMin + 0.18f;
        CrearCortina(grupo.transform, "Cortinas_Azules", new Vector3((xMin + xMax) * 0.5f, 1.80f, zCortina), anchoX - 1.4f, 2.30f, true, matCortinaAzul);

        // Ventilador de techo en el centro del aula
        CrearVentiladorTecho(grupo.transform, new Vector3((xMin + xMax) * 0.5f, 3.25f, zCentro));

        // Escritorio del docente cerca del frente, en el lado de las ventanas
        float zDocente = ventanaAlNorte ? zMax - 1.5f : zMin + 1.5f;
        float xDocente = frenteEnXMin ? xMin + 1.45f : xMax - 1.45f;
        float rotDocente = frenteEnXMin ? 90f : -90f;
        CrearPupitreConSilla(grupo.transform, "Escritorio_Docente", new Vector3(xDocente, 0f, zDocente), rotDocente, 1.25f, 0.65f);

        // Dejar libre la zona de entrada antes de la puerta (~2.45m desde la pared trasera)
        // y margen libre junto a la pared del pasillo donde abre la puerta
        float dirDesdeFrente = frenteEnXMin ? 1f : -1f;
        float xInicioFilas = frenteEnXMin ? xMin + 2.15f : xMax - 2.15f;
        float xFinFilas = frenteEnXMin ? xMax - 2.45f : xMin + 2.45f;
        float largoZonaPupitres = Mathf.Abs(xFinFilas - xInicioFilas);

        // Aulas largas (>= 10.5m) tenían 6-8 filas -> se quita 1 fila (5-6); aula corta (~8m) baja 1 fila (min 2)
        int filas = anchoX >= 10.2f
            ? Mathf.Max(6, Mathf.FloorToInt(largoZonaPupitres / 1.12f) + 1)
            : Mathf.Clamp(Mathf.FloorToInt(largoZonaPupitres / 1.25f) + 1, 2, 4);
        filas = Mathf.Clamp(filas - 1, 2, 7);
        float pasoX = filas > 1 ? largoZonaPupitres / (filas - 1) : 0f;

        // Margen mayor en el lado de la puerta (zMin si ventanaAlNorte, zMax si !ventanaAlNorte)
        float zStart = ventanaAlNorte ? zMin + 1.35f : zMin + 0.95f;
        float zEnd = ventanaAlNorte ? zMax - 0.95f : zMax - 1.35f;
        int columnas = Mathf.Clamp(Mathf.FloorToInt((zEnd - zStart) / 1.15f) + 1, 3, 5);
        float pasoZ = columnas > 1 ? (zEnd - zStart) / (columnas - 1) : 0f;
        float rotPupitre = frenteEnXMin ? -90f : 90f;

        for (int f = 0; f < filas; f++)
        {
            float px = xInicioFilas + dirDesdeFrente * (f * pasoX);
            for (int c = 0; c < columnas; c++)
            {
                if (columnas == 5 && c == 2) continue; // pasillo central
                float pz = zStart + c * pasoZ;
                CrearPupitreConSilla(grupo.transform, $"Pupitre_{f}_{c}", new Vector3(px, 0f, pz), rotPupitre, 0.82f, 0.48f);
            }
        }
    }

    // =========================================================================
    // 2. LABORATORIOS DEL 4TO PISO
    //    Mesas pegadas hasta la pared de ambos lados (zMin y zMax), pasillo central
    //    para caminar por en medio, 6 filas en labs grandes y espacio libre antes de la puerta.
    // =========================================================================
    public static void EquiparLaboratorio(Transform padre, string nombre, float xMin, float xMax, float zMin, float zMax, bool ventanaAlNorte, bool frenteEnXMin = true, bool esMac = false)
    {
        CargarMateriales();
        GameObject grupo = CrearGrupo($"Equip_{nombre}", padre);

        float anchoX = xMax - xMin;
        float fondoZ = zMax - zMin;
        float zCentro = (zMin + zMax) * 0.5f;

        // Frente con pizarra blanca + proyector en el lado opuesto a la puerta
        float xParedFrente = frenteEnXMin ? xMin + 0.16f : xMax - 0.16f;
        ConstruirFrenteClase(grupo.transform, xParedFrente, zCentro, fondoZ, frenteEnXMin);

        // Cortinas azules sobre la ventana
        float zCortina = ventanaAlNorte ? zMax - 0.18f : zMin + 0.18f;
        CrearCortina(grupo.transform, "Cortinas_Lab", new Vector3((xMin + xMax) * 0.5f, 1.80f, zCortina), anchoX - 1.4f, 2.30f, true, matCortinaAzul);

        // Filas de mesas partidas por un pasillo central (Z) y terminando antes de la puerta (X)
        float dirDesdeFrente = frenteEnXMin ? 1f : -1f;
        float xInicio = frenteEnXMin ? xMin + 2.05f : xMax - 2.05f;
        float xFin = frenteEnXMin ? xMax - 2.45f : xMin + 2.45f;
        float largoZona = Mathf.Abs(xFin - xInicio);

        // Laboratorios: se quita 1 fila de mesas y computadoras (de 6 pasa a 5, o de 3 a 2 en el lab corto)
        int numFilas = anchoX >= 10.2f
            ? Mathf.Max(6, Mathf.FloorToInt(largoZona / 1.25f) + 1)
            : Mathf.Clamp(Mathf.FloorToInt(largoZona / 1.45f) + 1, 2, 4);
        numFilas = Mathf.Clamp(numFilas - 1, 2, 6);
        float pasoX = numFilas > 1 ? largoZona / (numFilas - 1) : 0f;

        // Mesas pegadas hasta las paredes de ambos lados (zMin y zMax), con pasillo central de 1.50m
        float zParedSur = zMin + 0.08f;
        float zParedNorte = zMax - 0.08f;
        float anchoPasilloCentral = 1.50f;

        float largoMesaSur = Mathf.Max(1.8f, (zCentro - anchoPasilloCentral * 0.5f) - zParedSur);
        float zCentroSur = zParedSur + largoMesaSur * 0.5f;

        float largoMesaNorte = Mathf.Max(1.8f, zParedNorte - (zCentro + anchoPasilloCentral * 0.5f));
        float zCentroNorte = zCentro + anchoPasilloCentral * 0.5f + largoMesaNorte * 0.5f;

        float rotFila = frenteEnXMin ? 0f : 180f;

        for (int f = 0; f < numFilas; f++)
        {
            float px = xInicio + dirDesdeFrente * (f * pasoX);
            CrearMediaMesaLab(grupo.transform, $"Fila_Lab_{f + 1}_Izq", px, zCentroSur, largoMesaSur, rotFila, esMac);
            CrearMediaMesaLab(grupo.transform, $"Fila_Lab_{f + 1}_Der", px, zCentroNorte, largoMesaNorte, rotFila, esMac);
        }
    }

    static void CrearMediaMesaLab(Transform padre, string nombre, float x, float zCentro, float largoMesa, float rotY, bool esMac)
    {
        GameObject filaObj = CrearGrupo(nombre, padre, new Vector3(x, 0f, zCentro));
        filaObj.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

        CrearCaja("Mesa_Larga", filaObj.transform, new Vector3(0f, 0.74f, 0f), new Vector3(0.68f, 0.05f, largoMesa), matMesaBlanca, true);
        if (esMac)
        {
            // Filo azul característico del borde de mesa del laboratorio Mac (foto)
            CrearCaja("Borde_Azul_Frontal", filaObj.transform, new Vector3(0.34f, 0.74f, 0f), new Vector3(0.018f, 0.052f, largoMesa), matSillaAzul, false);
        }
        CrearCaja("Pata_1", filaObj.transform, new Vector3(0f, 0.36f, -largoMesa * 0.44f), new Vector3(0.58f, 0.72f, 0.06f), matMetalGris, false);
        CrearCaja("Pata_2", filaObj.transform, new Vector3(0f, 0.36f, largoMesa * 0.44f), new Vector3(0.58f, 0.72f, 0.06f), matMetalGris, false);

        int pcs = Mathf.Clamp(Mathf.FloorToInt(largoMesa / 1.05f), 2, 3);
        float zStart = -largoMesa * 0.32f;
        float zEnd = largoMesa * 0.32f;
        float zStep = pcs > 1 ? (zEnd - zStart) / (pcs - 1) : 0f;

        for (int p = 0; p < pcs; p++)
        {
            float pz = pcs == 1 ? 0f : zStart + p * zStep;
            if (esMac)
                CrearEstacionMac(filaObj.transform, $"iMac_{p + 1}", new Vector3(0f, 0.765f, pz));
            else
                CrearEstacionPC(filaObj.transform, $"PC_{p + 1}", new Vector3(0f, 0.765f, pz));

            CrearSillaSimple(filaObj.transform, $"Silla_Lab_{p + 1}", new Vector3(0.56f, 0f, pz), -90f);
        }
    }

    // =========================================================================
    // 2B. ENTRADA VIDRIADA DEL 2DO PISO HACIA LA TERRAZA (NUEVA FOTO 2)
    //     Mampara completa de aluminio y vidrio de 4 hojas, puertas abiertas,
    //     cartelera en pared izquierda y basurero en pared derecha.
    // =========================================================================
    public static void ConstruirEntradaTerrazaVidrio(Transform padreEstructura, Transform padreMobiliario)
    {
        CargarMateriales();
        GameObject est = CrearGrupo("Entrada_Terraza_Vidrio", padreEstructura);
        GameObject mob = CrearGrupo("Entrada_Terraza_Detalles", padreMobiliario);

        float x = 19.0f;
        float zMin = 7.4f;
        float zMax = 11.4f; // 4.0 m de ancho de pasillo
        float mod = 1.0f;   // 4 hojas de 1.0 m

        // Travesaños horizontales de aluminio (a 2.35 m y 3.45 m)
        CrearCaja("EntTer_MarcoMedio", est.transform, new Vector3(x, 2.35f, 9.4f), new Vector3(0.12f, 0.08f, 4.0f), matAluminio, false);
        CrearCaja("EntTer_MarcoSup", est.transform, new Vector3(x, 3.45f, 9.4f), new Vector3(0.12f, 0.08f, 4.0f), matAluminio, false);
        // Tragaluz superior transparente
        CrearCaja("EntTer_Tragaluz", est.transform, new Vector3(x, 2.90f, 9.4f), new Vector3(0.04f, 1.02f, 3.9f), matVidrioClaro, false);

        for (int i = 0; i < 4; i++)
        {
            float zm = zMin + i * mod;
            CrearCaja($"EntTer_Perfil_{i}", est.transform, new Vector3(x, 1.75f, zm), new Vector3(0.12f, 3.5f, 0.07f), matAluminio, false);

            if (i == 1)
            {
                // Hoja central sur abrible/cerrable hacia la terraza (-X)
                GameObject piv = CrearGrupo("EntTer_Puerta_Izq", est.transform, new Vector3(x, 0f, zm + 0.03f));
                CrearCaja("Hoja", piv.transform, new Vector3(0f, 1.17f, mod * 0.48f), new Vector3(0.05f, 2.32f, mod - 0.08f), matVidrioClaro, true);
                CrearCaja("Marco", piv.transform, new Vector3(0f, 1.17f, mod * 0.94f), new Vector3(0.08f, 2.32f, 0.06f), matAluminio, false);
                ConfigurarPuertaGiratoria(piv, 0f, 75f, true);
            }
            else if (i == 2)
            {
                // Hoja central norte abrible/cerrable hacia la terraza (-X)
                GameObject piv = CrearGrupo("EntTer_Puerta_Der", est.transform, new Vector3(x, 0f, zm + mod - 0.03f));
                CrearCaja("Hoja", piv.transform, new Vector3(0f, 1.17f, -mod * 0.48f), new Vector3(0.05f, 2.32f, mod - 0.08f), matVidrioClaro, true);
                CrearCaja("Marco", piv.transform, new Vector3(0f, 1.17f, -mod * 0.94f), new Vector3(0.08f, 2.32f, 0.06f), matAluminio, false);
                ConfigurarPuertaGiratoria(piv, 0f, -75f, true);
            }
            else
            {
                // Paños laterales fijos de vidrio con afiches informativos
                CrearCaja($"EntTer_Vidrio_{i}", est.transform, new Vector3(x, 1.17f, zm + mod * 0.5f), new Vector3(0.05f, 2.32f, mod - 0.08f), matVidrioClaro, true);
                CrearCaja($"EntTer_Afiche_{i}", est.transform, new Vector3(x + 0.03f, 1.48f, zm + mod * 0.5f), new Vector3(0.01f, 0.45f, 0.34f), matMesaBlanca, false);
            }
        }
        CrearCaja("EntTer_Perfil_Final", est.transform, new Vector3(x, 1.75f, zMax), new Vector3(0.12f, 3.5f, 0.07f), matAluminio, false);

        // Cartelera de corcho en pared izquierda (Sur Z=7.52) y basurero azul en pared derecha (Norte Z=11.15) como en la foto
        CrearCaja("Cartelera_Pasillo_Terraza", mob.transform, new Vector3(20.6f, 1.60f, 7.52f), new Vector3(1.50f, 1.05f, 0.06f), matMesaBlanca, false);
        CrearCaja("Basurero_Pasillo_Terraza", mob.transform, new Vector3(19.8f, 0.35f, 11.05f), new Vector3(0.45f, 0.70f, 0.45f), matSillaAzul, true);
    }

    // =========================================================================
    // 3. SALÓN AUDITORIO DEL 4TO PISO (FOTOS 5 Y 6)
    //    Ocupa toda el ala Oeste (X: 0..19.0, Z: 0..21.0) al salir de las escaleras a la derecha.
    //    Entrada con mampara y puertas de vidrio en X = 19.0, letrero azul y gabinete rojo.
    // =========================================================================
    public static void ConstruirAuditorio(Transform padreEstructura, Transform padreMobiliario, Transform padreEtiquetas, Material matPared, Material matMarco, Material matVidrioVentana)
    {
        CargarMateriales();
        GameObject estAud = CrearGrupo("Auditorio_Estructura", padreEstructura);
        GameObject mobAud = CrearGrupo("Auditorio_Mobiliario", padreMobiliario);

        // --- A. ENTRADA DE VIDRIO EN X = 19.0 (FOTO 5) ---
        // Muro lateral sólido en Z = 0..6.5 y Z = 12.5..21.0; gran mampara de vidrio en Z = 6.5..12.5
        CrearCaja("Aud_Muro_Este_Sur", estAud.transform, new Vector3(19.0f, 1.75f, 3.25f), new Vector3(0.22f, 3.5f, 6.6f), matPared, true);
        CrearCaja("Aud_Muro_Este_Norte", estAud.transform, new Vector3(19.0f, 1.75f, 16.75f), new Vector3(0.22f, 3.5f, 8.6f), matPared, true);

        // Mampara de vidrio de piso a techo con 4 módulos (Z = 6.5..12.5, ancho 6.0m)
        float zBase = 6.5f;
        float anchoMod = 1.5f;
        // Travesaños horizontales de aluminio (a 2.35m y 3.45m)
        CrearCaja("Aud_Marco_Medio", estAud.transform, new Vector3(19.0f, 2.35f, 9.5f), new Vector3(0.12f, 0.08f, 6.0f), matAluminio, false);
        CrearCaja("Aud_Marco_Sup", estAud.transform, new Vector3(19.0f, 3.45f, 9.5f), new Vector3(0.12f, 0.08f, 6.0f), matAluminio, false);

        // Paños superiores fijos (tragaluz de vidrio 2.40m..3.42m)
        CrearCaja("Aud_Tragaluz_Vidrio", estAud.transform, new Vector3(19.0f, 2.90f, 9.5f), new Vector3(0.04f, 1.02f, 5.9f), matVidrioClaro, false);

        for (int i = 0; i < 4; i++)
        {
            float zM = zBase + i * anchoMod;
            // Perfil vertical de aluminio
            CrearCaja($"Aud_Perfil_{i}", estAud.transform, new Vector3(19.0f, 1.75f, zM), new Vector3(0.12f, 3.5f, 0.08f), matAluminio, false);

            if (i == 1)
            {
                // Puerta de vidrio funcional del Auditorio
                GameObject pivote = CrearGrupo("Aud_Puerta_Abierta_Pivote", estAud.transform, new Vector3(19.0f, 0f, zM + 0.04f));
                CrearCaja("Aud_Puerta_Hoja", pivote.transform, new Vector3(0f, 1.17f, anchoMod * 0.48f), new Vector3(0.05f, 2.32f, anchoMod - 0.08f), matVidrioClaro, true);
                CrearCaja("Aud_Puerta_Marco", pivote.transform, new Vector3(0f, 1.17f, anchoMod * 0.94f), new Vector3(0.08f, 2.32f, 0.06f), matAluminio, false);
                ConfigurarPuertaGiratoria(pivote, 0f, -68f, true);
            }
            else if (i == 2)
            {
                // Segunda hoja central funcional
                GameObject pivote = CrearGrupo("Aud_Puerta2_Pivote", estAud.transform, new Vector3(19.0f, 0f, zM + anchoMod - 0.04f));
                CrearCaja("Aud_Puerta2_Hoja", pivote.transform, new Vector3(0f, 1.17f, -anchoMod * 0.48f), new Vector3(0.05f, 2.32f, anchoMod - 0.08f), matVidrioClaro, true);
                ConfigurarPuertaGiratoria(pivote, 0f, 55f, true);
            }
            else
            {
                // Paños laterales fijos de vidrio (con collider)
                CrearCaja($"Aud_Vidrio_Fijo_{i}", estAud.transform, new Vector3(19.0f, 1.17f, zM + anchoMod * 0.5f), new Vector3(0.05f, 2.32f, anchoMod - 0.10f), matVidrioClaro, true);
            }
        }
        CrearCaja("Aud_Perfil_Final", estAud.transform, new Vector3(19.0f, 1.75f, 12.5f), new Vector3(0.12f, 3.5f, 0.08f), matAluminio, false);

        // Letrero azul "SALÓN AUDITORIO" sobre la puerta (Foto 5)
        CrearCaja("Placa_SalonAuditorio", mobAud.transform, new Vector3(19.12f, 2.58f, 9.0f), new Vector3(0.04f, 0.38f, 1.25f), matSillaAzul, false);
        CrearEtiqueta("Label_Entrada_Auditorio", padreEtiquetas, "SALÓN\nAUDITORIO", new Vector3(19.18f, 2.58f, 9.0f), -90f, 1.8f, Color.white);

        // Gabinete rojo contra incendio y tubería roja junto a la entrada (Foto 5, lado derecho)
        CrearCaja("Gabinete_Incendio_Auditorio", mobAud.transform, new Vector3(19.22f, 1.45f, 13.6f), new Vector3(0.24f, 0.85f, 0.65f), matRojoGabinete, true);
        CrearCaja("Tuberia_Incendio_Auditorio", mobAud.transform, new Vector3(19.18f, 1.75f, 13.15f), new Vector3(0.09f, 3.5f, 0.09f), matRojoGabinete, false);
        // Cartelera de avisos junto a la puerta
        CrearCaja("Cartelera_Auditorio", mobAud.transform, new Vector3(19.14f, 1.65f, 12.75f), new Vector3(0.04f, 0.95f, 0.65f), matMesaBlanca, false);

        // --- B. ESCENARIO, CORTINAS ROJAS, PANTALLA Y PIZARRA EN PARED SUR (z ~ 0.2) ---
        // Tarima / escenario bajo, contra la pared Sur
        CrearCaja("Aud_Tarima", mobAud.transform, new Vector3(9.5f, 0.14f, 1.1f), new Vector3(11.0f, 0.28f, 2.2f), matMetalGris, true);
        // Pantalla de proyección centrada en la pared Sur
        CrearCaja("Aud_Pantalla_Marco", mobAud.transform, new Vector3(9.5f, 3.08f, 0.37f), new Vector3(4.6f, 0.84f, 0.06f), matPcNegro, false);
        CrearCaja("Aud_Pantalla_Blanca", mobAud.transform, new Vector3(9.5f, 3.08f, 0.41f), new Vector3(4.35f, 0.72f, 0.04f), matProyeccion, false);
        // Pizarra acrílica blanca en el tramo sólido de la pared Sur (x 15.5..19)
        CrearCaja("Aud_Pizarra_Marco", mobAud.transform, new Vector3(17.3f, 1.65f, 0.33f), new Vector3(2.56f, 1.25f, 0.03f), matAluminio, false);
        CrearCaja("Aud_Pizarra_Blanca", mobAud.transform, new Vector3(17.3f, 1.65f, 0.36f), new Vector3(2.4f, 1.15f, 0.02f), matPizarra, false);
        // Proyector colgante apuntando a la pantalla
        CrearCaja("Aud_Proyector_Cuerpo", mobAud.transform, new Vector3(9.5f, 3.25f, 2.4f), new Vector3(0.28f, 0.12f, 0.32f), matMesaBlanca, false);
        // Cortinas rojas a ambos lados de la pantalla
        CrearCortina(mobAud.transform, "Cortina_Roja_Izq", new Vector3(5.6f, 1.75f, 0.30f), 2.6f, 3.3f, true, matCortinaRoja);
        CrearCortina(mobAud.transform, "Cortina_Roja_Der", new Vector3(13.4f, 1.75f, 0.30f), 2.6f, 3.3f, true, matCortinaRoja);
        // Podio del expositor sobre la tarima y mesa auxiliar
        CrearCaja("Aud_Podio", mobAud.transform, new Vector3(7.6f, 0.855f, 1.3f), new Vector3(0.55f, 1.15f, 0.65f), matCortinaRoja, true);
        CrearCaja("Aud_Mesa_Auxiliar", mobAud.transform, new Vector3(12.2f, 0.68f, 1.2f), new Vector3(1.2f, 0.8f, 0.6f), matMesaBlanca, false);

        // Cortinas azules sobre las ventanas laterales (Norte Z = 20.8 y Sur Z = 0.2, Foto 6)
        CrearCortina(mobAud.transform, "Aud_CortinaAzul_Norte", new Vector3(9.5f, 1.85f, 20.78f), 14.0f, 2.4f, true, matCortinaAzul);
        CrearCortina(mobAud.transform, "Aud_CortinaAzul_Oeste_1", new Vector3(0.2f, 1.85f, 3.7f), 5.4f, 2.4f, false, matCortinaAzul);
        CrearCortina(mobAud.transform, "Aud_CortinaAzul_Oeste_2", new Vector3(0.2f, 1.85f, 9.4f), 2.8f, 2.4f, false, matCortinaAzul);
        CrearCortina(mobAud.transform, "Aud_CortinaAzul_Oeste_3", new Vector3(0.2f, 1.85f, 16.1f), 7.4f, 2.4f, false, matCortinaAzul);
        CrearCortina(mobAud.transform, "Aud_CortinaAzul_Sur_Izq", new Vector3(5.0f, 1.85f, 0.22f), 4.0f, 2.4f, true, matCortinaAzul);
        CrearCortina(mobAud.transform, "Aud_CortinaAzul_Sur_Der", new Vector3(13.75f, 1.85f, 0.22f), 3.5f, 2.4f, true, matCortinaAzul);

        // --- C. FILAS DE SILLAS AZULES CON PALETA, MIRANDO A LA PARED SUR ---
        // 9 filas paralelas al escenario (eje X) con pasillo central en x 7.6..11.4
        float[] xBloqueIzq = { 4.4f, 5.2f, 6.0f, 6.8f, 7.6f };
        float[] xBloqueDer = { 11.4f, 12.2f, 13.0f, 13.8f, 14.6f };
        float pasoFila = 1.85f;

        for (int f = 0; f < 9; f++)
        {
            float pz = 4.0f + f * pasoFila;
            for (int i = 0; i < xBloqueIzq.Length; i++)
                CrearSillaAuditorioConPaleta(mobAud.transform, $"SillaAud_I_{f}_{i}", new Vector3(xBloqueIzq[i], 0f, pz));
            for (int i = 0; i < xBloqueDer.Length; i++)
                CrearSillaAuditorioConPaleta(mobAud.transform, $"SillaAud_D_{f}_{i}", new Vector3(xBloqueDer[i], 0f, pz));
        }

        CrearEtiqueta("Label_Auditorio_Interior", padreEtiquetas, "SALÓN AUDITORIO", new Vector3(17.3f, 2.55f, 0.45f), 0f, 2.0f, new Color(0.15f, 0.15f, 0.18f));
    }

    // =========================================================================
    // COMPONENTES REUTILIZABLES DE MOBILIARIO
    // =========================================================================

    static void ConstruirFrenteClase(Transform padre, float xPared, float zCentro, float fondoZ, bool mirarMasX)
    {
        float dir = mirarMasX ? 1f : -1f;
        float offsetPizarra = Mathf.Min(1.55f, fondoZ * 0.22f);

        // Pizarra acrílica blanca con marco de aluminio (lado sur/izq del frente)
        CrearCaja("Pizarra_Marco", padre, new Vector3(xPared, 1.65f, zCentro - offsetPizarra), new Vector3(0.05f, 1.25f, 2.50f), matAluminio, false);
        CrearCaja("Pizarra_Blanca", padre, new Vector3(xPared + dir * 0.02f, 1.65f, zCentro - offsetPizarra), new Vector3(0.03f, 1.15f, 2.40f), matPizarra, false);

        // Área de proyección + proyector montado arriba (lado norte/der del frente, Fotos 2 y 4)
        CrearCaja("Pantalla_Proyector", padre, new Vector3(xPared + dir * 0.02f, 1.70f, zCentro + offsetPizarra), new Vector3(0.03f, 1.35f, 2.05f), matProyeccion, false);
        CrearCaja("Proyector_Brazo", padre, new Vector3(xPared + dir * 0.35f, 2.75f, zCentro + offsetPizarra), new Vector3(0.65f, 0.06f, 0.08f), matMetalGris, false);
        CrearCaja("Proyector_Cuerpo", padre, new Vector3(xPared + dir * 0.65f, 2.70f, zCentro + offsetPizarra), new Vector3(0.28f, 0.12f, 0.32f), matMesaBlanca, false);
        // Parlante pequeño junto al proyector
        CrearCaja("Parlante_Aula", padre, new Vector3(xPared + dir * 0.08f, 2.72f, zCentro + offsetPizarra - 1.25f), new Vector3(0.14f, 0.24f, 0.16f), matPcNegro, false);
    }

    static void CrearPupitreConSilla(Transform padre, string nombre, Vector3 pos, float rotY, float anchoMesa, float fondoMesa)
    {
        GameObject go = CrearGrupo(nombre, padre, pos);
        go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);

        // Mesa blanca con patas metálicas grises (Foto 1)
        CrearCaja("Tablero", go.transform, new Vector3(0f, 0.74f, 0f), new Vector3(anchoMesa, 0.04f, fondoMesa), matMesaBlanca, true);
        CrearCaja("Pata_I", go.transform, new Vector3(-anchoMesa * 0.42f, 0.36f, 0f), new Vector3(0.04f, 0.72f, fondoMesa * 0.8f), matMetalGris, false);
        CrearCaja("Pata_D", go.transform, new Vector3(anchoMesa * 0.42f, 0.36f, 0f), new Vector3(0.04f, 0.72f, fondoMesa * 0.8f), matMetalGris, false);

        // Silla azul detrás de la mesa (-Z en local)
        CrearSillaSimple(go.transform, "Silla", new Vector3(0f, 0f, -fondoMesa * 0.82f), 0f);
    }

    static void CrearSillaSimple(Transform padre, string nombre, Vector3 pos, float rotY)
    {
        GameObject s = CrearGrupo(nombre, padre, pos);
        s.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        CrearCaja("Asiento", s.transform, new Vector3(0f, 0.44f, 0f), new Vector3(0.42f, 0.04f, 0.40f), matSillaAzul, false);
        CrearCaja("Respaldo", s.transform, new Vector3(0f, 0.72f, -0.18f), new Vector3(0.42f, 0.34f, 0.04f), matSillaAzul, false);
        CrearCaja("Base", s.transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.38f, 0.44f, 0.36f), matMetalGris, false);
    }

    static void CrearSillaAuditorioConPaleta(Transform padre, string nombre, Vector3 pos)
    {
        GameObject s = CrearGrupo(nombre, padre, pos);
        // Orientada mirando hacia -Z (hacia la pared Sur, con el escenario)
        s.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        CrearCaja("Asiento", s.transform, new Vector3(0f, 0.45f, 0f), new Vector3(0.48f, 0.05f, 0.46f), matSillaAzul, true);
        CrearCaja("Respaldo", s.transform, new Vector3(0f, 0.74f, -0.21f), new Vector3(0.48f, 0.36f, 0.05f), matSillaAzul, false);
        // Paleta abatible blanca a la derecha (Foto 6)
        CrearCaja("Paleta", s.transform, new Vector3(0.30f, 0.70f, 0.22f), new Vector3(0.44f, 0.03f, 0.46f), matMesaBlanca, false);
        CrearCaja("Brazo_Paleta", s.transform, new Vector3(0.30f, 0.58f, 0.22f), new Vector3(0.04f, 0.20f, 0.04f), matMetalGris, false);
        CrearCaja("Patas", s.transform, new Vector3(0f, 0.22f, 0f), new Vector3(0.44f, 0.44f, 0.42f), matMetalGris, false);
    }

    static void CrearEstacionPC(Transform padre, string nombre, Vector3 posBaseMesa)
    {
        GameObject pc = CrearGrupo(nombre, padre, posBaseMesa);
        // Monitor mirando hacia +X (donde está el estudiante sentado)
        CrearCaja("Monitor_Pie", pc.transform, new Vector3(-0.14f, 0.06f, -0.05f), new Vector3(0.12f, 0.12f, 0.14f), matPcNegro, false);
        CrearCaja("Monitor_Marco", pc.transform, new Vector3(-0.16f, 0.28f, -0.05f), new Vector3(0.04f, 0.32f, 0.50f), matPcNegro, false);
        CrearCaja("Monitor_Pantalla", pc.transform, new Vector3(-0.135f, 0.28f, -0.05f), new Vector3(0.01f, 0.28f, 0.46f), matPantallaEncendida, false);
        // Torre/Case negro al costado (Foto 3 y 4)
        CrearCaja("CPU_Torre", pc.transform, new Vector3(-0.04f, 0.21f, 0.34f), new Vector3(0.42f, 0.42f, 0.18f), matPcNegro, false);
        // Teclado
        CrearCaja("Teclado", pc.transform, new Vector3(0.14f, 0.015f, -0.05f), new Vector3(0.16f, 0.02f, 0.42f), matPcNegro, false);
    }

    static void CrearEstacionMac(Transform padre, string nombre, Vector3 posBaseMesa)
    {
        GameObject mac = CrearGrupo(nombre, padre, posBaseMesa);
        // Pie de aluminio en L característico del iMac (foto)
        CrearCaja("iMac_Base", mac.transform, new Vector3(-0.12f, 0.008f, 0f), new Vector3(0.18f, 0.015f, 0.14f), matAluminio, false);
        CrearCaja("iMac_Cuello", mac.transform, new Vector3(-0.17f, 0.09f, 0f), new Vector3(0.02f, 0.16f, 0.10f), matAluminio, false);

        // Cuerpo ultradelgado blanco/plateado del iMac mirando hacia +X
        CrearCaja("iMac_Chasis", mac.transform, new Vector3(-0.14f, 0.29f, 0f), new Vector3(0.024f, 0.38f, 0.56f), matMacBlanco, false);
        // Pantalla frontal con borde blanco inferior (mentón del iMac)
        CrearCaja("iMac_Pantalla", mac.transform, new Vector3(-0.126f, 0.31f, 0f), new Vector3(0.008f, 0.31f, 0.52f), matPantallaMac, false);
        // Parte trasera blanca con texto "hello" (como los iMac nuevos de la foto)
        CrearEtiqueta("iMac_Back_Hello", mac.transform, "hello", new Vector3(-0.155f, 0.30f, 0f), 90f, 0.75f, new Color(0.42f, 0.45f, 0.48f));

        // Magic Keyboard blanco + Magic Mouse blanco + fuente blanca sobre la mesa
        CrearCaja("Magic_Keyboard", mac.transform, new Vector3(0.11f, 0.008f, -0.04f), new Vector3(0.12f, 0.014f, 0.30f), matMacBlanco, false);
        CrearCaja("Magic_Mouse", mac.transform, new Vector3(0.11f, 0.008f, 0.18f), new Vector3(0.10f, 0.014f, 0.06f), matMacBlanco, false);
        CrearCaja("Adaptador_Blanco", mac.transform, new Vector3(-0.02f, 0.018f, 0.21f), new Vector3(0.09f, 0.032f, 0.09f), matMacBlanco, false);
    }

    static void CrearCortina(Transform padre, string nombre, Vector3 centro, float ancho, float alto, bool aLoLargoDeX, Material mat)
    {
        Vector3 escala = aLoLargoDeX
            ? new Vector3(ancho, alto, 0.06f)
            : new Vector3(0.06f, alto, ancho);
        CrearCaja(nombre, padre, centro, escala, mat, false);
    }

    static void CrearVentiladorTecho(Transform padre, Vector3 pos)
    {
        GameObject v = CrearGrupo("Ventilador_Techo", padre, pos);
        CrearCaja("Tubo", v.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.06f, 0.25f, 0.06f), matMesaBlanca, false);
        CrearCaja("Aspa_1", v.transform, Vector3.zero, new Vector3(1.15f, 0.03f, 0.14f), matMesaBlanca, false);
        CrearCaja("Aspa_2", v.transform, Vector3.zero, new Vector3(0.14f, 0.03f, 1.15f), matMesaBlanca, false);
    }

    static void ConfigurarPuertaGiratoria(GameObject pivote, float angCerrar, float angAbrir, bool abiertaInicio)
    {
        NavMeshModifier mod = pivote.AddComponent<NavMeshModifier>();
        mod.ignoreFromBuild = true;
        mod.applyToChildren = true;

        pivote.transform.localRotation = Quaternion.Euler(0f, abiertaInicio ? angAbrir : angCerrar, 0f);
        PuertaInteractiva p = pivote.AddComponent<PuertaInteractiva>();
        SerializedObject so = new SerializedObject(p);
        so.FindProperty("tipo").enumValueIndex = (int)PuertaInteractiva.TipoMovimiento.Giratoria;
        so.FindProperty("abiertaAlInicio").boolValue = abiertaInicio;
        so.FindProperty("anguloCerrada").floatValue = angCerrar;
        so.FindProperty("anguloAbierta").floatValue = angAbrir;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static GameObject CrearGrupo(string nombre, Transform padre, Vector3? posLocal = null)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        if (posLocal.HasValue) go.transform.localPosition = posLocal.Value;
        return go;
    }

    static GameObject CrearCaja(string nombre, Transform padre, Vector3 pos, Vector3 escala, Material mat, bool conCollider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        if (mat != null && go.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = mat;
        if (!conCollider && go.TryGetComponent<Collider>(out var c)) Object.DestroyImmediate(c);
        return go;
    }

    static void CrearEtiqueta(string nombre, Transform padre, string texto, Vector3 pos, float rotY, float tam, Color color)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.text = texto;
        tmp.fontSize = tam;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.rectTransform.sizeDelta = new Vector2(4f, 1.2f);
    }

    static Material ObtenerOCrear(string nombre, Color color, float metallic = 0f, float smoothness = 0.25f, Color? emision = null)
    {
        if (!AssetDatabase.IsValidFolder(CarpetaMat))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materiales"))
                AssetDatabase.CreateFolder("Assets", "Materiales");
            AssetDatabase.CreateFolder("Assets/Materiales", "Edificio");
        }

        string ruta = $"{CarpetaMat}/{nombre}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat != null) return mat;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        mat = new Material(shader);
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (emision.HasValue && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emision.Value);
        }
        AssetDatabase.CreateAsset(mat, ruta);
        return mat;
    }

    static Material ObtenerOCrearVidrio(string nombre, Color color)
    {
        if (!AssetDatabase.IsValidFolder(CarpetaMat))
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materiales"))
                AssetDatabase.CreateFolder("Assets", "Materiales");
            AssetDatabase.CreateFolder("Assets/Materiales", "Edificio");
        }

        string ruta = $"{CarpetaMat}/{nombre}.mat";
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
