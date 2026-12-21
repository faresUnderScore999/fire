using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Installe les mains VR animees (pack PolyOne "Free VR Hands") sous les manettes du XR Origin.
/// Menu : Tools > Jasser > Setup VR Hands.
///
/// Le pack contient UN SEUL SkinnedMeshRenderer avec les deux mains (0,62 m de large).
/// Desactiver les os de la main opposee ne cache rien : on met donc l'os racine de la main
/// opposee (J_Left / J_Right) a l'echelle 0, ce qui ecrase ses sommets. Le poignet de la main
/// gardee est ensuite aligne sur la manette (doigts vers l'avant, paume vers l'interieur).
///
/// L'outil est relancable : il supprime les anciens HandVisual_* avant d'en recreer.
/// Il ne modifie aucun fichier du pack PolyOne ni des samples XRI.
/// </summary>
public class VRHandsSetup : EditorWindow
{
    public const string HandPrefabPath = "Assets/PolyOne/Free VR Hands/Prefabs/Free Pack - VR Hands ( Rigged ).prefab";
    public const string IdleClipPath = "Assets/PolyOne/Free VR Hands/Animation/VR Hands_Idle.anim";
    public const string OutputFolder = "Assets/prefab/Jasser";
    public const string OpenClipPath = OutputFolder + "/MainOuverte.anim";
    public const string FistClipPath = OutputFolder + "/MainFermee.anim";
    public const string ControllerPath = OutputFolder + "/Hand_Grip_Controller.controller";
    public const string InputActionsPath = "Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/XRI Default Input Actions.inputactions";

    public enum Axis { X, Y, Z }

    [System.Serializable]
    public class Settings
    {
        public Axis flexAxis = Axis.X;
        public bool positiveDirection = true;
        public float fingerAngle = 70f;
        public float thumbAngle = 40f;
        // Position du centre de la paume dans le repere de la manette (metres)
        public Vector3 palmOffset = new Vector3(0f, -0.02f, -0.03f);
        public bool hideControllerModels = true;
    }

    private Settings settings = new Settings();
    private Vector2 scroll;
    private string report = "";

    [MenuItem("Tools/Jasser/Setup VR Hands")]
    public static void Open()
    {
        GetWindow<VRHandsSetup>("Setup VR Hands");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Mains VR (PolyOne) sur les manettes du XR Origin", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        EditorGUILayout.LabelField("Pose MainFermee", EditorStyles.boldLabel);
        settings.flexAxis = (Axis)EditorGUILayout.EnumPopup("Axe de flexion local", settings.flexAxis);
        settings.positiveDirection = EditorGUILayout.Toggle("Sens positif (+)", settings.positiveDirection);
        settings.fingerAngle = EditorGUILayout.Slider("Angle par articulation", settings.fingerAngle, 0f, 120f);
        settings.thumbAngle = EditorGUILayout.Slider("Angle du pouce", settings.thumbAngle, 0f, 90f);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Placement", EditorStyles.boldLabel);
        settings.palmOffset = EditorGUILayout.Vector3Field("Centre de paume (m)", settings.palmOffset);
        settings.hideControllerModels = EditorGUILayout.Toggle("Masquer modeles manettes", settings.hideControllerModels);

        EditorGUILayout.Space();
        if (GUILayout.Button("Installer / Reinstaller les mains", GUILayout.Height(30)))
            report = Run(settings);
        if (GUILayout.Button("Regenerer seulement les poses + Animator"))
        {
            BuildPoseClips(settings);
            BuildController();
            report = "MainOuverte, MainFermee et Hand_Grip_Controller regeneres.";
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Rapport", EditorStyles.boldLabel);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.HelpBox(string.IsNullOrEmpty(report) ? "Pas encore lance." : report, MessageType.None);
        EditorGUILayout.EndScrollView();
    }

    // ------------------------------------------------------------------ Entree principale

    /// <summary>Point d'entree utilisable sans la fenetre (ligne de commande, tests).</summary>
    public static string RunDefault() => Run(new Settings());

    public static string Run(Settings s)
    {
        var log = new System.Text.StringBuilder();

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HandPrefabPath);
        if (prefab == null) return "Prefab introuvable : " + HandPrefabPath;

        var origin = Object.FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
        if (origin == null) return "Aucun XR Origin dans la scene ouverte.";

        Transform offset = origin.CameraFloorOffsetObject != null ? origin.CameraFloorOffsetObject.transform : origin.transform;
        Transform left = FindChild(offset, "Left Controller");
        Transform right = FindChild(offset, "Right Controller");
        if (left == null || right == null) return "Left/Right Controller introuvables sous " + offset.name;

        BuildPoseClips(s);
        var controller = BuildController();
        log.AppendLine("Clips/Animator : " + OpenClipPath + ", " + FistClipPath + ", " + ControllerPath);

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Setup VR Hands");

        SetupHand(left, true, prefab, controller, s, log);
        SetupHand(right, false, prefab, controller, s, log);

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(origin.gameObject.scene);
        log.AppendLine("Scene marquee modifiee : pensez a l'enregistrer.");
        return log.ToString();
    }

