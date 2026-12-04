using System;
using ProjectF.Input;
using UnityEngine;

namespace ProjectF.Construction
{
    public enum ConstructionMode { None, Build, Demolish, Repair, Farm, House, Lumber }
    [DefaultExecutionOrder(-10)]
    public sealed class WallPlacementController : MonoBehaviour
    {
        [SerializeField] private WallConstruction construction;
        [SerializeField] private CommandInput input;
        [SerializeField] private UnitCommandController commands;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private MeshRenderer preview;
        [SerializeField] private LineRenderer boundary;
        private MaterialPropertyBlock properties;
        private static readonly int colorId = Shader.PropertyToID("_BaseColor");
        private float nextPreviewCheck;
        private Vector2 lastCell;
        private Vector2 lastDemolitionPoint;
        private int lastTargetHealth, lastTargetRefund;
        public event Action Changed;
        public ConstructionMode Mode { get; private set; }
        public bool IsPlacing => Mode == ConstructionMode.Build || IsPlacingFarm || IsPlacingHouse || IsPlacingLumber;
        public bool IsPlacingLumber => Mode == ConstructionMode.Lumber;
        public bool IsPlacingFarm => Mode == ConstructionMode.Farm;
        public bool IsPlacingHouse => Mode == ConstructionMode.House;
        public bool IsDemolishing => Mode == ConstructionMode.Demolish;
        public bool IsRepairing => Mode == ConstructionMode.Repair;
        public bool IsEditing => Mode != ConstructionMode.None;
        public WallStructure DemolitionTarget { get; private set; }
        public DemolitionResult DemolitionStatus { get; private set; } = DemolitionResult.NoWall;
        public WallStructure RepairTarget { get; private set; }
        public RepairResult RepairStatus { get; private set; } = RepairResult.NoWall;
        public int RepairCost { get; private set; }
        public PlacementResult Result { get; private set; } = PlacementResult.Available;
        public bool PreviewVisible => preview.enabled;

