using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ProjectF.Construction;
using ProjectF.Economy;
using ProjectF.Input;
using ProjectF.Invasion;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ProjectF.Tests
{
    public sealed class LumberProductionTests
    {
        private InputTestFixture fixture;
        private Mouse mouse;
        private WallConstruction construction;
        private WallPlacementController placement;
        private EstateStockpile stockpile;
        private EstatePopulation population;
        private EstateLabor labor;
        private PortalInvasion invasion;
        private LumberSettings settings;
        private WoodResourceNode[] trees;
        private static void Set(object obj, string field, object value) => obj.GetType()
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(obj, value);
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            fixture = new InputTestFixture(); fixture.Setup(); mouse = InputSystem.AddDevice<Mouse>(); InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("BasicCombat"); yield return null;
            construction = Object.FindAnyObjectByType<WallConstruction>(); placement = Object.FindAnyObjectByType<WallPlacementController>();
            stockpile = Object.FindAnyObjectByType<EstateStockpile>(); population = Object.FindAnyObjectByType<EstatePopulation>();
            labor = Object.FindAnyObjectByType<EstateLabor>(); invasion = Object.FindAnyObjectByType<PortalInvasion>();
            trees = Object.FindObjectsByType<WoodResourceNode>();
            Assert.That(construction.LumberSettings, Is.Not.Null, "Run LumberSetup.Configure first.");
            settings = Object.Instantiate(construction.LumberSettings); Set(settings, "cycleSeconds", .1f); Set(construction, "lumberSettings", settings);
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var pause = Object.FindAnyObjectByType<GamePause>(); if (pause != null) pause.Resume();
            Time.timeScale = 1; yield return SceneManager.LoadSceneAsync("SampleScene");
            Object.Destroy(settings); fixture.TearDown();
        }
        private LumberProduction Build(float x = -1, float y = 3)
        {
            Assert.That(construction.TryBuildLumber(new Vector2(x, y)), Is.EqualTo(PlacementResult.Available));
            return Object.FindObjectsByType<LumberProduction>().Single(c => (Vector2)c.transform.position == new Vector2(x, y));
        }
        private IEnumerator Until(Func<bool> ready)
        {
            float end = Time.realtimeSinceStartup + 5;
            while (!ready() && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(ready(), Is.True, "Lumber scenario timed out.");
        }
        private IEnumerator Pointer(Vector2 point, ushort buttons = 0)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState {position = point, buttons = buttons}); yield return null; yield return null;
        }
        private IEnumerator Click(Vector2 point) { yield return Pointer(point); yield return Pointer(point, 1); yield return Pointer(point); }
        private static Vector2 Screen(Transform target)
        {
            var rect = (RectTransform)target; return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }
        [UnityTest]
        public IEnumerator BuildChargesOnceAndSharesCivilianLabor()
        {
            var camp = Build(); var wall = camp.GetComponent<WallStructure>();
            Assert.That(stockpile.Wood, Is.EqualTo(45)); Assert.That(wall.PaidWood, Is.EqualTo(35));
            Assert.That(wall.Footprint.x, Is.EqualTo(1.8f).Within(.01f));
            Assert.That(population.AvailableCivilians, Is.EqualTo(7)); Assert.That(labor.Count(ProductionKind.Lumber, true), Is.EqualTo(1));
            Assert.That(labor.Count(ProductionKind.Farm), Is.Zero); Assert.That(camp.GetComponentInChildren<SpriteRenderer>().sprite, Is.Not.Null);
            Assert.That(construction.TryBuildLumber(new Vector2(-1, 3)), Is.EqualTo(PlacementResult.Occupied)); yield return null;
        }
        [UnityTest]
        public IEnumerator InvalidOrTreelessPlacementNeverSpendsWood()
        {
            Set(settings, "gatheringRadius", .1f);
            Assert.That(construction.TryBuildLumber(new Vector2(-1, 3)), Is.EqualTo(PlacementResult.NoResource));
            Assert.That(construction.TryBuildLumber(new Vector2(0, 0)), Is.EqualTo(PlacementResult.OutsideTerritory));
            Assert.That(construction.TryBuildLumber(new Vector2(float.NaN, 0)), Is.EqualTo(PlacementResult.OutsideTerritory));
            Assert.That(stockpile.Wood, Is.EqualTo(80)); Assert.That(population.AssignedWorkers, Is.Zero);
            stockpile.TrySpendWood(50);
            Assert.That(construction.TryBuildLumber(new Vector2(-1, 3)), Is.EqualTo(PlacementResult.InsufficientWood)); yield return null;
        }
        [UnityTest]
        public IEnumerator FiniteNearbyTreeDepletesAndDistantTreesRemain()
        {
            var camp = Build(); var nearest = trees.Single(t => t.transform.position.x == -6);
            yield return Until(() => nearest.Remaining == 0);
            Assert.That(stockpile.Wood, Is.EqualTo(85)); Assert.That(nearest.GetComponent<Collider2D>().enabled, Is.False);
            yield return new WaitForSeconds(.7f); Assert.That(stockpile.Wood, Is.EqualTo(85));
            Assert.That(trees.Where(t => t != nearest).Sum(t => t.Remaining), Is.EqualTo(80)); Assert.That(camp.Target, Is.Null);
        }
        [UnityTest]
        public IEnumerator DepletedTargetSwitchesToNextNearbyTree()
        {
            Set(settings, "woodPerCycle", 100); Build(-3, 3);
            yield return Until(() => stockpile.Wood == 125);
            Assert.That(trees.Single(t => t.transform.position.x == -10).Remaining, Is.EqualTo(40));
            Assert.That(construction.RemainingForestWood, Is.EqualTo(40));
        }
        [UnityTest]
        public IEnumerator TwoCampsCannotDuplicateSharedTreeResources()
        {
            Set(settings, "gatheringRadius", 100f); Set(settings, "woodPerCycle", 100);
            Build(); Build(-3, 3); yield return Until(() => construction.RemainingForestWood == 0);
            Assert.That(stockpile.Wood, Is.EqualTo(130)); Assert.That(population.AssignedWorkers, Is.EqualTo(2));
            yield return new WaitForSeconds(.7f); Assert.That(stockpile.Wood, Is.EqualTo(130));
        }
        [UnityTest]
        public IEnumerator ManualGatheringAndCampSharePartialLastHarvest()
        {
            Build(); var nearest = trees.Single(t => t.transform.position.x == -6);
            var transfer = typeof(WoodResourceNode).GetMethod("TransferWood", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That((int)transfer.Invoke(nearest, new object[] {stockpile, 37}), Is.EqualTo(37));
            yield return Until(() => nearest.Remaining == 0);
            Assert.That(stockpile.Wood, Is.EqualTo(85)); yield return new WaitForSeconds(.6f); Assert.That(stockpile.Wood, Is.EqualTo(85));
        }
        [UnityTest]
        public IEnumerator StaffingPauseAndInvasionRetainProgress()
        {
            Set(settings, "cycleSeconds", .5f); var camp = Build();
            yield return new WaitForSeconds(.1f); Assert.That(labor.TryReleaseLast(), Is.True); float remaining = camp.RemainingSeconds;
            yield return new WaitForSeconds(.6f); Assert.That(camp.RemainingSeconds, Is.EqualTo(remaining)); Assert.That(stockpile.Wood, Is.EqualTo(45));
            Assert.That(labor.TryAssignNext(), Is.True); Time.timeScale = 0;
            yield return new WaitForSecondsRealtime(.2f); Assert.That(camp.RemainingSeconds, Is.EqualTo(remaining));
            Time.timeScale = 1; invasion.Begin(); yield return new WaitForSeconds(.6f);
            Assert.That(camp.RemainingSeconds, Is.EqualTo(remaining)); Assert.That(population.AssignedWorkers, Is.EqualTo(1));
        }
        [UnityTest]
        public IEnumerator FullStorageHoldsProgressAndNeverConsumesTree()
        {
            var camp = Build(); stockpile.TryAddWood(int.MaxValue - stockpile.Wood); float remaining = camp.RemainingSeconds;
            yield return new WaitForSeconds(.3f); Assert.That(construction.RemainingForestWood, Is.EqualTo(120));
            Assert.That(camp.RemainingSeconds, Is.EqualTo(remaining)); stockpile.TrySpendWood(10);
            yield return Until(() => construction.RemainingForestWood < 120); Assert.That(stockpile.Wood, Is.InRange(int.MaxValue - 5, int.MaxValue));
        }
        [UnityTest]
        public IEnumerator DisablingCampOrTreeDoesNotLoseWoodOrWorkers()
        {
            var camp = Build(); var nearest = trees.Single(t => t.transform.position.x == -6);
            camp.gameObject.SetActive(false); Assert.That(population.AssignedWorkers, Is.Zero);
            yield return new WaitForSeconds(.2f); Assert.That(stockpile.Wood, Is.EqualTo(45)); camp.gameObject.SetActive(true);
            nearest.enabled = false; float remaining = camp.RemainingSeconds;
            yield return new WaitForSeconds(.3f); Assert.That(camp.RemainingSeconds, Is.EqualTo(remaining));
            nearest.enabled = true; yield return Until(() => stockpile.Wood > 45); Assert.That(population.AssignedWorkers, Is.EqualTo(1));
        }
        [UnityTest]
        public IEnumerator ResourceObserverSeesCommittedHarvestBeforeDestroyingCamp()
        {
            var camp = Build(); var nearest = trees.Single(t => t.transform.position.x == -6); bool seen = false;
            Action observer = () =>
            {
                if (stockpile.Wood != 50) return;
                seen = true; Assert.That(nearest.Remaining, Is.EqualTo(35)); Assert.That(camp.RemainingSeconds, Is.EqualTo(settings.CycleSeconds));
                camp.GetComponent<WallStructure>().ReceiveDamage(int.MaxValue);
            };
            stockpile.Changed += observer;
            try { yield return Until(() => seen); }
            finally { stockpile.Changed -= observer; }
            Assert.That(population.AssignedWorkers, Is.Zero); yield return new WaitForSeconds(.2f); Assert.That(stockpile.Wood, Is.EqualTo(50));
        }
        [UnityTest]
        public IEnumerator RepairAndDemolitionUsePurchaseCostAndReleaseLabor()
        {
            var camp = Build(); var wall = camp.GetComponent<WallStructure>(); wall.ReceiveDamage(30);
            Assert.That(wall.RepairWoodCost, Is.EqualTo(18)); Assert.That(construction.TryRepair(wall), Is.EqualTo(RepairResult.Available));
            Assert.That(construction.TryDemolish(wall), Is.EqualTo(DemolitionResult.Available));
            Assert.That(stockpile.Wood, Is.EqualTo(62)); Assert.That(population.AvailableCivilians, Is.EqualTo(8));
            yield return null; Assert.That(Object.FindObjectsByType<LumberProduction>(), Is.Empty);
        }
        [UnityTest]
        public IEnumerator MixedProductionSharesWorkersWithoutMislabelingFarms()
        {
            Build(); Assert.That(construction.TryBuildFarm(new Vector2(-1, 0)), Is.EqualTo(PlacementResult.Available));
            Assert.That(population.AssignedWorkers, Is.EqualTo(2)); Assert.That(labor.StaffedCount, Is.EqualTo(2));
            Assert.That(labor.Count(ProductionKind.Farm, true), Is.EqualTo(1)); Assert.That(labor.TryReleaseLast(), Is.True);
            Assert.That(labor.Count(ProductionKind.Farm, true), Is.Zero); Assert.That(labor.Count(ProductionKind.Lumber, true), Is.EqualTo(1));
            StringAssert.Contains("Needs staff", Object.FindAnyObjectByType<FarmHUD>().transform.Find("Status").GetComponent<UnityEngine.UI.Text>().text); yield return null;
        }
        [UnityTest]
        public IEnumerator WoodTabAndRealPointerBuildCampAndCancelOnTabChange()
        {
            var tabs = Object.FindAnyObjectByType<EconomyPanelTabs>(); yield return Click(Screen(tabs.transform.Find("Wood")));
            Assert.That(tabs.ShowingLumber, Is.True); var hud = Object.FindAnyObjectByType<LumberHUD>();
            yield return Click(Screen(hud.transform.Find("Build Lumber"))); Assert.That(placement.IsPlacingLumber, Is.True);
            yield return Pointer(Camera.main.WorldToScreenPoint(new Vector3(-1, -4, 0)));
            Assert.That(placement.Result, Is.EqualTo(PlacementResult.NoResource)); Assert.That(placement.PreviewVisible, Is.True);
            yield return Click(Camera.main.WorldToScreenPoint(new Vector3(-1, 3, 0)));
            Assert.That(Object.FindObjectsByType<LumberProduction>().Length, Is.EqualTo(1));
            yield return Click(Screen(tabs.transform.Find("Workers"))); Assert.That(placement.IsEditing, Is.False);
            Assert.That(tabs.ShowingLabor, Is.True);
        }
        [UnityTest]
        public IEnumerator OneCivilianCanMoveFromOlderFarmToChosenLumberCampViaWorkersTab()
        {
            Set(population, "<Civilians>k__BackingField", 1);
            Assert.That(construction.TryBuildFarm(new Vector2(-1, 0)), Is.EqualTo(PlacementResult.Available));
            var camp = Build();
            var farm = Object.FindAnyObjectByType<FarmProduction>();
            Assert.That(farm.CanProduce, Is.True);
            Assert.That(camp.CanProduce, Is.False);

            var tabs = Object.FindAnyObjectByType<EconomyPanelTabs>();
            yield return Click(Screen(tabs.transform.Find("Workers")));
            var hud = Object.FindAnyObjectByType<LaborHUD>();
            var filterButton = hud.transform.Find("Facility Filter");
            var label = filterButton.GetComponentInChildren<UnityEngine.UI.Text>();
            yield return Click(Screen(filterButton));
            StringAssert.Contains("FARMS", label.text);
            yield return Click(Screen(hud.transform.Find("Release")));
            Assert.That(population.AvailableCivilians, Is.EqualTo(1));
            yield return Click(Screen(filterButton));
            StringAssert.Contains("LUMBER", label.text);
            yield return Click(Screen(hud.transform.Find("Assign")));
            Assert.That(population.AvailableCivilians, Is.Zero);
            Assert.That(farm.CanProduce, Is.False);
            Assert.That(camp.CanProduce, Is.True);
            int wood = stockpile.Wood;
            yield return Until(() => stockpile.Wood > wood);

            yield return Click(Screen(tabs.transform.Find("Wood")));
            yield return Click(Screen(tabs.transform.Find("Workers")));
            StringAssert.Contains("LUMBER", label.text);
            yield return Click(Screen(filterButton));
            StringAssert.Contains("ALL", label.text);
        }

        [UnityTest]
        public IEnumerator FilterCannotReleaseOtherFacilitiesOrBypassPreparation()
        {
            Build();
            Assert.That(labor.CanReleaseFrom(ProductionKind.Farm), Is.False);
            Assert.That(labor.TryReleaseLast(ProductionKind.Farm), Is.False);
            Assert.That(labor.TryReleaseLast(ProductionKind.Lumber), Is.True);
            Assert.That(labor.TryAssignNext(ProductionKind.Farm), Is.False);
            Assert.That(population.AvailableCivilians, Is.EqualTo(8));
            Time.timeScale = 0;
            Assert.That(labor.TryAssignNext(ProductionKind.Lumber), Is.False);
            Time.timeScale = 1;
            invasion.Begin();
            Assert.That(labor.CanAssignTo(ProductionKind.Lumber), Is.False);
            Assert.That(labor.TryAssignNext(ProductionKind.Lumber), Is.False);
            yield return null;
            Assert.That(population.AssignedWorkers, Is.Zero);
        }

        [UnityTest]
        public IEnumerator RestartRestoresForestAndClearsLabor()
        {
            Build(); yield return Until(() => stockpile.Wood > 45);
            yield return SceneManager.LoadSceneAsync("BasicCombat"); yield return null;
            Assert.That(Object.FindAnyObjectByType<EstateStockpile>().Wood, Is.EqualTo(80));
            Assert.That(Object.FindAnyObjectByType<WallConstruction>().RemainingForestWood, Is.EqualTo(120));
            Assert.That(Object.FindAnyObjectByType<EstatePopulation>().AssignedWorkers, Is.Zero);
            Assert.That(Object.FindObjectsByType<LumberProduction>(), Is.Empty);
        }
        [UnityTest]
        public IEnumerator SettingsClampInvalidValuesWithoutChangingSharedAsset()
        {
            Set(settings, "cycleSeconds", float.NaN); Set(settings, "gatheringRadius", float.PositiveInfinity);
            Set(settings, "woodCost", int.MinValue); Set(settings, "woodPerCycle", int.MaxValue);
            Assert.That(settings.CycleSeconds, Is.EqualTo(4)); Assert.That(settings.GatheringRadius, Is.EqualTo(6));
            Assert.That(settings.WoodCost, Is.EqualTo(1)); Assert.That(settings.WoodPerCycle, Is.EqualTo(100));
            Set(settings, "cycleSeconds", -4f); Set(settings, "gatheringRadius", -1f);
            Assert.That(settings.CycleSeconds, Is.EqualTo(.1f)); Assert.That(settings.GatheringRadius, Is.EqualTo(.1f)); yield return null;
        }
    }
}
