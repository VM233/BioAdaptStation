using UnityEngine;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    public sealed class StationHomeMenu : MonoBehaviour
    {
        [SerializeField] GameObject menu;
        [SerializeField] GameObject entry;
        [SerializeField] GameObject prompt;
        [SerializeField] Button resume;
        bool revealed;
        public bool IsMenuVisible => menu.activeSelf;
        public void Configure(GameObject choices, GameObject entryArea, GameObject hint, Button continueButton)
        {
            menu = choices; entry = entryArea; prompt = hint; resume = continueButton;
        }
        public void Show(bool canResume, bool reveal = false)
        {
            revealed |= reveal;
            resume.interactable = canResume;
            Present();
        }
        public void Reveal() { revealed = true; Present(); StationScreenFlow.ClearSelection(); }
        void Present()
        {
            menu.SetActive(revealed); entry.SetActive(!revealed); prompt.SetActive(!revealed);
        }
    }
}
