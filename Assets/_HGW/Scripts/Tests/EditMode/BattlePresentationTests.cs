using HGW.ChallengeUI;
using HGW.Tactical;
using NUnit.Framework;
using UnityEngine;

namespace HGW.Tests
{
    public sealed class BattlePresentationTests
    {
        [Test]
        public void LessonAndShortcutsShareOneFadeAndCanBeRecalled()
        {
            var hints = new GuideVisibility();
            var lesson = new GameObject("Lesson");
            var newCard = new GameObject("New card");
            try
            {
                hints.Track(lesson.transform);
                var group = lesson.GetComponent<CanvasGroup>();
                Assert.IsFalse(group.blocksRaycasts);
                hints.Show();
                hints.Advance(5, false);
                Assert.AreEqual(1, group.alpha);
                hints.Advance(.17f, false);
                Assert.That(group.alpha, Is.InRange(.5f, .98f));
                hints.Track(newCard.transform);
                var shortcut = newCard.GetComponent<CanvasGroup>();
                Assert.AreEqual(group.alpha, shortcut.alpha);
                hints.Advance(.4f, false);
                Assert.AreEqual(0, group.alpha);
                hints.Advance(.13f, true);
                Assert.AreEqual(1, group.alpha);
                hints.Advance(20, true);
                Assert.AreEqual(1, shortcut.alpha);
                hints.Advance(.2f, false);
                Assert.That(group.alpha, Is.InRange(.1f, .99f));
                hints.Advance(.4f, false);
                Assert.AreEqual(0, shortcut.alpha);
                Assert.AreEqual(0, group.alpha);
            }
            finally
            {
                Object.DestroyImmediate(lesson);
                Object.DestroyImmediate(newCard);
            }
        }

        [Test]
        public void CloudCourtHasCliffsBelowTheBoardAndNoWaterOrPickingColliders()
        {
            var model = Resources.Load<GameObject>("TideCourt/OilCourt");
            Assert.IsNull(model.transform.Find("Tide"));
            Assert.IsEmpty(model.GetComponentsInChildren<Collider>());
            var cloud = Resources.Load<Texture2D>("TideCourt/CloudBank");
            Assert.IsNotNull(cloud);
            Assert.AreEqual(TextureWrapMode.Repeat, cloud.wrapMode);
            var deck = model.transform.Find("Cloudbank").GetComponent<MeshRenderer>().bounds;
            Assert.Less(deck.max.y, -8f);
            foreach (string part in new[] {"Citadel crag", "Cloudbreak cliffs", "Vaulted causeways"})
            {
                var bounds = model.transform.Find(part).GetComponent<MeshRenderer>().bounds;
                Assert.Less(bounds.min.y, deck.min.y, part);
                Assert.Greater(bounds.max.y, -1.8f, part);
            }
        }

        [Test]
        public void CourtHasOnePaintedSurfaceAtEveryPlayableCoordinate()
        {
            var model = Resources.Load<GameObject>("TideCourt/OilCourt");
            Assert.IsNotNull(model);
            foreach (string map in new[] {"Pigments", "InlaidStone"})
                Assert.IsNotNull(Resources.Load<Texture2D>("TideCourt/" + map), map);
            var shader = Resources.Load<Shader>("TideCourt/Impasto");
            Assert.IsNotNull(shader);
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(shader));
            var tiles = model.transform.Find("Squares").GetComponent<MeshFilter>();
            var mesh = tiles.sharedMesh;
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var uv = mesh.uv;
            const int n = TacticalBattleState.BoardSize;
            var corners = new int[n,n];
            for (int i=0; i<vertices.Length; i++)
            {
                var p = tiles.transform.TransformPoint(vertices[i]);
                if (Mathf.Abs(p.y) > .001f || tiles.transform.TransformDirection(normals[i]).y < .999f)
                    continue;
                int x = Mathf.FloorToInt(p.x + n*.5f);
                int z = Mathf.FloorToInt(p.z + n*.5f);
                corners[x,z]++;
                Assert.AreEqual(.5f-p.x/n, uv[i].x, .001f);
                Assert.AreEqual(.5f-p.z/n, uv[i].y, .001f);
            }
            foreach (int count in corners)
                Assert.AreEqual(8, count, "A chamfered stone should have eight top corners.");
        }
    }
}
