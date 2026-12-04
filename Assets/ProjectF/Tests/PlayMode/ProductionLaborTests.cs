using System;
using System.Collections;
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
    public sealed class ProductionLaborTests
    {
        private InputTestFixture fixture;
        private Mouse mouse;
        private EstateLabor labor;
        private EstatePopulation population;
        private EstateStockpile stockpile;
        private WallConstruction construction;
        private UnitRecruitment recruitment;
        private PortalInvasion invasion;
        private FarmSettings farmSettings;
        private RecruitmentSettings recruitmentSettings;
        private PopulationSettings populationSettings;
        private static void Set(object obj, string field, object value) => obj.GetType()
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(obj, value);
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            fixture = new InputTestFixture(); fixture.Setup(); mouse = InputSystem.AddDevice<Mouse>(); InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("BasicCombat"); yield return null;
            labor = Object.FindAnyObjectByType<EstateLabor>(); population = Object.FindAnyObjectByType<EstatePopulation>();
            stockpile = Object.FindAnyObjectByType<EstateStockpile>(); construction = Object.FindAnyObjectByType<WallConstruction>();
            recruitment = Object.FindAnyObjectByType<UnitRecruitment>(); invasion = Object.FindAnyObjectByType<PortalInvasion>();
            farmSettings = Object.Instantiate(construction.FarmSettings); Set(farmSettings, "harvestSeconds", .2f); Set(construction, "farmSettings", farmSettings);
            recruitmentSettings = Object.Instantiate(recruitment.Settings); Set(recruitmentSettings, "trainingSeconds", .1f); Set(recruitment, "settings", recruitmentSettings);
            populationSettings = Object.Instantiate(population.Settings); Set(populationSettings, "arrivalSeconds", 1000f); Set(population, "settings", populationSettings);
            Set(population, "<RemainingSeconds>k__BackingField", 1000f);
        }
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var pause = Object.FindAnyObjectByType<GamePause>(); if (pause != null) pause.Resume();
            Time.timeScale = 1; yield return SceneManager.LoadSceneAsync("SampleScene");
            Object.Destroy(farmSettings); Object.Destroy(recruitmentSettings); Object.Destroy(populationSettings); fixture.TearDown();
        }
        private ProductionWorkplace Farm(float y = 0)
        {
            Assert.That(construction.TryBuildFarm(new Vector2(-1, y)), Is.EqualTo(PlacementResult.Available));
            foreach (var site in Object.FindObjectsByType<ProductionWorkplace>())
                if (Mathf.Approximately(site.transform.position.y, y)) return site;
            Assert.Fail("Built farm workplace was not registered."); return null;
        }
        private IEnumerator Until(Func<bool> done)
        {
            float end = Time.realtimeSinceStartup + 5;
            while (!done() && Time.realtimeSinceStartup < end) yield return null;
            Assert.That(done(), Is.True, "Labor scenario timed out.");
        }
        private IEnumerator Click(Transform target)
        {
            var rect = (RectTransform)target; Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }); yield return null; yield return null;
        }
        [UnityTest]
        public IEnumerator NewFarmAssignsOneCivilianAndProducesWithoutChangingPopulation()
        {
            var site = Farm(); Assert.That(site.HasWorker, Is.True);
            Assert.That(population.AssignedWorkers, Is.EqualTo(1)); Assert.That(population.AvailableCivilians, Is.EqualTo(7));
            Assert.That(population.TotalResidents, Is.EqualTo(12)); Assert.That(labor.WorkplaceCount, Is.EqualTo(1));
            yield return Until(() => stockpile.Food == 4); Assert.That(site.TryAssign(), Is.False);
        }
        [UnityTest]
        public IEnumerator ReleaseHoldsHarvestProgressAndReassignResumesIt()
        {
            Set(farmSettings, "harvestSeconds", .5f); var site = Farm(); var farm = site.GetComponent<FarmProduction>();
            yield return new WaitForSeconds(.1f); Assert.That(site.TryRelease(), Is.True); float remaining = farm.RemainingSeconds;
            yield return new WaitForSeconds(.6f); Assert.That(stockpile.Food, Is.Zero);
            Assert.That(farm.RemainingSeconds, Is.EqualTo(remaining)); Assert.That(population.AvailableCivilians, Is.EqualTo(8));
            Assert.That(labor.TryAssignNext(), Is.True); yield return Until(() => stockpile.Food == 4);
        }
        [UnityTest]
        public IEnumerator WorkerCannotAlsoBeRecruitedAndReleaseMakesThemEligible()
        {
            Set(population, "<Civilians>k__BackingField", 1); Farm(); stockpile.TryAddFood(4);
            Assert.That(population.AvailableCivilians, Is.Zero); Assert.That(recruitment.TryTrain(), Is.False);
            Assert.That(stockpile.Wood, Is.EqualTo(50)); Assert.That(labor.TryReleaseLast(), Is.True);
            Assert.That(recruitment.TryTrain(), Is.True); Assert.That(population.ReservedCivilians, Is.EqualTo(1));
            Assert.That(labor.TryAssignNext(), Is.False); yield return Until(() => !recruitment.IsTraining);
            Assert.That(population.Civilians, Is.Zero); Assert.That(population.AssignedWorkers, Is.Zero);
        }
        [UnityTest]
        public IEnumerator TrainingReservationHasPriorityOverNewFarmAndCancelFreesWorker()
        {
            Set(population, "<Civilians>k__BackingField", 1); Set(recruitmentSettings, "trainingSeconds", 5f);
            stockpile.TryAddFood(4); Assert.That(recruitment.TryTrain(), Is.True); var site = Farm();
            Assert.That(site.HasWorker, Is.False); Assert.That(population.ReservedCivilians, Is.EqualTo(1));
            Assert.That(labor.TryAssignNext(), Is.False); Assert.That(recruitment.TryCancelTraining(), Is.True);
            Assert.That(labor.TryAssignNext(), Is.True); Assert.That(population.AssignedWorkers, Is.EqualTo(1)); yield return null;
        }
        [UnityTest]
        public IEnumerator AssignmentObserversCannotReleaseOrAssignTheSameWorkerReentrantly()
        {
            var site = Farm();
            Assert.That(site.TryRelease(), Is.True);
            bool observed = false;
            Action observer = () =>
            {
                if (population.AssignedWorkers != 1) return;
                observed = true; Assert.That(labor.StaffedCount, Is.EqualTo(1));
                Assert.That(labor.TryAssignNext() || labor.TryReleaseLast(), Is.False);
            };
            population.Changed += observer;
            try { Assert.That(site.TryAssign(), Is.True); }
            finally { population.Changed -= observer; }
            Assert.That(observed, Is.True); Assert.That(population.AvailableCivilians, Is.EqualTo(7)); yield return null;
        }
        [UnityTest]
        public IEnumerator RemovingFarmPublishesFinalRosterAndReleasesExactlyOnce()
        {
            var site = Farm(); bool observed = false;
            Action observer = () =>
            {
                if (population.AssignedWorkers != 0) return;
                observed = true; Assert.That(labor.WorkplaceCount, Is.Zero); Assert.That(population.AvailableCivilians, Is.EqualTo(8));
            };
            population.Changed += observer;
            try { Assert.That(construction.TryDemolish(site.GetComponent<WallStructure>()), Is.EqualTo(DemolitionResult.Available)); yield return null; }
            finally { population.Changed -= observer; }
            Assert.That(observed, Is.True); Assert.That(population.AssignedWorkers, Is.Zero); Assert.That(stockpile.Wood, Is.EqualTo(80));
        }
        [UnityTest]
        public IEnumerator CombatDestructionReleasesWorkerWithoutRefund()
        {
            var site = Farm(); site.GetComponent<WallStructure>().ReceiveDamage(int.MaxValue);
            Assert.That(population.AssignedWorkers, Is.Zero); Assert.That(labor.WorkplaceCount, Is.Zero);
            Assert.That(stockpile.Wood, Is.EqualTo(50)); yield return null;
            Assert.That(population.AvailableCivilians, Is.EqualTo(8));
        }
        [UnityTest]
        public IEnumerator DisableAndReenableRegistersOnceAndKeepsHarvestProgress()
        {
            var site = Farm(); var farm = site.GetComponent<FarmProduction>();
            site.enabled = false; float remaining = farm.RemainingSeconds;
            Assert.That(population.AssignedWorkers, Is.Zero); yield return new WaitForSeconds(.3f);
            Assert.That(stockpile.Food, Is.Zero); Assert.That(farm.RemainingSeconds, Is.EqualTo(remaining));
            site.enabled = true; Assert.That(population.AssignedWorkers, Is.EqualTo(1)); Assert.That(labor.WorkplaceCount, Is.EqualTo(1));
            yield return Until(() => stockpile.Food == 4);
        }
        [UnityTest]
        public IEnumerator PauseAndInvasionKeepAssignmentsAndBlockManagement()
        {
            Farm(); Time.timeScale = 0; Assert.That(labor.TryReleaseLast(), Is.False);
            yield return new WaitForSecondsRealtime(.15f); Assert.That(stockpile.Food, Is.Zero);
            Time.timeScale = 1; invasion.Begin(); Assert.That(labor.TryReleaseLast(), Is.False);
            yield return new WaitForSeconds(.3f); Assert.That(population.AssignedWorkers, Is.EqualTo(1)); Assert.That(stockpile.Food, Is.Zero);
        }
        [UnityTest]
        public IEnumerator DisablingLaborPausesProductionWithoutLosingAssignments()
        {
            Farm(); labor.enabled = false; yield return new WaitForSeconds(.3f);
            Assert.That(stockpile.Food, Is.Zero); Assert.That(population.AssignedWorkers, Is.EqualTo(1));
            Assert.That(labor.TryReleaseLast(), Is.False); labor.enabled = true; yield return Until(() => stockpile.Food == 4);
        }
        [UnityTest]
        public IEnumerator AssignmentOrderIsOldestFirstAndReleaseOrderNewestFirst()
        {
            var first = Farm(); var second = Farm(3);
            Assert.That(labor.TryReleaseLast(), Is.True); Assert.That(second.HasWorker, Is.False); Assert.That(first.HasWorker, Is.True);
            Assert.That(labor.TryReleaseLast(), Is.True); Assert.That(labor.TryAssignNext(), Is.True);
            Assert.That(first.HasWorker, Is.True); Assert.That(second.HasWorker, Is.False);
            Assert.That(population.AssignedWorkers, Is.EqualTo(1)); yield return null;
        }
        [UnityTest]
        public IEnumerator WorkerTabButtonsControlRealFarmProductionAndCancelPlacement()
        {
            var site = Farm(); var tabs = Object.FindAnyObjectByType<EconomyPanelTabs>();
            var placement = Object.FindAnyObjectByType<WallPlacementController>(); placement.ToggleFarm();
            yield return Click(tabs.transform.Find("Workers")); Assert.That(tabs.ShowingLabor, Is.True); Assert.That(placement.IsEditing, Is.False);
            var hud = Object.FindAnyObjectByType<LaborHUD>(); yield return Click(hud.transform.Find("Release"));
            Assert.That(site.HasWorker, Is.False); int food = stockpile.Food;
            yield return new WaitForSeconds(.3f); Assert.That(stockpile.Food, Is.EqualTo(food));
            yield return Click(hud.transform.Find("Assign")); yield return Until(() => stockpile.Food > food);
            yield return Click(tabs.transform.Find("Food")); Assert.That(Object.FindAnyObjectByType<FarmHUD>(), Is.Not.Null);
        }
        [UnityTest]
        public IEnumerator RestartClearsJobsAndRestoresAvailableCivilians()
        {
            Farm(); yield return SceneManager.LoadSceneAsync("BasicCombat"); yield return null;
            var loaded = Object.FindAnyObjectByType<EstatePopulation>(); var roster = Object.FindAnyObjectByType<EstateLabor>();
            Assert.That(loaded.AssignedWorkers, Is.Zero); Assert.That(loaded.AvailableCivilians, Is.EqualTo(8));
            Assert.That(roster.WorkplaceCount, Is.Zero);
        }
    }
}
