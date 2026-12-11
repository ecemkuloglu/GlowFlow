using GlowFlow.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GlowFlow.EditorTools
{
    public static class GlowFlowMenu
    {
        private const string ScenePath = "Assets/GlowFlow/Scenes/GlowFlow_Prototype.unity";

        [MenuItem("Glow Flow/Create Prototype Scene", priority = 0)]
        public static void CreatePrototypeScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            new GameObject("GlowFlow").AddComponent<GameController>();

            if (!AssetDatabase.IsValidFolder("Assets/GlowFlow/Scenes"))
                AssetDatabase.CreateFolder("Assets/GlowFlow", "Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Glow Flow sahnesi oluşturuldu: " + ScenePath + " — Play'e bas.");
        }

        [MenuItem("Glow Flow/Create Skin Asset", priority = 10)]
        public static void CreateSkin()
        {
            const string path = "Assets/GlowFlow/Resources/GlowFlowSkin.asset";
            var existing = AssetDatabase.LoadAssetAtPath<GlowFlowSkin>(path);
            if (existing == null)
            {
                existing = ScriptableObject.CreateInstance<GlowFlowSkin>();
                AssetDatabase.CreateAsset(existing, path);
                AssetDatabase.SaveAssets();
                Debug.Log("Skin oluşturuldu: " + path + " — sprite, ses ve fontu Inspector'dan ata.");
            }
            Selection.activeObject = existing;
            EditorGUIUtility.PingObject(existing);
        }

        [MenuItem("Glow Flow/Reset Progress", priority = 20)]
        public static void ResetProgress()
        {
            GlowFlow.Game.Progress.ResetAll();
            Debug.Log("Glow Flow ilerlemesi sıfırlandı (level 1, 0 yıldız).");
        }
    }
}
