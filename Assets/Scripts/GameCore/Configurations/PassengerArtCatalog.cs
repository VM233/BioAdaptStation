using System;
using BioAdaptStation.Domain;
using UnityEngine;

namespace BioAdaptStation.Content
{
    [Serializable]
    public sealed class PassengerArtwork
    {
        [SerializeField] PieceKind kind;
        [SerializeField] Sprite body;
        [SerializeField] Sprite head;
        [SerializeField] Sprite separated;

        public PieceKind Kind => kind;
        public Sprite Body => body;
        public Sprite Head => head;
        public Sprite Separated => separated;

        public PassengerArtwork(PieceKind kind, Sprite body, Sprite head = null, Sprite separated = null)
        {
            this.kind = kind;
            this.body = body;
            this.head = head;
            this.separated = separated;
        }

        public Sprite ResolveBody(bool isSeparated) => isSeparated && separated != null ? separated : body;
    }

    [CreateAssetMenu(menuName = "Bio Adapt Station/Passenger Art Catalog")]
    public sealed class PassengerArtCatalog : ScriptableObject
    {
        [SerializeField] PassengerArtwork[] passengers = Array.Empty<PassengerArtwork>();
        [SerializeField] Sprite infection;
        [SerializeField] Sprite cell;
        [SerializeField, Range(1, 2.2f)] float canvasScale = 1.85f;

        public Sprite Infection => infection;
        public Sprite Cell => cell;
        public float CanvasScale => canvasScale;

        public PassengerArtwork Resolve(PieceSnapshot piece) => Get(piece.IsAdapted ? PieceKind.Adapted : piece.Kind);

        public PassengerArtwork Get(PieceKind kind)
        {
            foreach (var artwork in passengers)
                if (artwork != null && artwork.Kind == kind) return artwork;
            throw new InvalidOperationException("Missing passenger artwork: " + kind);
        }

        public void Configure(PassengerArtwork[] entries, Sprite infectionSprite, Sprite cellSprite)
        {
            passengers = entries ?? throw new ArgumentNullException(nameof(entries));
            infection = infectionSprite;
            cell = cellSprite;
        }
    }
}
