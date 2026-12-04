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
        private bool lastCanManage;
        private void OnEnable()
        {
            labor.Changed += Refresh; assignButton.onClick.AddListener(Assign); releaseButton.onClick.AddListener(Release); Refresh();
        }
        private void OnDisable()
        {
            labor.Changed -= Refresh; assignButton.onClick.RemoveListener(Assign); releaseButton.onClick.RemoveListener(Release);
        }
        private void Update() { if (lastCanManage != labor.CanManage) Refresh(); }
        private void Assign() => labor.TryAssignNext();
        private void Release() => labor.TryReleaseLast();
        private void Refresh()
        {
            lastCanManage = labor.CanManage;
            assignButton.interactable = labor.CanAssign; releaseButton.interactable = labor.CanRelease;
            status.text = "PRODUCTION STAFF " + labor.StaffedCount + " / " + labor.WorkplaceCount
                + "\nIDLE CIVILIANS " + labor.Population.AvailableCivilians
                + "\n1 worker per farm or lumber camp"
                + "\n" + (!lastCanManage ? "Manage during preparation" : labor.WorkplaceCount == 0 ? "Build a farm or lumber camp" : "Assign oldest / release newest");
        }
    }
}
