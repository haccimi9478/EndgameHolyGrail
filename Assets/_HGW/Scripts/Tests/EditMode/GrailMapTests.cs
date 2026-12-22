using System.Collections.Generic;
using HGW.ChallengeUI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HGW.Tests
{
    public class GrailMapTests
    {
        [Test]
        public void RepeatedRoutesKeepPreviousPathsAndRespectLockedBridges()
        {
            var grid = new ExplorationGrid
            {
                cells = new[]
                {
                    new ExplorationGrid.Cell { links = new[] { 1, 2 } },
                    new ExplorationGrid.Cell { links = new[] { 0, 3 }, occupied = true },
                    new ExplorationGrid.Cell { links = new[] { 0, 3 }, stage = 1 },
                    new ExplorationGrid.Cell { links = new[] { 1, 2 } }
                }
            };
            var detour = grid.Route(0, 3, _ => false, 1);
            var fallback = grid.Route(0, 3, _ => false, 0);
            CollectionAssert.AreEqual(new[] { 2, 3 }, detour);
            CollectionAssert.AreEqual(new[] { 1, 3 }, fallback);
            Assert.IsEmpty(grid.Route(0, 2, null, 0));
        }

        [Test]
        public void OrdinaryCombatUsesMirroredWhiteSwords()
        {
            var model=Resources.Load<GameObject>("IslandPieces/CrossedSwords");
            var a=model.transform.Find("Dawn").GetComponent<MeshFilter>();
            var b=model.transform.Find("Dusk").GetComponent<MeshFilter>();
            Assert.IsNotNull(model.transform.Find("Seal"));
            Assert.AreEqual(a.transform.localPosition,b.transform.localPosition);
            Assert.AreEqual(a.sharedMesh.triangles.Length,b.sharedMesh.triangles.Length);
            var white=a.GetComponent<Renderer>().sharedMaterial;
            foreach (var mesh in model.GetComponentsInChildren<MeshRenderer>())
            {
                Assert.AreEqual(1,mesh.sharedMaterials.Length);
                Assert.AreSame(white,mesh.sharedMaterial);
                Assert.AreEqual(Color.white,mesh.sharedMaterial.color);
            }
            // FBX hard edges may duplicate a point for different normals.
            var left=new HashSet<Vector3Int>();
            var right=new HashSet<Vector3Int>();
            foreach (var v in a.sharedMesh.vertices)
                left.Add(Vector3Int.RoundToInt(new Vector3(-v.x,v.y,v.z)*100000));
            foreach (var v in b.sharedMesh.vertices)
                right.Add(Vector3Int.RoundToInt(v*100000));
            Assert.IsTrue(left.SetEquals(right));
        }

        [Test]
        public void AbbeyToSpireTraversesEveryOuterIsland()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/_HGW/Scenes/GameBoard.unity");
            try
            {
                var board = System.Array.Find(scene.GetRootGameObjects(), go => go.name == "GameBoard");
                Assert.IsNull(board.GetComponent<SaberChallengeDemo>());
                var explorer = board.GetComponent<IslandExploration>();
                Assert.IsTrue(explorer.enabled);
                using var data = new SerializedObject(explorer);
                var world = (GameObject)data.FindProperty("worldRoot").objectReferenceValue;
                var camera = (Camera)data.FindProperty("mapCamera").objectReferenceValue;
                var map = (Transform)data.FindProperty("grailMap").objectReferenceValue;
                var asset = (TextAsset)data.FindProperty("gridData").objectReferenceValue;
                var grid = JsonUtility.FromJson<ExplorationGrid>(asset.text);
                Assert.IsTrue(camera.orthographic && camera.transform.IsChildOf(world.transform));
                Assert.IsFalse(map.Find("Batch_22_Bridges").gameObject.activeSelf);
                Assert.IsTrue(world.transform.Find("CoastBridges").gameObject.activeSelf);
                Assert.AreEqual(451, grid.cells.Length);
                Assert.AreEqual(0, grid.cells[grid.spawn].stage);
                Assert.Less(Vector3.Distance(grid.cells[grid.spawn].Top, map.Find("20_Landmarks/AshAbbey").position), 2f);
                var end = grid.Nearest(map.Find("30_Events/Socket_Boss").position);
                var stages = new List<int>{0};
                foreach (var cell in grid.Route(grid.spawn,end))
                    if (grid.cells[cell].stage != stages[stages.Count-1]) stages.Add(grid.cells[cell].stage);
                CollectionAssert.AreEqual(new[]{0,1,2,3,4,5,6,7,8,9,10},stages);
                int spans = 0;
                for (int i=0;i<grid.cells.Length;i++)
                {
                    var cell=grid.cells[i];
                    if (i!=grid.spawn) Assert.IsNotEmpty(grid.Route(grid.spawn,i));
                    Assert.AreEqual(i,grid.Pick(new Ray(cell.Top+Vector3.up*25,Vector3.down)));
                    foreach (var j in cell.links)
                    {
                        Assert.IsTrue(grid.Adjacent(j,i));
                        var other=grid.cells[j];
                        Assert.LessOrEqual(Mathf.Abs(cell.stage-other.stage),1);
                        if (i<j && Vector2.Distance(new Vector2(cell.x,cell.z),new Vector2(other.x,other.z))>1.1f) spans++;
                    }
                }
                Assert.AreEqual(8,spans);
                foreach (var name in new[]{"Pilgrim","Warden","Oracle","Thorn","Crown","Vanguard","Codex"})
                    Assert.NotNull(Resources.Load<GameObject>("IslandPieces/"+name).GetComponentInChildren<MeshRenderer>());
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
