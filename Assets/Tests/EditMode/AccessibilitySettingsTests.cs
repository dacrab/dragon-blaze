using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using Core.Settings;
using Gameplay.Items.PowerUps;
using Gameplay.Items.Collectibles;

namespace DragonBlaze.Tests
{
    public class AccessibilitySettingsTests
    {
        bool originalShake, originalHitStop, originalPostFx;

        [SetUp]
        public void Setup()
        {
            originalShake = AccessibilitySettings.ScreenShake;
            originalHitStop = AccessibilitySettings.HitStop;
            originalPostFx = AccessibilitySettings.PostFx;
        }

        [TearDown]
        public void Teardown()
        {
            if (AccessibilitySettings.ScreenShake != originalShake) AccessibilitySettings.ToggleScreenShake();
            if (AccessibilitySettings.HitStop != originalHitStop) AccessibilitySettings.ToggleHitStop();
            if (AccessibilitySettings.PostFx != originalPostFx) AccessibilitySettings.TogglePostFx();
        }

        [Test]
        public void Toggles_FlipPersistAndUpdateLabels()
        {
            bool startShake = AccessibilitySettings.ScreenShake;
            AccessibilitySettings.ToggleScreenShake();
            Assert.AreEqual(!startShake, AccessibilitySettings.ScreenShake, "Screen shake toggle should flip");
            Assert.AreEqual(startShake ? 0 : 1, PlayerPrefs.GetInt("access.screenShake", 1), "Screen shake should persist");
            Assert.AreEqual(AccessibilitySettings.ScreenShake ? "SCREEN SHAKE: ON" : "SCREEN SHAKE: OFF", AccessibilitySettings.ScreenShakeLabel);

            bool startHitStop = AccessibilitySettings.HitStop;
            AccessibilitySettings.ToggleHitStop();
            Assert.AreEqual(!startHitStop, AccessibilitySettings.HitStop, "Hit-stop toggle should flip");
            Assert.AreEqual(AccessibilitySettings.HitStop ? "HIT STOP: ON" : "HIT STOP: OFF", AccessibilitySettings.HitStopLabel);

            bool startPostFx = AccessibilitySettings.PostFx;
            AccessibilitySettings.TogglePostFx();
            Assert.AreEqual(!startPostFx, AccessibilitySettings.PostFx, "Post-FX toggle should flip");
            Assert.AreEqual(AccessibilitySettings.PostFx ? "POST FX: ON" : "POST FX: OFF", AccessibilitySettings.PostFxLabel);
        }

        [Test]
        public void DamagePowerUp_AssetsAreWired()
        {
            var powerUp = Resources.Load<PowerUpSO>("PowerUps/DamagePowerUp");
            Assert.IsInstanceOf<DamagePowerUp>(powerUp, "DamagePowerUp asset missing");
            Assert.AreEqual(2f, ((MultiplierPowerUp)powerUp!).multiplier, 0.001f);

            var effectAsset = Resources.Load<PowerUpCollectibleEffect>("Collectibles/Damage");
            Assert.IsNotNull(effectAsset, "Damage collectible effect asset missing");
            var effectSo = new SerializedObject(effectAsset);
            Assert.AreSame(powerUp, effectSo.FindProperty("powerUp").objectReferenceValue);
            Assert.IsNotNull(effectSo.FindProperty("icon").objectReferenceValue, "Damage collectible needs an icon");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Collectibles/DamageBoost.prefab");
            Assert.IsNotNull(prefab, "DamageBoost prefab missing");
            var collectible = prefab.GetComponent<Collectible>();
            Assert.IsNotNull(collectible, "DamageBoost prefab needs a Collectible");
            var collectibleSo = new SerializedObject(collectible);
            Assert.AreSame(effectAsset, collectibleSo.FindProperty("effect").objectReferenceValue);
        }
    }
}
