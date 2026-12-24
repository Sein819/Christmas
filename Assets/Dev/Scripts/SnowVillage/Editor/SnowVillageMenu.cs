using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace SnowVillage.EditorTools
{
    public static class SnowVillageMenu
    {
        const string ScenePath = "Assets/Scenes/SnowVillage.unity";

        [MenuItem("눈마을/게임 시작")]
        static void Play()
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("눈마을/빌드 목록에 씬 추가")]
        static void AddToBuild()
        {
            var list = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        [MenuItem("눈마을/진행 기록 지우기")]
        static void ClearSave() => UnityEngine.PlayerPrefs.DeleteKey("SnowVillage.Unlocked");
    }
}
