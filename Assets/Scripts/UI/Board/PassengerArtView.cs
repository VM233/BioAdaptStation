using BioAdaptStation.Content;
using BioAdaptStation.Domain;
using UnityEngine;

namespace BioAdaptStation.Presentation
{
    public sealed class PassengerArtView : MonoBehaviour
    {
        [SerializeField] PassengerArtCatalog catalog;
        [SerializeField] SpriteGraphic body;
        [SerializeField] SpriteGraphic head;
        [SerializeField] SpriteGraphic spores;
        PieceSnapshot piece;
        bool separated;

        public PieceKind PresentedKind { get; private set; }
        public Sprite BodySprite => body.Sprite;
        public Sprite HeadSprite => head.Sprite;
        public PassengerArtCatalog Catalog => catalog;

        public void Configure(PassengerArtCatalog source, SpriteGraphic bodyLayer, SpriteGraphic headLayer, SpriteGraphic infectionLayer)
        {
            catalog = source;
            body = bodyLayer;
            head = headLayer;
            spores = infectionLayer;
            ((RectTransform)transform).sizeDelta = Vector2.zero;
            transform.localScale = Vector3.one * catalog.CanvasScale;
        }

        public void Bind(PieceSnapshot snapshot, bool familySeparated)
        {
            piece = snapshot;
            separated = familySeparated;
            var artwork = catalog.Resolve(snapshot);
            PresentedKind = artwork.Kind;
            body.SetSprite(artwork.ResolveBody(familySeparated));
            head.SetSprite(artwork.Head);
            head.gameObject.SetActive(artwork.Head != null);
            bool infected = snapshot.Kind == PieceKind.Spore && !snapshot.IsAdapted;
            spores.SetSprite(catalog.Infection);
            spores.gameObject.SetActive(infected);
        }

        public void Present(float elapsed, float reaction, float infectionFlash)
        {
            float phase = elapsed * 1.8f + piece.Id * 1.73f;
            float glow = piece.IsAdapted ? .9f : piece.Kind == PieceKind.Factor ? .75f : .2f;
            float palette = piece.Kind == PieceKind.Spore ? 2 : piece.IsAdaptive ? 1 : 0;
            var state = new Vector4(glow + reaction * .3f, infectionFlash, palette, 0);
            body.SetState(state);
            head.SetState(state);
            head.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(phase * .8f) * 1.4f + reaction * Mathf.Sin(elapsed * 23) * 3);
            head.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(phase * .9f) * 1.1f, Mathf.Sin(phase) * 1.5f);
            if (spores.gameObject.activeSelf)
            {
                spores.color = new Color(1, 1, 1, .6f + Mathf.Sin(phase * 1.6f) * .2f);
                spores.SetState(new Vector4(.8f, infectionFlash, 2, 0));
                spores.rectTransform.localScale = Vector3.one * (1.2f + Mathf.Sin(phase * 1.3f) * .12f + infectionFlash * .25f);
                spores.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(phase * .7f) * 10);
            }
            if (separated && piece.Kind == PieceKind.Parent)
                body.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(phase * 2.7f) * 1.3f);
            else body.rectTransform.localRotation = Quaternion.identity;
        }
    }
}
