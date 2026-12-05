using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace Arman.PrototypeKit.Editor
{
    /// <summary>Builds a game's one scene from code, so it never needs hand-editing.</summary>
    public static class SceneScaffold
    {
        /// <summary>
        /// A new scene at <paramref name="scenePath"/> with an orthographic main camera clearing to
        /// <paramref name="background"/>, an Input System event system, and a <c>Root</c> object carrying
        /// <paramref name="rootComponents"/> (the game's bootstrap). It is saved and made the only build
        /// scene. Call it from a game's menu item.
        /// </summary>
        public static Scene Build(string scenePath, Color background, params Type[] rootComponents)
        {
            EnsureFolder(Path.GetDirectoryName(scenePath)!.Replace('\\', '/'));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Main Camera", typeof(Camera)) { tag = "MainCamera" };
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            cameraObject.transform.position = new Vector3(0, 0, -10);
            cameraObject.AddComponent<AudioListener>();

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            new GameObject("Root", rootComponents);

            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            AssetDatabase.SaveAssets();
            return scene;
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var parent = Path.GetDirectoryName(folder)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
