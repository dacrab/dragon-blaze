using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DragonBlaze.EditorTools
{
    /// <summary>Applies the project audio import standard and exposes a quick QoL validation check.</summary>
    public sealed class ProjectAudioPostprocessor : AssetPostprocessor
    {
        void OnPreprocessAudio()
        {
            if (assetPath.StartsWith("Assets/Audio/Music/")) ApplyMusic((AudioImporter)assetImporter);
            else if (assetPath.StartsWith("Assets/Audio/SFX/")) ApplySfx((AudioImporter)assetImporter);
        }

        internal static void ApplyMusic(AudioImporter importer)
        {
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.75f;
            settings.preloadAudioData = false;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = false;
        }

        internal static void ApplySfx(AudioImporter importer)
        {
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.quality = 1f;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = false;
        }
    }

    public static class ProjectQoL
    {
        [MenuItem("Tools/Dragon Blaze/Reapply Audio Import Rules")]
        public static void ReapplyAudioRules()
        {
            int count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not AudioImporter importer) continue;
                if (path.StartsWith("Assets/Audio/Music/")) ProjectAudioPostprocessor.ApplyMusic(importer);
                else ProjectAudioPostprocessor.ApplySfx(importer);
                importer.SaveAndReimport();
                count++;
            }
            Debug.Log($"[QoL] Reapplied audio import rules to {count} clips.");
        }

        [MenuItem("Tools/Dragon Blaze/Validate Project QoL")]
        public static void ValidateProject()
        {
            var issues = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var root = PrefabUtility.LoadPrefabContents(path);
                try { CheckRoot(path, root, issues); }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }

            foreach (var scenePath in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var already = SceneManager.GetSceneByPath(scenePath);
                if (already.isLoaded)
                {
                    foreach (var root in already.GetRootGameObjects()) CheckRoot(scenePath, root, issues);
                    continue;
                }
                var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                foreach (var root in scene.GetRootGameObjects()) CheckRoot(scenePath, root, issues);
                EditorSceneManager.CloseScene(scene, true);
            }

            foreach (var layer in new[] { "Background", "Ground", "Wall", "Player", "Enemy", "UI" })
                if (LayerMask.NameToLayer(layer) < 0) issues.Add($"Missing layer: {layer}");

            foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets/Animation" }))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                {
                    if (binding.propertyName != "m_Sprite") continue;
                    foreach (var key in AnimationUtility.GetObjectReferenceCurve(clip, binding))
                        if (key.value == null) issues.Add($"{clip.name}: missing sprite keyframe at {key.time:0.###}s");
                }
            }

            if (issues.Count == 0) Debug.Log("[QoL] Validation passed: prefabs, scenes, sprites and animations look clean.");
            else Debug.LogWarning($"[QoL] Validation found {issues.Count} issue(s):\n" + string.Join("\n", issues.Take(30)));
        }

        static void CheckRoot(string path, GameObject root, List<string> issues)
        {
            string name = System.IO.Path.GetFileName(path);
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.GetComponents<Component>().Any(c => c == null))
                    issues.Add($"{name}: {t.name} has a missing script/component");
                var sr = t.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite == null)
                    issues.Add($"{name}: {sr.name} has an empty SpriteRenderer sprite");
                if (t.GetComponent<Text>() != null)
                    issues.Add($"{name}: {t.name} still uses legacy UI Text");
                var tmp = t.GetComponent<TMP_Text>();
                if (tmp != null)
                {
                    if (tmp.font == null) issues.Add($"{name}: {t.name} has no TMP font");
                    else if (tmp.text != null && tmp.text.Any(c => !char.IsWhiteSpace(c) && !tmp.font.HasCharacter(c)))
                        issues.Add($"{name}: {t.name} contains glyphs missing from {tmp.font.name}");
                }
            }
        }
    }
}