    // ------------------------------------------------------------------ Une main

    private static void SetupHand(Transform controllerT, bool isLeft, GameObject prefab, RuntimeAnimatorController controller, Settings s, System.Text.StringBuilder log)
    {
        string side = isLeft ? "Left" : "Right";
        string other = isLeft ? "Right" : "Left";
        log.AppendLine("--- " + controllerT.name + " ---");

        // 1. Enfants de la manette : on ne masque que le modele 3D
        foreach (Transform child in controllerT)
        {
            bool isModel = child.name.Contains("Controller Visual") || child.GetComponent("ControllerAnimator") != null;
            string status = child.gameObject.activeSelf ? "actif" : "inactif";
            if (isModel && s.hideControllerModels && child.gameObject.activeSelf)
            {
                Undo.RecordObject(child.gameObject, "Hide controller model");
                child.gameObject.SetActive(false);
                status = "MASQUE (modele de manette)";
            }
            log.AppendLine("  " + child.name + " : " + status);
        }

        // 2. Supprime les anciennes mains (doublons)
        foreach (Transform child in controllerT.Cast<Transform>().ToList())
            if (child.name.StartsWith("HandVisual"))
            {
                string oldName = child.name;
                Undo.DestroyObjectImmediate(child.gameObject);
                log.AppendLine("  ancien " + oldName + " supprime");
            }

        // 3. HandVisual_L/R + instance du prefab
        var visual = new GameObject(isLeft ? "HandVisual_L" : "HandVisual_R");
        Undo.RegisterCreatedObjectUndo(visual, "Create hand visual");
        visual.transform.SetParent(controllerT, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, visual.transform);
        instance.name = "Main_" + (isLeft ? "Gauche" : "Droite");
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;

        // 4. Masque la main opposee (un seul mesh pour les deux mains)
        Transform otherRoot = FindDeep(instance.transform, "J_" + other);
        if (otherRoot != null) otherRoot.localScale = Vector3.zero;

        // 5. Animator
        var animator = instance.GetComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        // 6. Alignement : pose Idle echantillonnee, puis poignet aligne sur la manette
        var open = AssetDatabase.LoadAssetAtPath<AnimationClip>(OpenClipPath);
        if (open != null) open.SampleAnimation(instance, 0f);
        AlignHand(instance.transform, visual.transform, side, s.palmOffset);
        if (otherRoot != null) otherRoot.localScale = Vector3.zero;

        // 7. Animation du grip
        var anim = visual.AddComponent<ControllerHandAnimator>();
        var so = new SerializedObject(anim);
        so.FindProperty("handAnimator").objectReferenceValue = animator;
        var action = FindActionReference((isLeft ? "XRI Left Interaction" : "XRI Right Interaction") + "/Select Value");
        so.FindProperty("selectValueAction").objectReferenceValue = action;
        so.ApplyModifiedPropertiesWithoutUndo();

        log.AppendLine("  " + visual.name + " cree, main " + other + " masquee, action = " + (action != null ? action.name : "INTROUVABLE"));
    }

    /// <summary>
    /// Place l'instance pour que : doigts (poignet -> Middle1) = avant de la manette (+Z),
    /// index au-dessus de l'auriculaire (paume vers l'interieur), centre de paume = palmOffset.
    /// </summary>
    private static void AlignHand(Transform instance, Transform visual, string side, Vector3 palmOffset)
    {
        Transform wrist = FindDeep(instance, "J_" + side + "_Hand");
        Transform middle = FindDeep(instance, "J_" + side + "_HandMiddle1");
        Transform index = FindDeep(instance, "J_" + side + "_HandIndex1");
        Transform pinky = FindDeep(instance, "J_" + side + "_HandPinky1");
        if (wrist == null || middle == null || index == null || pinky == null) return;

        // Repere actuel de la main (en espace monde) : doigts + axe auriculaire -> index
        Vector3 fingers = (middle.position - wrist.position).normalized;
        Vector3 across = (index.position - pinky.position).normalized;
        Quaternion current = Quaternion.LookRotation(fingers, across);

        // Repere voulu : doigts vers l'avant de la manette, index au-dessus (prise naturelle
        // de la poignee : paume vers l'interieur pour les deux mains)
        Quaternion wanted = Quaternion.LookRotation(visual.forward, visual.up);

        instance.rotation = wanted * Quaternion.Inverse(current) * instance.rotation;

        Vector3 palmCenter = (wrist.position + middle.position) * 0.5f;
        Vector3 target = visual.TransformPoint(palmOffset);
        instance.position += target - palmCenter;
    }

    // ------------------------------------------------------------------ Assets

