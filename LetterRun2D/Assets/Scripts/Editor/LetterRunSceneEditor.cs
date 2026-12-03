using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LetterRun2D
{
    public static class LetterRunSceneEditor
    {
        const string MenuPath = "LetterRun/현재 씬 편집 준비";

        [MenuItem(MenuPath, true)]
        static bool CanPrepare()
        {
            var scene = SceneManager.GetActiveScene();
            return !EditorApplication.isPlayingOrWillChangePlaymode && SceneManager.sceneCount == 1
                && PrefabStageUtility.GetCurrentPrefabStage() == null
                && (scene.path == "Assets/Scenes/Login.unity" || scene.path == "Assets/Scenes/Menu.unity"
                    || scene.path == "Assets/Scenes/LetterTown2D.unity");
        }

        [MenuItem(MenuPath)]
        static void Prepare()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name == "LetterTown2D")
            {
                var existing = EditableVillage.InScene(scene);
                if (existing != null) { Selection.activeGameObject = existing.gameObject; return; }
                var game = UnityEngine.Object.FindFirstObjectByType<DeliveryGame>(FindObjectsInactive.Include);
                if (game == null) throw new InvalidOperationException("씬에서 DeliveryGame을 찾지 못했습니다.");
                var village = new GameObject("마을 배치").AddComponent<EditableVillage>();
                AdventureTown.DrawVillage(village.transform);
                SaveResidentSprites(village);
                AdventureTown.HideOriginalMap(game);
                var starts = new[] {new Vector2(0,-7.8f),new Vector2(0,6.4f),new Vector2(4.8f,-.6f),new Vector2(-4.8f,-6.3f)};
                for (int i = 0; i < starts.Length; i++)
                {
                    var marker = new GameObject("우체통 위치 " + (i + 1)).transform;
                    marker.SetParent(village.transform, false);
                    marker.localPosition = starts[i];
                    village.mailboxes[i] = marker;
                }
                Selection.activeGameObject = village.gameObject;
            }
            else
            {
                Component label;
                if (scene.name == "Login")
                {
                    var auth = UnityEngine.Object.FindFirstObjectByType<AuthManager>(FindObjectsInactive.Include);
                    PostalFrontEnd.Login(auth);
                    label = auth.statusText;
                }
                else
                {
                    var menu = UnityEngine.Object.FindFirstObjectByType<MenuUI>(FindObjectsInactive.Include);
                    PostalFrontEnd.Menu(menu);
                    label = menu.uidText;
                }
                var card = label.GetComponentInParent<PostalCardFit>(true);
                if (card == null) throw new InvalidOperationException("기존 버튼의 On Click 연결을 확인하세요.");
                Selection.activeGameObject = card.gameObject;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("현재 씬의 배치를 준비했습니다. 수정 후 씬을 저장하세요.");
        }

        static void SaveResidentSprites(EditableVillage village)
        {
            // Sprite.Create returns transient objects. Give each portrait a project asset
            // so references survive both scene reload and a player build.
            foreach (var renderer in village.GetComponentsInChildren<SpriteRenderer>())
            {
                if (renderer.sprite == null || AssetDatabase.Contains(renderer.sprite)) continue;
                const string folder = "Assets/LetterRunPortraits";
                if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "LetterRunPortraits");
                var sprite = renderer.sprite;
                var path = folder + "/resident_" + (int)sprite.rect.x + "_" + (int)sprite.rect.y + ".asset";
                var saved = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (saved == null)
                {
                    saved = UnityEngine.Object.Instantiate(sprite);
                    AssetDatabase.CreateAsset(saved, path);
                }
                renderer.sprite = saved;
            }
        }
    }
}
