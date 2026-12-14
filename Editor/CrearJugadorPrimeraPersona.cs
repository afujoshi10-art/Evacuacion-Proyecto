using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;

// Crea (o reutiliza) el jugador en primera persona: controles Input System, cámara, mira, manos, salud y HUD.
public static class CrearJugadorPrimeraPersona
{
    const string CarpetaInput = "Assets/Input";
    const string CarpetaRefs = "Assets/Input/Refs";
    const string RutaAcciones = "Assets/Input/PlayerControls.inputactions";

    [MenuItem("Evacuaciones/Crear o Reparar Jugador Primera Persona")]
    static void MenuCrear()
    {
        ControladorPrimeraPersona j = AsegurarJugador();
        Selection.activeGameObject = j.gameObject;
        EditorSceneManager.MarkSceneDirty(j.gameObject.scene);
    }

    public static ControladorPrimeraPersona AsegurarJugador()
    {
        ControladorPrimeraPersona existente = Object.FindAnyObjectByType<ControladorPrimeraPersona>();
        if (existente != null) return existente;

        InputActionAsset acciones = AsegurarAcciones();

        foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            if (c.gameObject.name == "Main Camera")
            {
                c.gameObject.tag = "Untagged";
                c.enabled = false;
                AudioListener al = c.GetComponent<AudioListener>();
                if (al != null) al.enabled = false;
            }
        }

        GameObject jugador = new GameObject("Jugador");
        Undo.RegisterCreatedObjectUndo(jugador, "Crear Jugador");

        CharacterController cc = jugador.AddComponent<CharacterController>();
        cc.height = 1.7f;
        cc.radius = 0.3f;
        cc.center = new Vector3(0f, 0.85f, 0f);
        cc.stepOffset = 0.3f;
        cc.slopeLimit = 45f;

        GameObject camGo = new GameObject("Camara");
        camGo.transform.SetParent(jugador.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        camGo.AddComponent<AudioListener>();

        ControladorPrimeraPersona ctrl = jugador.AddComponent<ControladorPrimeraPersona>();
        SerializedObject so = new SerializedObject(ctrl);
        so.FindProperty("camara").objectReferenceValue = camGo.transform;
        so.FindProperty("accionMover").objectReferenceValue = AsegurarReferencia(acciones, "Move", "AccionMover");
        so.FindProperty("accionMirar").objectReferenceValue = AsegurarReferencia(acciones, "Look", "AccionMirar");
        so.FindProperty("accionCorrer").objectReferenceValue = AsegurarReferencia(acciones, "Run", "AccionCorrer");
        so.ApplyModifiedPropertiesWithoutUndo();

        CrearPunto("ManoIzquierda", camGo.transform, new Vector3(-0.36f, -0.30f, 0.58f));
        CrearPunto("ManoDerecha", camGo.transform, new Vector3(0.36f, -0.30f, 0.58f));

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) canvas = CrearCanvas();

        Image pantallaRoja = CrearImagen("PantallaRoja", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.8f, 0f, 0f, 0f));
        CrearImagen("Mira", canvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f), new Color(1f, 1f, 1f, 0.9f));

        GameObject sliderGo = new GameObject("BarraVida", typeof(RectTransform), typeof(Image), typeof(Slider));
        sliderGo.transform.SetParent(canvas.transform, false);
        RectTransform srt = (RectTransform)sliderGo.transform;
        srt.anchorMin = Vector2.zero;
        srt.anchorMax = Vector2.zero;
        srt.pivot = Vector2.zero;
        srt.anchoredPosition = new Vector2(30f, 30f);
        srt.sizeDelta = new Vector2(260f, 22f);
        sliderGo.GetComponent<Image>().color = new Color(0.1f, 0.1f, 0.1f, 0.7f);
        Image relleno = CrearImagen("Relleno", sliderGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.3f, 0.9f, 0.4f, 0.9f));
        Slider slider = sliderGo.GetComponent<Slider>();
        slider.interactable = false;
        slider.minValue = 0f;
        slider.maxValue = 100f;
        slider.value = 100f;
        slider.fillRect = relleno.rectTransform;

        SaludJugador salud = jugador.AddComponent<SaludJugador>();
        SerializedObject sh = new SerializedObject(salud);
        sh.FindProperty("controlador").objectReferenceValue = ctrl;
        sh.FindProperty("barraVida").objectReferenceValue = slider;
        sh.FindProperty("pantallaRoja").objectReferenceValue = pantallaRoja;
        sh.ApplyModifiedPropertiesWithoutUndo();

        LimiteEscenario lim = Object.FindAnyObjectByType<LimiteEscenario>();
        if (lim != null)
        {
            SerializedObject sl = new SerializedObject(lim);
            sl.FindProperty("controlador").objectReferenceValue = ctrl;
            sl.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorUtility.SetDirty(jugador);
        EditorSceneManager.MarkSceneDirty(jugador.scene);
        return ctrl;
    }

    static InputActionAsset AsegurarAcciones()
    {
        if (!AssetDatabase.IsValidFolder(CarpetaInput)) AssetDatabase.CreateFolder("Assets", "Input");
        if (!AssetDatabase.IsValidFolder(CarpetaRefs)) AssetDatabase.CreateFolder(CarpetaInput, "Refs");

        InputActionAsset asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(RutaAcciones);
        if (asset != null) return asset;

        asset = ScriptableObject.CreateInstance<InputActionAsset>();
        InputActionMap mapa = asset.AddActionMap("Player");

        InputAction mover = mapa.AddAction("Move", InputActionType.Value);
        mover.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/s").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/a").With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/d").With("Right", "<Keyboard>/rightArrow");

        mapa.AddAction("Look", InputActionType.Value, "<Mouse>/delta");

        InputAction correr = mapa.AddAction("Run", InputActionType.Button, "<Keyboard>/leftShift");
        correr.AddBinding("<Keyboard>/rightShift");

        AssetDatabase.CreateAsset(asset, RutaAcciones);
        AssetDatabase.SaveAssets();
        return asset;
    }

    static InputActionReference AsegurarReferencia(InputActionAsset asset, string accion, string nombre)
    {
        string ruta = CarpetaRefs + "/" + nombre + ".asset";
        InputActionReference r = AssetDatabase.LoadAssetAtPath<InputActionReference>(ruta);
        if (r != null) return r;

        r = InputActionReference.Create(asset.FindAction("Player/" + accion));
        AssetDatabase.CreateAsset(r, ruta);
        return r;
    }

    static void CrearPunto(string nombre, Transform padre, Vector3 pos)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
    }

    static Canvas CrearCanvas()
    {
        GameObject go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler sc = go.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920f, 1080f);
        return c;
    }

    static Image CrearImagen(string nombre, Transform padre, Vector2 anclaMin, Vector2 anclaMax, Vector2 pos, Vector2 tam, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = anclaMin;
        rt.anchorMax = anclaMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        Image img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }
}
