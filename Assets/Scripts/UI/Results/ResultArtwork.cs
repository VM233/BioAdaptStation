using UnityEngine;
using UnityEngine.UI;

namespace BioAdaptStation.Presentation
{
    public sealed class ResultArtwork : MonoBehaviour
    {
        [SerializeField] Image backdrop;
        [SerializeField] Image characters;
        [SerializeField] Image celebration;
        [SerializeField] Image action;
        [SerializeField] Sprite victoryBackdrop;
        [SerializeField] Sprite defeatBackdrop;
        [SerializeField] Sprite victoryCharacters;
        [SerializeField] Sprite defeatCharacters;
        [SerializeField] Sprite nextIcon;
        [SerializeField] Sprite restartIcon;

        public Sprite CharacterSprite => characters.sprite;
        public Sprite ActionSprite => action.sprite;

        public void Configure(Image background, Image portrait, Image rays, Image buttonIcon, Sprite winBackground, Sprite loseBackground, Sprite winPortrait, Sprite losePortrait, Sprite next, Sprite restart)
        {
            backdrop = background;
            characters = portrait;
            celebration = rays;
            action = buttonIcon;
            victoryBackdrop = winBackground;
            defeatBackdrop = loseBackground;
            victoryCharacters = winPortrait;
            defeatCharacters = losePortrait;
            nextIcon = next;
            restartIcon = restart;
        }

        public void Show(bool won, bool next)
        {
            backdrop.sprite = won ? victoryBackdrop : defeatBackdrop;
            characters.sprite = won ? victoryCharacters : defeatCharacters;
            characters.rectTransform.anchoredPosition = won ? new Vector2(645, -221.5f) : new Vector2(649, -188.5f);
            characters.rectTransform.sizeDelta = won ? new Vector2(658.5f, 559.5f) : new Vector2(644, 602.5f);
            celebration.gameObject.SetActive(won);
            action.sprite = next ? nextIcon : restartIcon;
            action.rectTransform.sizeDelta = next ? new Vector2(140, 68) : new Vector2(68, 79);
        }

        public void Present(float elapsed)
        {
            characters.rectTransform.localScale = Vector3.one * (1 + Mathf.Sin(elapsed * 2.6f) * .012f);
        }
    }
}