    /// <summary>
    /// Les deux poses ne contiennent QUE des rotations : le clip Idle du pack anime aussi l'echelle
    /// des os, ce qui remettait a 1 la main opposee masquee (echelle 0) a chaque frame.
    /// </summary>
    public static void BuildPoseClips(Settings s)
    {
        BuildPoseClip(s, OpenClipPath, "MainOuverte", false);
        BuildPoseClip(s, FistClipPath, "MainFermee", true);
    }

    private static AnimationClip BuildPoseClip(Settings s, string assetPath, string clipName, bool flex)
    {
        var idle = AssetDatabase.LoadAssetAtPath<AnimationClip>(IdleClipPath);
        if (idle == null) { Debug.LogError("[VRHandsSetup] Clip Idle introuvable"); return null; }

        var clip = new AnimationClip { name = clipName, frameRate = idle.frameRate };
        Vector3 axis = s.flexAxis == Axis.X ? Vector3.right : s.flexAxis == Axis.Y ? Vector3.up : Vector3.forward;
        float sign = s.positiveDirection ? 1f : -1f;

        // Regroupe les 4 courbes de rotation de chaque os
        var bindings = AnimationUtility.GetCurveBindings(idle);
        var rotationPaths = new HashSet<string>(bindings.Where(b => b.propertyName.StartsWith("m_LocalRotation")).Select(b => b.path));

        foreach (string path in rotationPaths)
        {
            Quaternion q = new Quaternion(
                Value(idle, path, "x"), Value(idle, path, "y"), Value(idle, path, "z"), Value(idle, path, "w"));

            string bone = path.Substring(path.LastIndexOf('/') + 1);
            float angle = flex ? FlexAngle(bone, s) : 0f;
            if (angle != 0f) q = q * Quaternion.AngleAxis(sign * angle, axis);

            Set(clip, path, "x", q.x); Set(clip, path, "y", q.y);
            Set(clip, path, "z", q.z); Set(clip, path, "w", q.w);
        }

        clip.EnsureQuaternionContinuity();

        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
        if (existing != null)
        {
            EditorUtility.CopySerialized(clip, existing); // garde le GUID
            existing.name = clipName;
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssets();
            return existing;
        }
        EnsureFolder(OutputFolder);
        AssetDatabase.CreateAsset(clip, assetPath);
        AssetDatabase.SaveAssets();
        return clip;
    }

    /// <summary>Flexion par articulation : doigts 1 a 3 (pas les bouts 4, ni poignet/racine).</summary>
    private static float FlexAngle(string bone, Settings s)
    {
        if (!bone.Contains("_Hand") || bone.EndsWith("_Hand")) return 0f;
        char last = bone[bone.Length - 1];
        if (last == '4') return 0f;
        if (bone.Contains("Thumb")) return last == '1' ? 0f : s.thumbAngle;
        return s.fingerAngle;
    }

    public static AnimatorController BuildController()
    {
        var open = AssetDatabase.LoadAssetAtPath<AnimationClip>(OpenClipPath);
        var fist = AssetDatabase.LoadAssetAtPath<AnimationClip>(FistClipPath);

        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            AssetDatabase.DeleteAsset(ControllerPath);

        EnsureFolder(OutputFolder);
        var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        controller.AddParameter("Grip", AnimatorControllerParameterType.Float);

        var tree = new BlendTree
        {
            name = "Grip",
            blendType = BlendTreeType.Simple1D,
            blendParameter = "Grip",
            useAutomaticThresholds = false,
            hideFlags = HideFlags.HideInHierarchy
        };
        AssetDatabase.AddObjectToAsset(tree, controller);
        tree.AddChild(open, 0f);
        tree.AddChild(fist, 1f);

        var sm = controller.layers[0].stateMachine;
        var state = sm.AddState("Grip");
        state.motion = tree;
        state.writeDefaultValues = false;
        sm.defaultState = state;

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    // ------------------------------------------------------------------ Utilitaires

    private static InputActionReference FindActionReference(string fullName)
    {
        return AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
            .OfType<InputActionReference>()
            .FirstOrDefault(r => r.action != null && (r.action.actionMap.name + "/" + r.action.name) == fullName);
    }

    private static float Value(AnimationClip clip, string path, string c)
    {
        var curve = AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalRotation." + c));
        return curve != null && curve.length > 0 ? curve.keys[0].value : (c == "w" ? 1f : 0f);
    }

    private static void Set(AnimationClip clip, string path, string c, float v)
    {
        var curve = new AnimationCurve(new Keyframe(0f, v), new Keyframe(1f / 30f, v));
        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalRotation." + c), curve);
    }

    private static Transform FindChild(Transform parent, string name)
    {
        foreach (Transform c in parent) if (c.name == name) return c;
        return null;
    }

    private static Transform FindDeep(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        foreach (Transform c in parent)
        {
            var r = FindDeep(c, name);
            if (r != null) return r;
        }
        return null;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
