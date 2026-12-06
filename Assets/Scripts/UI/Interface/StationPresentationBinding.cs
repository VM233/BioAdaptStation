using BioAdaptStation.Runtime;
using UnityEngine;

namespace BioAdaptStation.Presentation
{
    [DefaultExecutionOrder(-1000)]
    public sealed class StationPresentationBinding : MonoBehaviour
    {
        [SerializeField] GameController game;
        [SerializeField] SpriteSequencePlayer[] broadcasts;
        [SerializeField] BoardInput input;
        [SerializeField] BoardAmbientMotion ambientMotion;
        [SerializeField] BoardFrameMotion frameMotion;
        [SerializeField] StationAudioDirector audioDirector;

        public void Configure(GameController controller, SpriteSequencePlayer[] players,
            BoardInput boardInput, BoardAmbientMotion ambient, BoardFrameMotion frame, StationAudioDirector audioDirector = null)
        {
            game = controller; broadcasts = players;
            input = boardInput; ambientMotion = ambient; frameMotion = frame;
            this.audioDirector = audioDirector;
        }

        void Awake()
        {
            foreach (var broadcast in broadcasts) broadcast.Bind(game);
            input.Configure(game);
            ambientMotion.Configure(game);
            frameMotion.Configure(game, frameMotion.GetComponent<OrganicGraphic>());
            if (audioDirector != null) audioDirector.Bind(game, game.GetComponent<StationScreenFlow>());
        }
    }
}
