using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace LetterRun2D.Editor
{
    public static class CampaignBuild
    {
        [MenuItem("Letter Run 2D/업데이트 버전 WebGL 빌드")]
        public static void Build()
        {
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            string folder=EditorUtility.SaveFolderPanel("새 WebGL 출력 폴더 선택","","LetterRunWeb_v2");
            if(string.IsNullOrEmpty(folder))return;
            string[] scenes={"Assets/Scenes/Login.unity","Assets/Scenes/Menu.unity","Assets/Scenes/LetterTown2D.unity"};
            foreach(string scene in scenes)if(!File.Exists(scene)){Debug.LogError("필수 장면 누락: "+scene);return;}
            PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,locationPathName=folder,target=BuildTarget.WebGL,options=BuildOptions.None});
            if(report.summary.result==BuildResult.Succeeded)
            {Debug.Log("레터런 업데이트 WebGL 빌드 완료: "+folder);EditorUtility.RevealInFinder(folder);}
            else Debug.LogError("빌드 실패: Console의 첫 번째 오류를 확인하세요.");
        }
    }
}
