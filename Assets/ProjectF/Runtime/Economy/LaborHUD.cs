using UnityEngine;
using UnityEngine.UI;

namespace ProjectF.Economy
{
    public sealed class LaborHUD : MonoBehaviour
    {
        [SerializeField] private EstateLabor labor;
        [SerializeField] private Text status;
        [SerializeField] private Button assignButton;
        [SerializeField] private Button releaseButton;
        [SerializeField] private Button filterButton;
        [SerializeField] private Text filterLabel;
        private ProductionKind? filter;
        private bool lastCanManage;
        private void OnEnable()
        {
            labor.Changed += Refresh; assignButton.onClick.AddListener(Assign); releaseButton.onClick.AddListener(Release);
            if (filterButton != null) filterButton.onClick.AddListener(ChangeFilter);
            Refresh();
        }
        private void OnDisable()
        {
            labor.Changed -= Refresh; assignButton.onClick.RemoveListener(Assign); releaseButton.onClick.RemoveListener(Release);
            if (filterButton != null) filterButton.onClick.RemoveListener(ChangeFilter);
        }
        private void Update() { if (lastCanManage != labor.CanManage) Refresh(); }
        private void Assign() => labor.TryAssignNext(filter);
        private void Release() => labor.TryReleaseLast(filter);
        private void ChangeFilter()
        {
            filter = filter switch
            {
                null => ProductionKind.Farm,
                ProductionKind.Farm => ProductionKind.Lumber,
                _ => null
            };
            Refresh();
        }
        private void Refresh()
        {
            lastCanManage = labor.CanManage;
            assignButton.interactable = labor.CanAssignTo(filter);
            releaseButton.interactable = labor.CanReleaseFrom(filter);
            int staffed = filter.HasValue ? labor.Count(filter.Value, true) : labor.StaffedCount;
            int total = filter.HasValue ? labor.Count(filter.Value) : labor.WorkplaceCount;
            if (filterLabel != null)
                filterLabel.text = filter switch
                {
                    ProductionKind.Farm => "FACILITY: FARMS  >",
                    ProductionKind.Lumber => "FACILITY: LUMBER CAMPS  >",
                    _ => "FACILITY: ALL  >"
                };
            status.text = "STAFF " + staffed + " / " + total + "   |   IDLE " + labor.Population.AvailableCivilians
                + "\n" + (lastCanManage ? "Assign oldest / release newest" : "Manage during preparation");
        }
    }
}
