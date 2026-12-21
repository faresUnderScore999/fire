using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;

public class ReparerAnimation
{
    [MenuItem("Outils/Reparer Animation Joueur")]
    static void Reparer()
    {
        GameObject joueur = GameObject.FindWithTag("Player");
        if (joueur == null) { Debug.LogError("Joueur introuvable !"); return; }

        Animator anim = joueur.GetComponentInChildren<Animator>();
        if (anim == null) { Debug.LogError("Aucun Animator sous Joueur ! Ajoute un Animator sur le personnage (Add Component)."); return; }

        // Fichier du modele utilise par le personnage
        GameObject src = PrefabUtility.GetCorrespondingObjectFromSource(anim.gameObject);
        if (src == null) { Debug.LogError("Le personnage doit venir d'un fichier .fbx (glisse-le depuis Project)."); return; }
        string modelPath = AssetDatabase.GetAssetPath(src);

        // Fichier d'animation Walking
        string baseName = Path.GetFileNameWithoutExtension(modelPath).Replace(" (1)", "");
        string walkPath = null;
        foreach (string guid in AssetDatabase.FindAssets("@Walking", new[] { "Assets/Personnage" }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (!p.EndsWith(".fbx")) continue;
            if (walkPath == null) walkPath = p;
            if (p.Contains(baseName + "@")) { walkPath = p; break; }
        }
        if (walkPath == null) { Debug.LogError("Aucun fichier '@Walking.fbx' dans Assets/Personnage !"); return; }

        // Modele et animation en Humanoid
        SetHumanoid(modelPath, false);
        SetHumanoid(walkPath, true);

        // Clip Walking
        AnimationClip clip = null;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(walkPath))
            if (o is AnimationClip c && !c.name.StartsWith("__preview__")) { clip = c; break; }
        if (clip == null) { Debug.LogError("Clip d'animation introuvable dans " + walkPath); return; }

        // Avatar du modele
        Avatar avatar = null;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(modelPath))
            if (o is Avatar a && a.isHuman) { avatar = a; break; }
        if (avatar == null) { Debug.LogError("Avatar Humanoid introuvable. Verifie Rig > Humanoid sur " + modelPath); return; }

        // Nouveau controller
        string ctrlPath = "Assets/Personnage/JoueurAnimAuto.controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null) AssetDatabase.DeleteAsset(ctrlPath);
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("marche", AnimatorControllerParameterType.Bool);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState repos = sm.AddState("Repos");
        repos.motion = clip;
        repos.speed = 0f;                       // image figee = personnage debout

        AnimatorState marche = sm.AddState("Walking");
        marche.motion = clip;
        sm.defaultState = repos;

        AnimatorStateTransition t1 = repos.AddTransition(marche);
        t1.hasExitTime = false;
        t1.duration = 0.1f;
        t1.AddCondition(AnimatorConditionMode.If, 0, "marche");

        AnimatorStateTransition t2 = marche.AddTransition(repos);
        t2.hasExitTime = false;
        t2.duration = 0.1f;
        t2.AddCondition(AnimatorConditionMode.IfNot, 0, "marche");

        // Brancher sur le personnage
        anim.runtimeAnimatorController = ctrl;
        anim.avatar = avatar;
        anim.applyRootMotion = false;
        EditorUtility.SetDirty(anim);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("Animation reparee ! Modele : " + modelPath + " | Animation : " + walkPath);
    }

    static void SetHumanoid(string path, bool boucle)
    {
        ModelImporter mi = AssetImporter.GetAtPath(path) as ModelImporter;
        if (mi == null) return;
        mi.animationType = ModelImporterAnimationType.Human;
        if (boucle)
        {
            ModelImporterClipAnimation[] clips = mi.clipAnimations;
            if (clips == null || clips.Length == 0) clips = mi.defaultClipAnimations;
            foreach (ModelImporterClipAnimation c in clips) c.loopTime = true;
            mi.clipAnimations = clips;
        }
        mi.SaveAndReimport();
    }
}