        private void Awake() { properties = new MaterialPropertyBlock(); preview.enabled = false; boundary.enabled = false; }
        private void OnEnable() => construction.Changed += OnConstructionChanged;
        private void OnDisable() { construction.Changed -= OnConstructionChanged; Cancel(); }
        private void OnConstructionChanged()
        {
            nextPreviewCheck = 0;
            if (IsEditing && !construction.CanConstruct) Cancel();
            Changed?.Invoke();
        }
        public void Toggle()
        {
            if (Mode == ConstructionMode.Build) { Cancel(); return; }
            if (!isActiveAndEnabled || !construction.CanConstruct || !construction.CanAfford) return;
            BeginMode(ConstructionMode.Build);
        }
        public void ToggleFarm()
        {
            if (IsPlacingFarm) { Cancel(); return; }
            if (!isActiveAndEnabled || !construction.CanConstruct || !construction.CanAffordFarm) return;
            BeginMode(ConstructionMode.Farm);
        }
        public void ToggleDemolition()
        {
            if (IsDemolishing) { Cancel(); return; }
            if (!isActiveAndEnabled || !construction.CanConstruct) return;
            BeginMode(ConstructionMode.Demolish);
        }
        public void ToggleHouse()
        {
            if (IsPlacingHouse) { Cancel(); return; }
            if (!isActiveAndEnabled || !construction.CanConstruct || !construction.CanAffordHouse) return;
            BeginMode(ConstructionMode.House);
        }
        public void ToggleLumber()
        {
            if (IsPlacingLumber) { Cancel(); return; }
            if (!isActiveAndEnabled || !construction.CanConstruct || !construction.CanAffordLumber) return;
            BeginMode(ConstructionMode.Lumber);
        }
        public void ToggleRepair()
        {
            if (IsRepairing) { Cancel(); return; }
            if (!isActiveAndEnabled || !construction.CanConstruct) return;
            BeginMode(ConstructionMode.Repair);
        }
        private void BeginMode(ConstructionMode mode)
        {
            Mode = mode;
            preview.enabled = false;
            DemolitionTarget = null;
            DemolitionStatus = DemolitionResult.NoWall;
            RepairTarget = null; RepairStatus = RepairResult.NoWall; RepairCost = 0;
            lastTargetHealth = lastTargetRefund = -1;
            Result = PlacementResult.Available;
            commands.SetPointerCommandsBlocked(this, true);
            nextPreviewCheck = 0;
            Rect area = construction.Settings.Territory;
            boundary.positionCount = 4;
            boundary.SetPosition(0, new Vector3(area.xMin, area.yMin, -.3f));
            boundary.SetPosition(1, new Vector3(area.xMax, area.yMin, -.3f));
            boundary.SetPosition(2, new Vector3(area.xMax, area.yMax, -.3f));
            boundary.SetPosition(3, new Vector3(area.xMin, area.yMax, -.3f));
            boundary.enabled = IsPlacing;
            Changed?.Invoke();
        }
        public void Cancel()
        {
            if (!IsEditing) return;
            Mode = ConstructionMode.None;
            DemolitionTarget = null;
            DemolitionStatus = DemolitionResult.NoWall;
            RepairTarget = null; RepairStatus = RepairResult.NoWall; RepairCost = 0;
            preview.enabled = boundary.enabled = false;
            commands.SetPointerCommandsBlocked(this, false);
            Changed?.Invoke();
        }
        private void Update()
        {
            if (!IsEditing) return;
            if (!input.Ready || !construction.CanConstruct || input.CancelPressed || input.CommandPressed) { Cancel(); return; }
            if (input.PanHeld || !worldCamera.pixelRect.Contains(input.Pointer) || commands.PointerOverUI())
            {
                preview.enabled = false;
                nextPreviewCheck = 0;
                if (IsDemolishing) SetDemolitionTarget(null);
                if (IsRepairing) SetRepairTarget(null);
                return;
            }
            if (IsDemolishing) { UpdateDemolition(); return; }
            if (IsRepairing) { UpdateRepair(); return; }
            Vector2 cell = construction.Settings.Snap(worldCamera.ScreenToWorldPoint(input.Pointer));
            if (cell != lastCell || Time.time >= nextPreviewCheck || !preview.enabled)
            {
                lastCell = cell;
                nextPreviewCheck = Time.time + .1f;
                SetResult(ValidatePlacement(cell));
                preview.transform.position = new Vector3(cell.x, cell.y, -.4f);
                Vector2 size = IsPlacingLumber ? construction.LumberFootprint : IsPlacingHouse ? construction.HouseFootprint : IsPlacingFarm ? construction.FarmFootprint : construction.Footprint;
                preview.transform.localScale = new Vector3(size.x, size.y, 1);
                preview.enabled = true;
            }
            if (input.SelectPressed)
            {
                // Revalidate at the click, even when the preview is still green from a prior tick.
                var result = IsPlacingLumber ? construction.TryBuildLumber(cell) : IsPlacingHouse ? construction.TryBuildHouse(cell)
                    : IsPlacingFarm ? construction.TryBuildFarm(cell) : construction.TryBuild(cell);
                SetResult(result == PlacementResult.Available ? ValidatePlacement(cell) : result);
            }
        }
        private PlacementResult ValidatePlacement(Vector2 cell) => IsPlacingLumber ? construction.ValidateLumber(cell, out _)
            : IsPlacingHouse ? construction.ValidateHouse(cell, out _)
            : IsPlacingFarm ? construction.ValidateFarm(cell, out _) : construction.Validate(cell, out _);
        private void UpdateDemolition()
        {
            // Point targeting avoids deleting an adjacent wall when clicking the gap between cells.
            Vector2 point = worldCamera.ScreenToWorldPoint(input.Pointer);
            if (point == lastDemolitionPoint && Time.time < nextPreviewCheck && !input.SelectPressed) return;
            lastDemolitionPoint = point;
            nextPreviewCheck = Time.time + .1f;
            var target = construction.FindDemolitionTarget(point);
            SetDemolitionTarget(target);
            if (input.SelectPressed && target != null)
            {
                construction.TryDemolish(target);
                SetDemolitionTarget(construction.FindDemolitionTarget(point));
            }
        }
        private void SetDemolitionTarget(WallStructure target)
        {
            var state = construction.ValidateDemolition(target);
            int health = target != null ? target.Health : 0, refund = target != null ? target.RefundWood : 0;
            bool changed = DemolitionTarget != target || DemolitionStatus != state || lastTargetHealth != health || lastTargetRefund != refund;
            lastTargetHealth = health; lastTargetRefund = refund;
            DemolitionTarget = target;
            DemolitionStatus = state;
            preview.enabled = target != null;
            if (target != null)
            {
                preview.transform.position = target.transform.position + new Vector3(0, 0, -.4f);
                preview.transform.localScale = new Vector3(target.Footprint.x, target.Footprint.y, 1);
                properties.SetColor(colorId, state == DemolitionResult.Available ? new Color(1f, .65f, .15f) : new Color(.95f, .25f, .25f));
                preview.SetPropertyBlock(properties);
            }
            if (changed) Changed?.Invoke();
        }
        private void UpdateRepair()
        {
            Vector2 point = worldCamera.ScreenToWorldPoint(input.Pointer);
            if (point == lastDemolitionPoint && Time.time < nextPreviewCheck && !input.SelectPressed) return;
            lastDemolitionPoint = point; nextPreviewCheck = Time.time + .1f;
            var target = construction.FindDemolitionTarget(point);
            SetRepairTarget(target);
            if (input.SelectPressed && target != null)
            {
                construction.TryRepair(target);
                SetRepairTarget(construction.FindDemolitionTarget(point));
            }
        }
        private void SetRepairTarget(WallStructure target)
        {
            var state = construction.ValidateRepair(target, out int cost);
            int health = target != null ? target.Health : 0;
            bool changed = RepairTarget != target || RepairStatus != state || RepairCost != cost || lastTargetHealth != health;
            RepairTarget = target; RepairStatus = state; RepairCost = cost; lastTargetHealth = health;
            preview.enabled = target != null;
            if (target != null)
            {
                preview.transform.position = target.transform.position + new Vector3(0, 0, -.4f);
                preview.transform.localScale = new Vector3(target.Footprint.x, target.Footprint.y, 1);
                properties.SetColor(colorId, state == RepairResult.Available ? new Color(.25f, .8f, 1f)
                    : state == RepairResult.AlreadyHealthy ? new Color(.55f, .6f, .65f) : new Color(.95f, .25f, .25f));
                preview.SetPropertyBlock(properties);
            }
            if (changed) Changed?.Invoke();
        }
        private void SetResult(PlacementResult value)
        {
            bool changed = Result != value;
            Result = value;
            properties.SetColor(colorId, value == PlacementResult.Available ? new Color(.3f, .9f, .6f) : new Color(.95f, .25f, .25f));
            preview.SetPropertyBlock(properties);
            if (changed) Changed?.Invoke();
        }
    }
}
