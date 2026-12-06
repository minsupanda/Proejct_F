using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectF.Combat;
using ProjectF.Economy;
using ProjectF.Invasion;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ProjectF.Tests
{
    public sealed class MilitiaShieldTests
    {
        private EstateArmory armory;
        private EstateStockpile stock;
        private UnitCombat soldier;
        private PortalInvasion invasion;
        private InputTestFixture input;
        private Mouse mouse;
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            input = new InputTestFixture();
            input.Setup();
            mouse = InputSystem.AddDevice<Mouse>();
            InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("BasicCombat");
            yield return null;
            armory = Object.FindAnyObjectByType<EstateArmory>();
            stock = Object.FindAnyObjectByType<EstateStockpile>();
            invasion = Object.FindAnyObjectByType<PortalInvasion>();
            soldier = Object.FindObjectsByType<UnitCombat>().First(u => u.IsRegularSoldier);
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("SampleScene");
            input.TearDown();
        }
        private IEnumerator Click(Vector2 point)
        {
            foreach (ushort buttons in new ushort[]{0, 1, 0})
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = buttons });
                yield return null;
                yield return null;
            }
        }
        [UnityTest]
        public IEnumerator CraftChargesOnceAndFinishesBeforeWoodObservers()
        {
            int notifications = 0;
            Action listener = () =>
            {
                notifications++;
                Assert.That(stock.Wood, Is.EqualTo(70));
                Assert.That(soldier.ShieldReduction, Is.EqualTo(2));
                Assert.That(armory.TryIssue(soldier), Is.False);
            };
            stock.Changed += listener;
            try { Assert.That(armory.TryIssue(soldier), Is.True); }
            finally { stock.Changed -= listener; }
            Assert.That(armory.TryIssue(soldier), Is.False);
            Assert.That(notifications, Is.EqualTo(1));
            yield return null;
        }
        [UnityTest]
        public IEnumerator PauseLordAndMissingWoodCannotPurchase()
        {
            var lord = Object.FindAnyObjectByType<LordGrowth>().GetComponent<UnitCombat>();
            Assert.That(armory.TryIssue(lord), Is.False);
            Time.timeScale = 0;
            Assert.That(armory.TryIssue(soldier), Is.False);
            Time.timeScale = 1;
            stock.TrySpendWood(71);
            Assert.That(armory.TryIssue(soldier), Is.False);
            Assert.That(soldier.ShieldReduction, Is.Zero);
            Assert.That(stock.Wood, Is.EqualTo(9));
            yield return null;
        }
        [UnityTest]
        public IEnumerator ShieldReducesOnlyHostileHitsToAtLeastOneDamage()
        {
            Assert.That(armory.TryIssue(soldier), Is.True);
            Assert.That(invasion.Begin(), Is.True);
            var other = Object.FindObjectsByType<UnitCombat>().First(u => u.IsRegularSoldier && u != soldier);
            Assert.That(armory.TryIssue(other), Is.False);
            float deadline = Time.realtimeSinceStartup + 12;
            while (invasion.Members.Count == 0 && Time.realtimeSinceStartup < deadline) yield return null;
            var enemy = invasion.Members.First();
            int health = soldier.Health;
            soldier.ReceiveDamage(7, enemy);
            Assert.That(soldier.Health, Is.EqualTo(health - 5));
            soldier.ReceiveDamage(1, enemy);
            Assert.That(soldier.Health, Is.EqualTo(health - 6));
            soldier.ReceiveDamage(3);
            Assert.That(soldier.Health, Is.EqualTo(health - 9));
            int unarmored = other.Health;
            other.ReceiveDamage(7, enemy);
            Assert.That(other.Health, Is.EqualTo(unarmored - 7));
        }
        [UnityTest]
        public IEnumerator ResearchChargesBothResourcesOnceAndPausesOutsidePreparation()
        {
            Assert.That(armory.TryIssue(soldier), Is.True);
            Assert.That(armory.TryResearch(soldier), Is.False);
            Assert.That(stock.Wood, Is.EqualTo(70));
            Assert.That(stock.TryAddFood(8), Is.True);
            int notifications = 0;
            Action listener = () =>
            {
                notifications++;
                Assert.That(armory.ResearchRemaining, Is.Positive);
                Assert.That(armory.TryResearch(soldier), Is.False);
                Assert.That(stock.Wood, Is.EqualTo(50));
                Assert.That(stock.Food, Is.Zero);
                Assert.That(stock.ReservedFoodCapacity, Is.Zero);
            };
            stock.Changed += listener;
            try { Assert.That(armory.TryResearch(soldier), Is.True); }
            finally { stock.Changed -= listener; }
            Assert.That(notifications, Is.EqualTo(1));
            float remaining = armory.ResearchRemaining;
            Time.timeScale = 0;
            yield return null;
            Assert.That(armory.ResearchRemaining, Is.EqualTo(remaining));
            Time.timeScale = 1;
            Assert.That(invasion.Begin(), Is.True);
            yield return null;
            Assert.That(armory.ResearchRemaining, Is.EqualTo(remaining));
            Assert.That(soldier.ShieldReduction, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator ResearchButtonImprovesExistingAndFutureShieldsForThisEstate()
        {
            var other = Object.FindObjectsByType<UnitCombat>().First(u => u.IsRegularSoldier && u != soldier);
            stock.TryAddFood(8);
            Assert.That(armory.TryResearch(soldier), Is.False);
            yield return Click(Camera.main.WorldToScreenPoint(soldier.transform.position));
            yield return new WaitForSeconds(.16f);
            var button = Object.FindAnyObjectByType<ShieldHUD>().transform.Find("Militia Shield").GetComponent<Button>();
            var rect = (RectTransform)button.transform;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            yield return Click(point);
            Assert.That(button.interactable, Is.True);
            yield return Click(point);
            Assert.That(armory.ResearchRemaining, Is.Positive);
            Time.timeScale = 5;
            yield return new WaitForSeconds(armory.Settings.ResearchSeconds + .3f);
            Time.timeScale = 1;
            Assert.That(button.GetComponentInChildren<Text>().text, Does.Contain("BLOCK 3"));
            Assert.That(armory.TryResearch(soldier), Is.False);
            Assert.That(other.ShieldReduction, Is.Zero);
            Assert.That(armory.TryIssue(other), Is.True);
            Assert.That(other.ShieldReduction, Is.EqualTo(3));
            Assert.That(invasion.Begin(), Is.True);
            float deadline = Time.realtimeSinceStartup + 12;
            while (invasion.Members.Count == 0 && Time.realtimeSinceStartup < deadline) yield return null;
            int health = soldier.Health;
            soldier.ReceiveDamage(7, invasion.Members.First());
            Assert.That(soldier.Health, Is.EqualTo(health - 4));
            yield return SceneManager.LoadSceneAsync("BasicCombat");
            Assert.That(Object.FindAnyObjectByType<EstateArmory>().ResearchedBonus, Is.Zero);
        }

        [UnityTest]
        public IEnumerator SelectionButtonEquipsOnlySelectedSoldierAndRestartsCleanly()
        {
            yield return Click(Camera.main.WorldToScreenPoint(soldier.transform.position));
            var hud = Object.FindAnyObjectByType<ShieldHUD>();
            var button = hud.transform.Find("Militia Shield").GetComponent<Button>();
            yield return new WaitForSeconds(.16f);
            Assert.That(button.isActiveAndEnabled && button.interactable, Is.True);
            var rect = (RectTransform)button.transform;
            yield return Click(RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)));
            Assert.That(soldier.ShieldReduction, Is.EqualTo(2));
            Assert.That(button.interactable, Is.False);
            Assert.That(stock.Wood, Is.EqualTo(70));
            yield return SceneManager.LoadSceneAsync("BasicCombat");
            yield return null;
            Assert.That(Object.FindObjectsByType<UnitCombat>().All(u => u.ShieldReduction == 0), Is.True);
            Assert.That(Object.FindAnyObjectByType<EstateStockpile>().Wood, Is.EqualTo(80));
        }
    }
}
