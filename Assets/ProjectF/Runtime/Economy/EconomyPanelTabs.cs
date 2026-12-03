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
        public bool ShowingHousing { get; private set; }
        private void OnEnable()
        {
            foodButton.onClick.AddListener(ShowFood); housingButton.onClick.AddListener(ShowHousing);
            Refresh();
        }
        private void OnDisable()
        {
            foodButton.onClick.RemoveListener(ShowFood); housingButton.onClick.RemoveListener(ShowHousing);
        }
        public void ShowFood() { if (ShowingHousing) placement.Cancel(); ShowingHousing = false; Refresh(); }
        public void ShowHousing() { if (!ShowingHousing) placement.Cancel(); ShowingHousing = true; Refresh(); }
        private void Refresh()
        {
            foodPanel.SetActive(!ShowingHousing); housingPanel.SetActive(ShowingHousing);
            foodButton.interactable = ShowingHousing; housingButton.interactable = !ShowingHousing;
        }
    }
}
