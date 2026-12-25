using UnityEditor;
using UnityEditor.SceneManagement;

namespace SnowVillage.EditorTools
{
    public static class SnowVillageMenu
    {
        [MenuItem("눈마을/게임 시작", priority = 0)]
        static void Play()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(SceneBaker.ScenePath); EditorApplication.isPlaying = true;
        }
        [MenuItem("눈마을/씬 열기", priority = 1)]
        static void Open() { if (!EditorApplication.isPlaying && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(SceneBaker.ScenePath); }
        [MenuItem("눈마을/진행 기록 지우기", priority = 20)]
        static void ClearSave() => Save.Clear();
        [MenuItem("눈마을/모든 스노우볼 열기", priority = 21)]
        static void Unlock() => Save.Unlocked = 3;
        [MenuItem("눈마을/프리팹과 씬 처음부터 다시 만들기…", priority = 100)]
        static void Rebuild()
        {
            if (EditorApplication.isPlaying) return;
            if (EditorUtility.DisplayDialog("다시 만들기", "프리팹과 SnowVillage 씬을 처음 상태로 다시 만듭니다.\n직접 옮기거나 고친 내용은 사라져요.", "다시 만들기", "취소")) SceneBaker.BakeAll();
        }
    }
}
