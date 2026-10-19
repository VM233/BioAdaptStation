using System;
using System.Collections.Generic;
using BioAdaptStation.Content;
using BioAdaptStation.Domain;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BioAdaptStation.Tests
{
    public sealed class ArtworkCatalogTests
    {
        PassengerArtCatalog catalog;

        [SetUp]
        public void Setup()
        {
            catalog = AssetDatabase.LoadAssetAtPath<PassengerArtCatalog>("Assets/GameResources/Configurations/Art/Passenger Art Catalog.asset");
            Assert.That(catalog, Is.Not.Null);
        }

        [Test]
        public void EveryPassengerUsesTheSameUntrimmedCanvasAndPivot()
        {
            var sprites = new HashSet<Sprite>();
            foreach (PieceKind kind in Enum.GetValues(typeof(PieceKind)))
            {
                if (kind == PieceKind.Void) continue;
                var art = catalog.Get(kind);
                Assert.That(art.Body, Is.Not.Null, kind.ToString());
                sprites.Add(art.Body);
                if (art.Head != null) sprites.Add(art.Head);
                if (art.Separated != null) sprites.Add(art.Separated);
            }
            sprites.Add(catalog.Infection);
            foreach (var sprite in sprites)
            {
                Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(512, 512)), sprite.name);
                Assert.That(sprite.pivot, Is.EqualTo(new Vector2(256, 256)), sprite.name);
                Assert.That(sprite.pixelsPerUnit, Is.EqualTo(100), sprite.name);
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
                Assert.That(importer.mipmapEnabled, Is.False, sprite.name);
                Assert.That(importer.alphaIsTransparency, Is.True, sprite.name);
            }
            Assert.That(sprites.Count, Is.EqualTo(15));
        }

        [Test]
        public void RolesAndFamilyExpressionsUseDistinctAuthoredAssets()
        {
            Assert.That(catalog.Get(PieceKind.RoundPassenger).Head.name, Is.EqualTo("Penguin Head"));
            Assert.That(catalog.Get(PieceKind.AngularPassenger).Head.name, Is.EqualTo("Cow Head"));
            Assert.That(catalog.Get(PieceKind.Squid).Head.name, Is.EqualTo("Squid Head"));
            Assert.That(catalog.Get(PieceKind.Spore).Head.name, Is.EqualTo("Spore Head"));
            Assert.That(catalog.Get(PieceKind.Adapted).Body.name, Is.EqualTo("Adapted Passenger"));
            Assert.That(catalog.Get(PieceKind.Factor).Body, Is.Not.EqualTo(catalog.Get(PieceKind.Adapted).Body));
            foreach (var kind in new[] { PieceKind.Parent, PieceKind.Child })
            {
                var art = catalog.Get(kind);
                Assert.That(art.ResolveBody(false), Is.EqualTo(art.Body));
                Assert.That(art.ResolveBody(true), Is.EqualTo(art.Separated));
                Assert.That(art.Separated, Is.Not.EqualTo(art.Body));
            }
        }
    }
}
