using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
namespace LetterRun2D.Editor
{
    [InitializeOnLoad]
    public static class LoginEntrySetup
    {
        const string Login="Assets/Scenes/Login.unity";
        static LoginEntrySetup(){EditorApplication.delayCall+=Apply;}
        [MenuItem("Letter Run 2D/로그인부터 실행 설정")]
        public static void Apply()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(EditorApplication.isCompiling||EditorApplication.isUpdating){EditorApplication.delayCall+=Apply;return;}
            var scene=AssetDatabase.LoadAssetAtPath<SceneAsset>(Login);if(scene==null)return;
            EditorSceneManager.playModeStartScene=scene;
            var scenes=new List<EditorBuildSettingsScene>{new EditorBuildSettingsScene(Login,true)};
            foreach(var s in EditorBuildSettings.scenes)if(s.path!=Login)scenes.Add(s);
            foreach(var path in new[]{"Assets/Scenes/Menu.unity","Assets/Scenes/LetterTown2D.unity"})
            {
                var existing=scenes.Find(s=>s.path==path);
                if(existing!=null)existing.enabled=true;
                else if(AssetDatabase.LoadAssetAtPath<SceneAsset>(path)!=null)scenes.Add(new EditorBuildSettingsScene(path,true));
            }
            EditorBuildSettings.scenes=scenes.ToArray();
        }
        [MenuItem("Letter Run 2D/현재 씬부터 실행 (개발용)")]
        public static void CurrentScene(){EditorSceneManager.playModeStartScene=null;}
    }
}
