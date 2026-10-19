using BioAdaptStation.Runtime;
using UnityEngine;

namespace BioAdaptStation.Presentation
{
    [DefaultExecutionOrder(-1000)]
    public sealed class StationPresentationBinding : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] StationScreenFlow screens;
        [SerializeField] StationTutorial tutorial;
        [SerializeField] SpriteSequencePlayer[] broadcasts;
        [SerializeField] BoardInput input;
        [SerializeField] BoardAmbientMotion ambientMotion;
        [SerializeField] BoardFrameMotion frameMotion;

        public void Configure(GameController controller, StationScreenFlow flow, StationTutorial guide, SpriteSequencePlayer[] players,
            BoardInput boardInput, BoardAmbientMotion ambient, BoardFrameMotion frame)
        {
            game = controller; screens = flow; tutorial = guide; broadcasts = players;
            input = boardInput; ambientMotion = ambient; frameMotion = frame;
        }

        void Awake()
        {
            tutorial.Bind(game, screens);
            foreach (var broadcast in broadcasts) broadcast.Bind(game);
            input.Configure(game);
            ambientMotion.Configure(game);
            frameMotion.Configure(game, frameMotion.GetComponent<OrganicGraphic>());
        }
    }
}
