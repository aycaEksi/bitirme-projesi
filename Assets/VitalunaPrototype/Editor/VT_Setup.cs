#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Vitaluna.EditorTools
{
    /// <summary>Proje çizimlerini Resources'a kopyalar, ayarları yapar, ana sahneyi kurar ve Build Settings'e ekler.</summary>
    [InitializeOnLoad]
    public static class VT_Setup
    {
        const string Root = "Assets/VitalunaPrototype";
        const string ArtDst = Root + "/Resources/VitalunaArt";
        const string ScenePath = Root + "/Scenes/VitalunaMain.unity";

        static VT_Setup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!File.Exists(ScenePath) || !Directory.Exists(ArtDst)) Setup(false);
            };
        }

        [MenuItem("Vitaluna/1) Kurulum (cizimleri kopyala + sahneyi olustur)")]
        public static void SetupMenu() { Setup(true); }

        [MenuItem("Vitaluna/2) Oyunu Baslat")]
        public static void PlayMenu()
        {
            if (!File.Exists(ScenePath)) Setup(false);
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.isPlaying = true;
        }

        static void Setup(bool verbose)
        {
            int copied = 0;
            Directory.CreateDirectory(ArtDst);
            Directory.CreateDirectory(Root + "/Scenes");
            var seen = new HashSet<string>();
            foreach (var dir in new[] { "Characters", "Collectables", "Interactables", "Props", "Tiles", "UI", "Backgrounds" })
            {
                string src = "Assets/Art/" + dir;
                if (!Directory.Exists(src)) continue;
                foreach (var f in Directory.GetFiles(src, "*.png", SearchOption.AllDirectories))
                {
                    string name = Path.GetFileName(f);
                    if (!seen.Add(name)) continue;               // aynı ad ikinci kez gelirse atla
                    string dst = ArtDst + "/" + name;
                    if (!File.Exists(dst) || new FileInfo(dst).Length != new FileInfo(f).Length) { File.Copy(f, dst, true); copied++; }
                }
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // StreamingAssets/vitaluna_server.txt (sunucu adresi)
            Directory.CreateDirectory("Assets/StreamingAssets");
            string cfg = "Assets/StreamingAssets/vitaluna_server.txt";
            if (!File.Exists(cfg)) File.WriteAllText(cfg, "http://127.0.0.1:8000");

#if UNITY_2022_2_OR_NEWER
            PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;   // yerel test icin http
#endif
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            // sahne
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 8.4375f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();
            var game = new GameObject("Vitaluna");
            game.AddComponent<VitalunaGame>();
            EditorSceneManager.SaveScene(scene, ScenePath);

            // build settings: bizim sahne en basta
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == ScenePath);
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();

            Debug.Log("[Vitaluna] Kurulum tamam. Kopyalanan cizim: " + copied + ". Sahne: " + ScenePath + "  -> Vitaluna menusunden 'Oyunu Baslat'.");
            if (verbose) EditorUtility.DisplayDialog("Vitaluna", "Kurulum tamam.\n\nCizimler kopyalandi: " + copied + "\nSahne: " + ScenePath + "\n\nUst menuden Vitaluna > 2) Oyunu Baslat.", "Tamam");
        }
    }

    /// <summary>Kopyalanan cizimleri okunabilir, sikistirmasiz, Point filtreli iceri alir.</summary>
    public class VT_ArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("VitalunaPrototype/Resources/VitalunaArt")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.isReadable = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.maxTextureSize = 4096;
        }
    }
}
#endif
