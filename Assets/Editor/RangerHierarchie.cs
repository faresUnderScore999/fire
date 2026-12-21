using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

public class RangerHierarchie
{
    [MenuItem("Outils/Ranger Hierarchie")]
    static void Ranger()
    {
        Scene scene = SceneManager.GetActiveScene();
        GameObject[] racines = scene.GetRootGameObjects();

        foreach (GameObject r in racines)
            if (r.name == "ENVIRONNEMENT")
            {
                Debug.LogWarning("Hierarchie deja rangee ! Ne clique qu'une seule fois.");
                return;
            }

        Transform env = Groupe("ENVIRONNEMENT");
        Transform gameplay = Groupe("GAMEPLAY");
        Transform logique = Groupe("LOGIQUE");
        Transform ui = Groupe("UI");

        string[] dansEnv = { "Sol", "Mur_Fond", "Mur_Gauche", "Mur_Droit", "Mur_Avant", "Decor", "DecorSalle", "VilleAutour", "CamionPC" };
        string[] dansGameplay = { "Joueur", "PNJ", "Feu", "Extincteur", "Sortie", "ZoneFeu", "PanneauAlerte" };
        string[] dansLogique = { "ScenarioManager", "NavMesh" };
        string[] dansUI = { "Canvas", "EventSystem" };

        int n = 0;
        n += Deplacer(racines, dansEnv, env);
        n += Deplacer(racines, dansGameplay, gameplay);
        n += Deplacer(racines, dansLogique, logique);
        n += Deplacer(racines, dansUI, ui);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("Hierarchie rangee : " + n + " objets deplaces et scene sauvegardee !");
    }

    static Transform Groupe(string nom)
    {
        GameObject g = new GameObject(nom);
        g.transform.position = Vector3.zero;
        g.transform.rotation = Quaternion.identity;
        g.transform.localScale = Vector3.one;
        return g.transform;
    }

    static int Deplacer(GameObject[] racines, string[] noms, Transform parent)
    {
        int compte = 0;
        foreach (string nom in noms)
        {
            bool trouve = false;
            foreach (GameObject o in racines)
            {
                if (o != null && o.name == nom)
                {
                    o.transform.SetParent(parent, true);   // garde la position du monde
                    trouve = true;
                    compte++;
                    break;
                }
            }
            if (!trouve) Debug.LogWarning("Objet non trouve a la racine : " + nom);
        }
        return compte;
    }
}