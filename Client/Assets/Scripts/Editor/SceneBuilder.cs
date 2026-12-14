#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tianqi.Client.EditorTools
{
    /// <summary>生成一个带 BoardView 的棋盘场景，省得手动摆</summary>
    public static class SceneBuilder
    {
        [MenuItem("天启/生成棋盘场景")]
        public static void Build()
        {
            const string dir = "Assets/Scenes";
            const string path = dir + "/Battle.unity";

            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.07f, 0.09f);
            camGo.transform.position = new Vector3(3f, 3f, -10f);

            var boardGo = new GameObject("BoardView");
            boardGo.AddComponent<BoardView>();

            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.Refresh();

            Debug.Log($"[天启] 场景已生成: {path}");
        }
    }
}
#endif
