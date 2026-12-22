using UnityEngine;

namespace HGW.ChallengeUI
{
    // One camera, one drifting cloud layer and the same porcelain used on the board.
    internal sealed class TitleCourt : MonoBehaviour
    {
        Camera lens;
        Transform court;
        Material white, black, sky, stone, trim;
        Mesh plinth;

        void Awake()
        {
            lens = new GameObject("Title camera",typeof(Camera)).GetComponent<Camera>();
            lens.orthographic = true;
            lens.orthographicSize = 4;
            lens.transform.rotation = Quaternion.Euler(13,0,0);
            lens.transform.position = -lens.transform.forward*24;
            lens.clearFlags = CameraClearFlags.SolidColor;
            var sun = new GameObject("Dawn").AddComponent<Light>();
            sun.type=LightType.Directional;
            sun.transform.rotation=Quaternion.Euler(48,-38,0);
            sun.shadows=LightShadows.Soft;
            sun.shadowStrength=.75f;
            var backdrop=GameObject.CreatePrimitive(PrimitiveType.Quad);
            backdrop.transform.position=Vector3.forward*8;
            sky=new Material(Resources.Load<Shader>("Chess/TitleSky"));
            sky.mainTexture=Resources.Load<Texture2D>("TideCourt/CloudBank");
            backdrop.GetComponent<Renderer>().sharedMaterial=sky;
            court=new GameObject("Sky court").transform;
            white=Glaze(0xfffcf1,0x727e96);
            black=Glaze(0x47566f,0x151f33);
            stone=Glaze(0xe8e9e6,0x8294aa);
            trim=Glaze(0xe3c18b,0x806147);
            plinth=Hexagon();
            Piece("King",0,0,-1.24f,4.12f,false);
            Piece("Knight",-1.57f,-1.15f,-2.05f,2.56f,true);
            Piece("Queen",1.69f,.44f,-1.8f,3.28f,true);
            Piece("Pawn",.99f,-2.21f,-2.52f,1.78f,false);
            Piece("Pawn",-2.08f,1.88f,-1.54f,1.88f,false);
            Column(-2.92f,.25f,-2.56f,1.14f);
            Column(2.88f,-1.15f,-2.7f,1.14f);
        }

        Material Glaze(int a,int b)
        {
            Color32 Shade(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
            var m=new Material(Resources.Load<Shader>("Chess/Porcelain"));
            m.SetColor("_Light",Shade(a));
            m.SetColor("_Shade",Shade(b));
            m.SetFloat("_Width",.85f);
            return m;
        }

        void Piece(string id,float x,float z,float y,float height,bool dark)
        {
            Column(x,z,y,1.07f);
            var model=Instantiate(Resources.Load<GameObject>("Chess/"+id),court,false);
            model.transform.localRotation=Quaternion.Euler(0,id=="Knight"?-57:14,0);
            var rend=model.GetComponentInChildren<Renderer>();
            model.transform.localScale*=height/rend.bounds.size.y;
            var slots=rend.sharedMaterials;
            for(int i=0;i<slots.Length;i++) slots[i]=(i==0)^dark?white:black;
            rend.sharedMaterials=slots;
            var bounds=rend.bounds;
            model.transform.position+=new Vector3(x-bounds.center.x,y-bounds.min.y,z-bounds.center.z);
        }

        void Column(float x,float z,float y,float radius)
        {
            void Layer(float top,float depth,float size,Material mat)
            {
                var g=new GameObject("Faceted stone",typeof(MeshFilter),typeof(MeshRenderer));
                g.transform.SetParent(court,false);
                g.transform.localPosition=new Vector3(x,top,z);
                g.transform.localScale=new Vector3(size,depth,size);
                g.GetComponent<MeshFilter>().sharedMesh=plinth;
                g.GetComponent<Renderer>().sharedMaterial=mat;
            }
            Layer(y,.13f,radius,white);
            Layer(y-.13f,.05f,radius*.98f,trim);
            Layer(y-.18f,6,radius*.96f,stone);
        }

        static Mesh Hexagon()
        {
            var v=new Vector3[42];
            var t=new int[54];
            Vector3 Point(int i) => Quaternion.Euler(0,i*60,0)*Vector3.forward;
            for(int i=0;i<6;i++)
            {
                int k=i*7, n=i*9;
                var a=Point(i); var b=Point(i+1);
                v[k+1]=a;v[k+2]=b;v[k+3]=a;v[k+4]=a+Vector3.down;v[k+5]=b+Vector3.down;v[k+6]=b;
                for(int j=0;j<6;j++) t[n+j]=k+j;
                t[n+6]=k+3;t[n+7]=k+5;t[n+8]=k+6;
            }
            var mesh=new Mesh{vertices=v,triangles=t};
            mesh.RecalculateNormals();
            return mesh;
        }

        void Update()
        {
            float scale=Mathf.Min(1,lens.aspect*9/16);
            court.localScale=Vector3.one*scale;
            court.position=Vector3.right*3.04f*scale;
            court.rotation=Quaternion.Euler(0,Mathf.Sin(Time.time*.21f)*4,0);
        }
        void OnDestroy()
        {
            Destroy(white); Destroy(black); Destroy(sky); Destroy(stone); Destroy(trim); Destroy(plinth);
        }
    }
}
