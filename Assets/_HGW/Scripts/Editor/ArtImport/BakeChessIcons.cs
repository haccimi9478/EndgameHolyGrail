using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HGW.ArtImport
{
    // Keep the same six Blender silhouettes on the board and on the timeline.
    public static class BakeChessIcons
    {
        const int Size=256;
        const string Path="Assets/_HGW/Resources/Chess/PieceIcons.png";
        static readonly string[] Pieces={"King","Queen","Rook","Knight","Bishop","Pawn"};

        [MenuItem("HGW/Art/Bake chess icons")]
        public static void Bake()
        {
            var scene=EditorSceneManager.NewPreviewScene();
            var previous=RenderTexture.active;
            var atlas=new Texture2D(Size*Pieces.Length,Size*2,TextureFormat.RGBA32,false);
            var rt=RenderTexture.GetTemporary(Size,Size,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var white=new Material(Resources.Load<Shader>("Chess/Porcelain"));
            var black=new Material(white);
            try
            {
                white.SetColor("_Shade",new Color32(143,143,147,255));
                white.SetColor("_Light",new Color32(255,252,243,255));
                white.SetColor("_Edge",new Color32(34,35,39,255));
                black.SetColor("_Shade",new Color32(21,21,25,255));
                black.SetColor("_Light",new Color32(94,96,104,255));
                black.SetColor("_Edge",new Color32(13,13,15,255));
                white.SetFloat("_Width",1.8f);
                black.SetFloat("_Width",1.8f);
                var rig=EditorUtility.CreateGameObjectWithHideFlags("Icon camera",HideFlags.HideAndDontSave,typeof(Camera));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(rig,scene);
                var cam=rig.GetComponent<Camera>();
                cam.scene=scene;
                cam.enabled=false;
                cam.orthographic=true;
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=Color.clear;
                cam.nearClipPlane=.1f;
                cam.farClipPlane=30;
                cam.targetTexture=rt;
                cam.aspect=1;
                var key=new GameObject("Key");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(key,scene);
                key.transform.rotation=Quaternion.Euler(40,49,0);
                key.AddComponent<Light>().type=LightType.Directional;
                for(int i=0;i<Pieces.Length;i++)
                {
                    var prefab=Resources.Load<GameObject>("Chess/"+Pieces[i]);
                    var piece=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
                    var rend=piece.GetComponentInChildren<MeshRenderer>();
                    var slots=rend.sharedMaterials;
                    var bounds=rend.bounds;
                    cam.transform.rotation=Quaternion.Euler(i==2 ? 17 : 10, i==3 ? -14 : 8,0);
                    cam.transform.position=bounds.center-cam.transform.forward*10;
                    cam.orthographicSize=bounds.size.y*(i==2 || i==5 ? .794f : .74f);
                    for(int row=0;row<2;row++)
                    {
                        for(int j=0;j<slots.Length;j++) slots[j]=(row==1)==(j==0)?white:black;
                        rend.sharedMaterials=slots;
                        cam.Render();
                        RenderTexture.active=rt;
                        atlas.ReadPixels(new Rect(0,0,Size,Size),Size*i,Size*row,false);
                    }
                    Object.DestroyImmediate(piece);
                }
                atlas.Apply();
                File.WriteAllBytes(Path,atlas.EncodeToPNG());
                AssetDatabase.ImportAsset(Path,ImportAssetOptions.ForceSynchronousImport);
                var importer=(TextureImporter)AssetImporter.GetAtPath(Path);
                importer.npotScale=TextureImporterNPOTScale.None;
                importer.wrapMode=TextureWrapMode.Clamp;
                importer.alphaIsTransparency=true;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.filterMode=FilterMode.Trilinear;
                importer.mipmapEnabled=true;
                importer.SaveAndReimport();
                Debug.Log("Baked chess icons to "+Path);
                cam.targetTexture=null;
            }
            finally
            {
                RenderTexture.active=previous;
                EditorSceneManager.ClosePreviewScene(scene);
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(white);
                Object.DestroyImmediate(black);
                Object.DestroyImmediate(atlas);
            }
        }
    }
}
