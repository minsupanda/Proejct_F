using UnityEngine;
using UnityEngine.UI;
using ProjectF.Construction;

namespace ProjectF.Economy
{
    /// <summary>Shares the economy panel footprint so management UI does not cover camp selection.</summary>
    public sealed class EconomyPanelTabs : MonoBehaviour
    {
        [SerializeField] private GameObject foodPanel;
        [SerializeField] private GameObject housingPanel;
        [SerializeField] private Button foodButton;
        [SerializeField] private Button housingButton;
        [SerializeField] private WallPlacementController placement;
        [SerializeField] private GameObject laborPanel;
        [SerializeField] private Button laborButton;
        [SerializeField] private GameObject lumberPanel;
        [SerializeField] private Button lumberButton;
        private int activeTab;
        public bool ShowingHousing => activeTab == 1;
        public bool ShowingLabor => activeTab == 2;
        public bool ShowingLumber => activeTab == 3;
        private void OnEnable()
        {
            foodButton.onClick.AddListener(ShowFood); housingButton.onClick.AddListener(ShowHousing);
            if (laborButton != null) laborButton.onClick.AddListener(ShowLabor);
            if (lumberButton != null) lumberButton.onClick.AddListener(ShowLumber);
            Refresh();
        }
        private void OnDisable()
        {
            foodButton.onClick.RemoveListener(ShowFood); housingButton.onClick.RemoveListener(ShowHousing);
            if (laborButton != null) laborButton.onClick.RemoveListener(ShowLabor);
            if (lumberButton != null) lumberButton.onClick.RemoveListener(ShowLumber);
        }
        public void ShowFood() => Select(0);
        public void ShowHousing() => Select(1);
        public void ShowLabor() { if (laborPanel != null) Select(2); }
        public void ShowLumber() { if (lumberPanel != null) Select(3); }
        private void Select(int tab) { if (activeTab != tab) placement.Cancel(); activeTab = tab; Refresh(); }
        private void Refresh()
        {
            foodPanel.SetActive(activeTab == 0); housingPanel.SetActive(ShowingHousing);
            if (laborPanel != null) laborPanel.SetActive(ShowingLabor);
            if (lumberPanel != null) lumberPanel.SetActive(ShowingLumber);
            foodButton.interactable = activeTab != 0; housingButton.interactable = !ShowingHousing;
            if (laborButton != null) laborButton.interactable = !ShowingLabor;
            if (lumberButton != null) lumberButton.interactable = !ShowingLumber;
        }
    }
}
