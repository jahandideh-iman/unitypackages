using System.Linq;
using Arman.PrototypeKit.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Arman.PrototypeKit.Tests.Editor
{
    public class SceneScaffoldTests
    {
        private const string Folder = "Assets/PrototypeKitSceneTest";
        private EditorBuildSettingsScene[] _scenes = null!;

        [SetUp]
        public void SetUp() => _scenes = EditorBuildSettings.scenes;

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorBuildSettings.scenes = _scenes;
            AssetDatabase.DeleteAsset(Folder);
        }

        [Test]
        public void SceneScaffold_CreatesCameraEventSystemAndRoot_AndSetsTheBuildScene()
        {
            var path = Folder + "/Scenes/Game.unity";
            var background = new Color(0.13f, 0.1f, 0.08f);

            var scene = SceneScaffold.Build(path, background, typeof(AudioSource));

            Assert.That(scene.path, Is.EqualTo(path));
            Assert.That(
                AssetDatabase.LoadAssetAtPath<SceneAsset>(path),
                Is.Not.Null,
                "the scene was not saved"
            );
            var roots = scene.GetRootGameObjects();
            var camera = roots.Select(r => r.GetComponent<Camera>()).Single(c => c != null);
            Assert.That(camera.CompareTag("MainCamera"), Is.True);
            Assert.That(camera.orthographic, Is.True);
            Assert.That(camera.clearFlags, Is.EqualTo(CameraClearFlags.SolidColor));
            Assert.That(camera.backgroundColor, Is.EqualTo(background));
            Assert.That(camera.transform.position, Is.EqualTo(new Vector3(0, 0, -10)));
            var events = roots.Select(r => r.GetComponent<EventSystem>()).Single(e => e != null);
            Assert.That(events.GetComponent<InputSystemUIInputModule>(), Is.Not.Null);
            var root = roots.Single(r => r.name == "Root");
            Assert.That(root.GetComponent<AudioSource>(), Is.Not.Null);
            Assert.That(
                EditorBuildSettings.scenes.Select(s => (s.path, s.enabled)),
                Is.EqualTo(new[] { (path, true) })
            );
        }
    }
}
