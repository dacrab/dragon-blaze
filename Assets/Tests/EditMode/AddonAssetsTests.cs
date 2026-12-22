using System.Linq;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Tilemaps;
using UnityEngine.U2D;
using Core.Managers;

namespace DragonBlaze.Tests
{
    public class AddonAssetsTests
    {
        [TestCase("Mountain")]
        [TestCase("Desert")]
        [TestCase("Snow")]
        [TestCase("Graveyard")]
        public void RuleTile_HasAllSixteenMaskRules(string biome)
        {
            var tile = AssetDatabase.LoadAssetAtPath<RuleTile>($"Assets/Tiles/HD/{biome}/RuleTile_{biome}.asset");
            Assert.IsNotNull(tile, $"{biome} RuleTile missing");
            Assert.IsNotNull(tile.m_DefaultSprite, $"{biome} RuleTile has no default sprite");
            Assert.AreEqual(16, tile.m_TilingRules.Count, $"{biome} RuleTile should cover every cardinal mask");

            foreach (var rule in tile.m_TilingRules)
            {
                Assert.AreEqual(1, rule.m_Sprites.Length, $"{biome} rule {rule.m_Id} has no sprite");
                Assert.IsNotNull(rule.m_Sprites[0], $"{biome} rule {rule.m_Id} has a missing sprite");
                Assert.AreEqual(4, rule.m_NeighborPositions.Count, $"{biome} rule {rule.m_Id} should match four neighbors");
                Assert.AreEqual(4, rule.m_Neighbors.Count, $"{biome} rule {rule.m_Id} has incomplete neighbors");
                Assert.AreEqual(Tile.ColliderType.Sprite, rule.m_ColliderType, $"{biome} rule {rule.m_Id} lost tile collision");
            }
        }

        [TestCase("UI")]
        [TestCase("Collectibles")]
        [TestCase("Tiles_Mountain")]
        [TestCase("Tiles_Desert")]
        [TestCase("Tiles_Snow")]
        [TestCase("Tiles_Graveyard")]
        public void SpriteAtlas_PacksSpritesAndBuilds(string name)
        {
            Assert.AreEqual(SpritePackerMode.SpriteAtlasV2, EditorSettings.spritePackerMode,
                "Sprite Atlas V2 packing must be enabled");
            string path = $"Assets/Art/Atlases/{name}.spriteatlasv2";
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
            Assert.IsNotNull(atlas, $"{path} missing");
            var packables = SpriteAtlasExtensions.GetPackables(atlas);
            Assert.IsNotNull(packables);
            Assert.Greater(packables.Length, 0, $"{name} has no packable sprites");
            Assert.Greater(atlas.spriteCount, 0, $"{name} did not bind any sprites");
            var importer = AssetImporter.GetAtPath(path) as SpriteAtlasImporter;
            Assert.IsNotNull(importer, $"{name} has no SpriteAtlasImporter");
            Assert.IsTrue(importer.includeInBuild, $"{name} must be included in builds");
        }

        [Test]
        public void AudioMixer_HasGroupsAndExposedVolumes()
        {
            var mixer = Resources.Load<AudioMixer>("GameMixer");
            Assert.IsNotNull(mixer, "Resources/GameMixer.mixer missing");
            Assert.AreEqual(1, mixer.FindMatchingGroups("Master/Music").Length, "Music group missing");
            Assert.AreEqual(1, mixer.FindMatchingGroups("Master/SFX").Length, "SFX group missing");
            foreach (var parameter in new[] { "MasterVolume", "MusicVolume", "SFXVolume" })
                Assert.IsTrue(mixer.GetFloat(parameter, out _), $"Mixer parameter {parameter} is not exposed");
        }

        [Test]
        public void AudioManager_LinearToDecibels_MapsEndpoints()
        {
            Assert.AreEqual(-80f, AudioManager.ToDecibels(0f), 0.001f);
            Assert.AreEqual(0f, AudioManager.ToDecibels(1f), 0.001f);
            Assert.AreEqual(Mathf.Log10(0.5f) * 20f, AudioManager.ToDecibels(0.5f), 0.001f);
        }

        [Test]
        public void CameraPrefab_UsesModernCinemachineComponents()
        {
            var camera = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Camera/CinemachineCamera.prefab");
            Assert.IsNotNull(camera, "CinemachineCamera.prefab missing");
            Assert.IsNotNull(camera.GetComponent<CinemachineCamera>(), "Camera prefab needs CinemachineCamera");
            Assert.IsNotNull(camera.GetComponent<CinemachinePositionComposer>(), "Camera prefab needs CinemachinePositionComposer");
            Assert.IsNotNull(camera.GetComponent<CinemachineConfiner2D>(), "Camera prefab needs CinemachineConfiner2D");
            Assert.IsNull(camera.transform.Find("cm"), "Legacy Cinemachine pipeline child should be removed");
            Assert.IsFalse(camera.GetComponentsInChildren<MonoBehaviour>(true).Any(m => m != null
                    && (m.GetType().Name == "CinemachineVirtualCamera"
                        || m.GetType().Name == "CinemachinePipeline"
                        || m.GetType().Name == "CinemachineFramingTransposer")),
                "Camera prefab still contains deprecated Cinemachine components");
        }

        [Test]
        public void CameraAndPlayerPrefabs_HaveImpulseWiring()
        {
            var camera = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Camera/CinemachineCamera.prefab");
            Assert.IsNotNull(camera, "CinemachineCamera.prefab missing");
            var listener = camera.GetComponent<CinemachineImpulseListener>();
            Assert.IsNotNull(listener, "Camera needs CinemachineImpulseListener");
            Assert.AreEqual(1, listener.ChannelMask);
            Assert.IsTrue(listener.Use2DDistance);

            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player.prefab");
            Assert.IsNotNull(player, "Player.prefab missing");
            var source = player.GetComponent<CinemachineImpulseSource>();
            Assert.IsNotNull(source, "Player needs CinemachineImpulseSource");
            Assert.AreEqual(1, source.ImpulseDefinition.ImpulseChannel);
        }
    }
}
