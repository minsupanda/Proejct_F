using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using ProjectF.Combat;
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
    public sealed class PopulationTests
    {
        private InputTestFixture fixture;
        private Mouse mouse;
        private EstatePopulation population;
        private PopulationSettings settings;
        private EstateStockpile stockpile;
        private WallConstruction construction;
        private UnitRecruitment recruitment;
        private RecruitmentSettings recruitmentSettings;
        private FarmSettings farmSettings;
        private PortalInvasion invasion;
        private static void Set(object obj, string field, object value) => obj.GetType()
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(obj, value);
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            fixture = new InputTestFixture(); fixture.Setup(); mouse = InputSystem.AddDevice<Mouse>(); InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("BasicCombat"); yield return null;
            population = Object.FindAnyObjectByType<EstatePopulation>(); stockpile = Object.FindAnyObjectByType<EstateStockpile>();
            construction = Object.FindAnyObjectByType<WallConstruction>(); recruitment = Object.FindAnyObjectByType<UnitRecruitment>();
            invasion = Object.FindAnyObjectByType<PortalInvasion>();
            settings = Object.Instantiate(population.Settings); Set(settings, "arrivalSeconds", .1f); Set(population, "settings", settings);
            Set(population, "<RemainingSeconds>k__BackingField", .1f);
            recruitmentSettings = Object.Instantiate(recruitment.Settings); Set(recruitmentSettings, "trainingSeconds", .1f);
            Set(recruitment, "settings", recruitmentSettings);
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var pause = Object.FindAnyObjectByType<GamePause>(); if (pause != null) pause.Resume();
            Time.timeScale = 1; yield return SceneManager.LoadSceneAsync("SampleScene");
            Object.Destroy(settings); Object.Destroy(recruitmentSettings); Object.Destroy(farmSettings); fixture.TearDown();
        }
        private IEnumerator Until(Func<bool> done)
        {
            float end = Time.realtimeSinceStartup + 5;
            while (!done() && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(done(), Is.True, "Population scenario timed out.");
        }
        private HouseBuilding House()
        {
            Assert.That(construction.TryBuildHouse(new Vector2(-1, 0)), Is.EqualTo(PlacementResult.Available));
            return Object.FindAnyObjectByType<HouseBuilding>();
        }
        private IEnumerator Click(Vector2 point)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
        }
        [UnityTest]
        public IEnumerator InitialResidentsFillHousingAndDoNotConsumeArrivalFood()
        {
            Assert.That(population.Civilians, Is.EqualTo(8)); Assert.That(population.Army, Is.EqualTo(4));
            Assert.That(population.TotalResidents, Is.EqualTo(12)); Assert.That(population.HousingCapacity, Is.EqualTo(12));
            stockpile.TryAddFood(10); yield return new WaitForSeconds(.3f);
            Assert.That(stockpile.Food, Is.EqualTo(10)); Assert.That(population.Civilians, Is.EqualTo(8));
        }
        [UnityTest]
        public IEnumerator HouseCostsWoodAndRegistersCapacityOnceWithPurchaseSettings()
        {
            var house = House(); Assert.That(stockpile.Wood, Is.EqualTo(45)); Assert.That(population.HousingCapacity, Is.EqualTo(16));
            Set(settings, "residentsPerHouse", 7); house.enabled = false;
            Assert.That(population.HousingCapacity, Is.EqualTo(12)); house.enabled = true;
            Assert.That(population.HousingCapacity, Is.EqualTo(16)); Assert.That(population.HouseCount, Is.EqualTo(1));
            Assert.That(construction.TryBuildHouse(new Vector2(-1, 0)), Is.EqualTo(PlacementResult.Occupied));
            Assert.That(stockpile.Wood, Is.EqualTo(45)); yield return null;
        }
        [UnityTest]
        public IEnumerator ArrivalRequiresHousingAndFoodAndStopsAtCapacity()
        {
            House(); yield return new WaitForSeconds(.2f); Assert.That(population.Civilians, Is.EqualTo(8));
            stockpile.TryAddFood(10); yield return Until(() => population.TotalResidents == 16);
            Assert.That(stockpile.Food, Is.EqualTo(2)); yield return new WaitForSeconds(.2f);
            Assert.That(population.TotalResidents, Is.EqualTo(16)); Assert.That(stockpile.Food, Is.EqualTo(2));
        }
        [UnityTest]
        public IEnumerator ArrivalCommitsPopulationBeforeResourceObserversRun()
        {
            House(); bool observed = false;
            Action observer = () => { if (stockpile.Food != 0) return; observed = true; Assert.That(population.Civilians, Is.EqualTo(9)); };
            stockpile.Changed += observer;
            try { stockpile.TryAddFood(2); yield return Until(() => observed); }
            finally { stockpile.Changed -= observer; }
            Assert.That(population.TotalResidents, Is.EqualTo(13));
        }
        [UnityTest]
        public IEnumerator TrainingReservesResidentAndCancelRestoresPopulationAndResources()
        {
            stockpile.TryAddFood(4); bool observed = false;
            Action observer = () =>
            {
                if (!recruitment.IsTraining) return;
                observed = true; Assert.That(population.AvailableCivilians, Is.EqualTo(7));
                Assert.That(population.ReservedCivilians, Is.EqualTo(1)); Assert.That(stockpile.Wood, Is.EqualTo(60));
                Assert.That(recruitment.TryCancelTraining() || recruitment.TryTrain(), Is.False);
            };
            population.Changed += observer;
            try { Assert.That(recruitment.TryTrain(), Is.True); }
            finally { population.Changed -= observer; }
            Assert.That(observed, Is.True); Assert.That(population.TotalResidents, Is.EqualTo(12));
            Assert.That(recruitment.TryCancelTraining(), Is.True); Assert.That(population.AvailableCivilians, Is.EqualTo(8));
            Assert.That(population.ReservedCivilians, Is.Zero); Assert.That(stockpile.Wood, Is.EqualTo(80));
            Assert.That(stockpile.Food, Is.EqualTo(4)); yield return null;
        }
        [UnityTest]
        public IEnumerator DeploymentConvertsOneCivilianWithoutChangingTotalResidents()
        {
            stockpile.TryAddFood(4); bool observed = false;
            Action observer = () =>
            {
                if (invasion.DefenderCount != 5) return;
                observed = true; Assert.That(population.Civilians, Is.EqualTo(7));
                Assert.That(population.ReservedCivilians, Is.Zero); Assert.That(population.TotalResidents, Is.EqualTo(12));
                Assert.That(recruitment.TryCancelTraining() || recruitment.TryTrain(), Is.False);
            };
            invasion.Changed += observer;
            try { recruitment.TryTrain(); yield return Until(() => !recruitment.IsTraining); }
            finally { invasion.Changed -= observer; }
            Assert.That(observed, Is.True); Assert.That(population.AvailableCivilians, Is.EqualTo(7));
        }
        [UnityTest]
        public IEnumerator ReservedResidentDoesNotOpenHousingForArrival()
        {
            Set(recruitmentSettings, "trainingSeconds", 5f); stockpile.TryAddFood(20); recruitment.TryTrain();
            yield return new WaitForSeconds(.3f); Assert.That(stockpile.Food, Is.EqualTo(16));
            Assert.That(population.TotalResidents, Is.EqualTo(12)); Assert.That(population.Civilians, Is.EqualTo(8));
        }
        [UnityTest]
        public IEnumerator NoCiviliansPreventsFurtherPurchaseAfterEightDeployments()
        {
            Set(settings, "arrivalSeconds", 1000f); Set(population, "<RemainingSeconds>k__BackingField", 1000f);
            stockpile.TryAddFood(100); stockpile.TryAddWood(300);
            for (int i = 0; i < 8; i++)
            {
                Assert.That(recruitment.TryTrain(), Is.True); yield return Until(() => !recruitment.IsTraining);
                recruitment.GetComponentsInChildren<UnitCombat>().Single().ReceiveDamage(int.MaxValue); yield return null;
            }
            int wood = stockpile.Wood, food = stockpile.Food;
            Assert.That(population.Civilians, Is.Zero); Assert.That(recruitment.TryTrain(), Is.False);
            Assert.That(stockpile.Wood, Is.EqualTo(wood)); Assert.That(stockpile.Food, Is.EqualTo(food));
            StringAssert.Contains("Need civilians", Object.FindAnyObjectByType<RecruitmentHUD>().transform.Find("Status").GetComponent<UnityEngine.UI.Text>().text);
        }
        [UnityTest]
        public IEnumerator DestroyedHouseKeepsResidentsButBlocksFurtherArrivals()
        {
            var house = House(); stockpile.TryAddFood(10); yield return Until(() => population.TotalResidents == 16);
            house.GetComponent<WallStructure>().ReceiveDamage(int.MaxValue);
            Assert.That(population.HousingCapacity, Is.EqualTo(12)); Assert.That(population.TotalResidents, Is.EqualTo(16));
            Assert.That(population.HouseCount, Is.Zero); yield return new WaitForSeconds(.2f);
            Assert.That(stockpile.Food, Is.EqualTo(2)); Assert.That(stockpile.Wood, Is.EqualTo(45));
        }
        [UnityTest]
        public IEnumerator HouseRepairAndDemolitionUseExistingHealthAndRefundRules()
        {
            var wall = House().GetComponent<WallStructure>(); wall.ReceiveDamage(10);
            int cost = wall.RepairWoodCost; Assert.That(construction.TryRepair(wall), Is.EqualTo(RepairResult.Available));
            Assert.That(wall.Health, Is.EqualTo(wall.MaxHealth)); Assert.That(population.HousingCapacity, Is.EqualTo(16));
            int refund = wall.RefundWood; bool observed = false;
            Action observer = () => { observed = true; Assert.That(population.HousingCapacity, Is.EqualTo(12)); };
            stockpile.Changed += observer;
            try { Assert.That(construction.TryDemolish(wall), Is.EqualTo(DemolitionResult.Available)); }
            finally { stockpile.Changed -= observer; }
            Assert.That(observed, Is.True); Assert.That(stockpile.Wood, Is.EqualTo(45 - cost + refund)); yield return null;
        }
        [UnityTest]
        public IEnumerator PauseInvasionAndDisabledPopulationHoldArrivalProgress()
        {
            House(); stockpile.TryAddFood(10); Time.timeScale = 0; float remaining = population.RemainingSeconds;
            yield return new WaitForSecondsRealtime(.15f); Assert.That(population.RemainingSeconds, Is.EqualTo(remaining));
            Time.timeScale = 1; population.enabled = false; yield return new WaitForSeconds(.15f);
            Assert.That(population.Civilians, Is.EqualTo(8)); population.enabled = true; invasion.Begin();
            yield return new WaitForSeconds(.15f); Assert.That(population.Civilians, Is.EqualTo(8));
            Assert.That(construction.TryBuildHouse(new Vector2(3, 0)), Is.EqualTo(PlacementResult.Unavailable));
        }
        [UnityTest]
        public IEnumerator DisabledPopulationHoldsTrainingAndCancelStillReleasesItsReservation()
        {
            stockpile.TryAddFood(4); recruitment.TryTrain(); population.enabled = false;
            yield return new WaitForSeconds(.2f); Assert.That(recruitment.IsTraining, Is.True);
            Assert.That(population.ReservedCivilians, Is.EqualTo(1)); Assert.That(recruitment.TryCancelTraining(), Is.True);
            Assert.That(population.ReservedCivilians, Is.Zero); population.enabled = true;
            Assert.That(recruitment.TryTrain(), Is.True); yield return Until(() => !recruitment.IsTraining);
            Assert.That(population.Civilians, Is.EqualTo(7));
        }
        [UnityTest]
        public IEnumerator ActualHouseButtonAndWorldClickBuildTheVisibleCottage()
        {
            var tabs = Object.FindAnyObjectByType<EconomyPanelTabs>();
            var tabRect = (RectTransform)tabs.transform.Find("Housing");
            yield return Click(RectTransformUtility.WorldToScreenPoint(null, tabRect.TransformPoint(tabRect.rect.center)));
            Assert.That(tabs.ShowingHousing, Is.True);
            var button = Object.FindAnyObjectByType<PopulationHUD>().GetComponentInChildren<UnityEngine.UI.Button>();
            var rect = (RectTransform)button.transform;
            yield return Click(RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)));
            var placement = Object.FindAnyObjectByType<WallPlacementController>(); Assert.That(placement.IsPlacingHouse, Is.True);
            yield return Click(Camera.main.WorldToScreenPoint(new Vector3(-1, 0, 0)));
            Assert.That(population.HouseCount, Is.EqualTo(1)); Assert.That(stockpile.Wood, Is.EqualTo(45));
            Assert.That(Object.FindAnyObjectByType<HouseBuilding>().GetComponentInChildren<SpriteRenderer>().sprite, Is.Not.Null);
            yield return Click(RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)));
            Assert.That(placement.IsEditing, Is.False);
            tabRect = (RectTransform)tabs.transform.Find("Food");
            yield return Click(RectTransformUtility.WorldToScreenPoint(null, tabRect.TransformPoint(tabRect.rect.center)));
            Assert.That(tabs.ShowingHousing, Is.False); Assert.That(Object.FindAnyObjectByType<FarmHUD>(), Is.Not.Null);
        }
        [UnityTest]
        public IEnumerator RestartClearsHousesPopulationGrowthAndTrainingReservations()
        {
            House(); stockpile.TryAddFood(8); recruitment.TryTrain();
            yield return SceneManager.LoadSceneAsync("BasicCombat"); yield return null;
            var loaded = Object.FindAnyObjectByType<EstatePopulation>(); Assert.That(loaded.TotalResidents, Is.EqualTo(12));
            Assert.That(loaded.HouseCount, Is.Zero); Assert.That(loaded.ReservedCivilians, Is.Zero);
            Assert.That(loaded.HousingCapacity, Is.EqualTo(12));
        }
        [UnityTest]
        public IEnumerator ZeroFoodArrivalsStillRespectCapacityAndSettingsBounds()
        {
            Set(settings, "arrivalFood", 0); House(); yield return Until(() => population.TotalResidents == 16);
            Assert.That(stockpile.Food, Is.Zero); Set(settings, "baseHousing", int.MaxValue);
            Set(settings, "residentsPerHouse", int.MaxValue); Set(settings, "arrivalSeconds", float.NaN);
            Assert.That(settings.BaseHousing, Is.EqualTo(100000)); Assert.That(settings.ResidentsPerHouse, Is.EqualTo(100000));
            Assert.That(settings.ArrivalSeconds, Is.EqualTo(20));
        }
        [UnityTest]
        public IEnumerator FarmFoodSupportsNewResidentThenPaidSoldierConversion()
        {
            stockpile.TryAddWood(50); House();
            farmSettings = Object.Instantiate(construction.FarmSettings); Set(farmSettings, "harvestSeconds", .1f);
            Set(construction, "farmSettings", farmSettings);
            Set(settings, "arrivalSeconds", 1000f);
            Assert.That(construction.TryBuildFarm(new Vector2(-1, 3)), Is.EqualTo(PlacementResult.Available));
            yield return Until(() => population.Civilians == 9 && stockpile.Food >= 4);
            Object.FindAnyObjectByType<FarmProduction>().enabled = false;
            int food = stockpile.Food; Assert.That(recruitment.TryTrain(), Is.True);
            yield return Until(() => !recruitment.IsTraining);
            Assert.That(population.Civilians, Is.EqualTo(8)); Assert.That(population.Army, Is.EqualTo(5));
            Assert.That(population.TotalResidents, Is.EqualTo(13)); Assert.That(stockpile.Food, Is.EqualTo(food - 4));
        }
    }
}
