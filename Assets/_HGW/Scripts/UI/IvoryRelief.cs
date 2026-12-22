using UnityEngine;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    // The bevels have a fixed screen-space width, even on the large menu surround.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class IvoryRelief : MaskableGraphic
    {
        internal enum Cut { Hall, Tablet, Arch, Button, Gem, Card, Mist, Rule, Badge, Well, Inlay }
        internal static readonly Color Letter=new Color32(43,57,78,255);
        internal static readonly Color Quiet=new Color32(75,93,113,255);
        internal static readonly Color Gold=new Color32(137,91,42,255);
        internal static readonly Color Bronze=new Color32(184,150,97,255);
        internal static readonly Color Blue=new Color32(44,90,109,255);
        internal static readonly Color Ivory=new Color32(247,245,237,255);
        internal static readonly Color Stone=new Color32(215,223,230,255);
        internal static readonly Color Wine=new Color32(141,65,58,255);
        static readonly Color Shade=new Color32(70,82,99,255);

        Cut cut,outline;
        float depth;
        Color trim;
        Texture clouds;
        public override Texture mainTexture => clouds ? clouds : base.mainTexture;
        readonly Vector2[] path=new Vector2[12];
        int length;
        float w,h,ox,oy;

        internal static IvoryRelief Add(Transform parent,Cut shape,float x,float y,float width,float height,
            Color tone,Color edge,float thickness=4)
        {
            var r=CardSurface.Layer(parent,shape.ToString(),x,y,width,height);
            var g=r.gameObject.AddComponent<IvoryRelief>();
            g.raycastTarget=false;
            g.cut=shape;
            g.color=tone;
            g.trim=edge;
            g.depth=thickness;
            if(shape==Cut.Mist) g.clouds=Resources.Load<Texture2D>("TideCourt/CloudBank");
            return g;
        }

        internal static IvoryRelief Mount(RectTransform r,Cut shape,Color tone,Color edge,float depth=4)
        {
            var old=r.GetComponent<Image>();
            if(old) old.color=Color.clear;
            float width=r.sizeDelta.x, height=r.sizeDelta.y;
            var g=Add(r,shape,0,0,width,height,tone,edge,depth);
            g.transform.SetAsFirstSibling();
            if(shape==Cut.Hall || shape==Cut.Arch || shape==Cut.Tablet || shape==Cut.Card)
                Add(r,Cut.Mist,0,0,width,height,new Color(1,1,1,shape==Cut.Hall?.52f:.22f),edge,0).outline=shape;
            return g;
        }

        internal static void Rule(Transform parent,float x,float y,float width) =>
            Add(parent,Cut.Rule,x,y-5,width,10,Bronze,Bronze,0);

        internal static void Piece(Transform parent,int index,float cx,float cy,float size)
        {
            Add(parent,Cut.Gem,cx-size*.5f,cy-size*.5f,size,size,Letter,Bronze,3);
            var icon=CardSurface.Layer(parent,"Porcelain",cx-size*.47f,cy-size*.47f,size*.94f,size*.94f)
                .gameObject.AddComponent<RawImage>();
            icon.raycastTarget=false;
            icon.texture=Resources.Load<Texture2D>("Chess/PieceIcons");
            icon.uvRect=new Rect(index/6f,.5f,1f/6,.5f);
        }

        void Outline(Cut style,float d,float dy=0)
        {
            length=0;
            void P(float x,float y)=>path[length++]=new Vector2(x,y+dy);
            float cx=w*.5f,cy=h*.5f;
            if(style==Cut.Gem)
            {
                for(int i=0;i<12;i++)
                {
                    float a=i*Mathf.PI/6;
                    P(cx+Mathf.Sin(a)*(cx-d),cy-Mathf.Cos(a)*(cy-d));
                }
                return;
            }
            float corner=style switch {
                Cut.Button=>Mathf.Min(cy*.8f,24), Cut.Hall=>35, Cut.Arch=>21,
                Cut.Card=>15, Cut.Badge=>cy*.8f, _=>Mathf.Min(16,cy*.42f)
            };
            float c=Mathf.Max(2,corner-d*.55f);
            if(style==Cut.Arch)
            {
                P(cx,d); P(w*.83f-d*.25f,15+d); P(w-d,49+d*.4f);
            }
            else
            {
                P(d+c,d); P(w-d-c,d); P(w-d,d+c);
            }
            P(w-d,h-d-c); P(w-d-c,h-d);
            if(style==Cut.Arch) P(cx,h-d+11);
            P(d+c,h-d); P(d,h-d-c);
            if(style==Cut.Arch) { P(d,49+d*.4f); P(w*.17f+d*.25f,15+d); }
            else P(d,d+c);
        }

        void V(VertexHelper vh,Vector2 p,Color tint)
        {
            vh.AddVert(new Vector3(ox+p.x,oy-p.y),tint,new Vector2(p.x/w,1-p.y/h));
        }

        void Face(VertexHelper vh,Cut shape,float inset,Color top,Color bottom,float dy=0)
        {
            Outline(shape,inset,dy);
            int first=vh.currentVertCount;
            for(int i=0;i<length;i++)
            {
                var p=path[i];
                V(vh,p,Color.Lerp(top,bottom,Mathf.Clamp01(p.y/h*.73f+p.x/w*.27f)));
                if(i>=2) vh.AddTriangle(first,first+i-1,first+i);
            }
        }

        void Rim(VertexHelper vh,float start,float end,Color light,Color shade)
        {
            int first=vh.currentVertCount;
            for(int k=0;k<2;k++)
            {
                Outline(cut,k==0?start:end);
                for(int i=0;i<length;i++)
                {
                    var a=path[i];var b=path[(i+1)%length];
                    float t=Vector2.Dot((b-a).normalized,new Vector2(.77f,-.63f));
                    var tint=Color.Lerp(shade,light,.5f+t*.5f);
                    V(vh,a,tint);V(vh,b,tint);
                }
            }
            for(int i=0;i<length;i++)
            {
                int a=first+2*i,b=a+2*length;
                vh.AddTriangle(a,a+1,b+1); vh.AddTriangle(a,b+1,b);
            }
        }

        void Line(VertexHelper vh,float x0,float x1,float y,Color a,Color b)
        {
            int k=vh.currentVertCount;
            V(vh,new Vector2(x0,y),a);V(vh,new Vector2(x1,y),b);
            V(vh,new Vector2(x1,y+1.3f),b);V(vh,new Vector2(x0,y+1.3f),a);
            vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);
        }

        void Diamond(VertexHelper vh,float x,float y,float radius,Color tint)
        {
            int k=vh.currentVertCount;
            V(vh,new Vector2(x,y-radius),tint);V(vh,new Vector2(x+radius,y),tint);
            V(vh,new Vector2(x,y+radius),tint);V(vh,new Vector2(x-radius,y),tint);
            vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect=rectTransform.rect;
            w=rect.width;h=rect.height;ox=rect.xMin;oy=rect.yMax;
            if(w<1 || h<1) return;
            if(cut==Cut.Mist)
            {
                Face(vh,outline,6,color,color);
                return;
            }
            if(cut==Cut.Inlay)
            {
                float r=Mathf.Min(w,h)*.5f;
                Diamond(vh,w*.5f,h*.5f+1,r,Letter);
                Diamond(vh,w*.5f,h*.5f,r,trim);
                Diamond(vh,w*.5f,h*.5f,r-1,Ivory);
                Diamond(vh,w*.5f,h*.5f,r-2,color);
                return;
            }
            if(cut==Cut.Rule)
            {
                float mid=w*.5f;
                var clear=new Color(color.r,color.g,color.b,0);
                Line(vh,0,mid-9,4,clear,color);Line(vh,mid+9,w,4,color,clear);
                Diamond(vh,mid,5,5,color);Diamond(vh,mid,5,2,Ivory);
                return;
            }
            bool small=cut==Cut.Button || cut==Cut.Badge || cut==Cut.Gem;
            float bevel=small?3:cut==Cut.Hall?10:5;
            if(depth>0)
            {
                for(int i=3;i>0;i--)
                {
                    var shade=new Color(.07f,.12f,.19f,.065f*i);
                    Face(vh,cut,-i*depth*.36f,shade,shade,depth*1.36f);
                }
                Face(vh,cut,0,Shade,Letter,depth);
                Face(vh,cut,1,Stone,new Color32(111,126,143,255),depth-1);
            }
            Face(vh,cut,0,Shade,Letter);
            Rim(vh,1,bevel,Color.white,new Color32(143,157,172,255));
            Face(vh,cut,bevel,Color.Lerp(color,Color.white,.15f),Color.Lerp(color,Shade,.10f));
            Rim(vh,bevel,bevel+1.35f,trim,trim);
            if(!small)
            {
                Rim(vh,bevel+1.35f,bevel+3,Color.white,Stone);
                if(cut==Cut.Hall || cut==Cut.Arch)
                {
                    Rim(vh,bevel+5,bevel+6,Bronze,Bronze);
                    if(cut==Cut.Hall)
                    {
                        foreach(float x in new[]{39f,w-39}) foreach(float y in new[]{39f,h-39})
                        {
                            Diamond(vh,x,y,6,Bronze);
                            Diamond(vh,x,y,3,Color.white);
                        }
                    }
                }
            }
            else if(cut==Cut.Button && w>=100)
            {
                Diamond(vh,15,h*.5f,3.5f,trim);
                Diamond(vh,w-15,h*.5f,3.5f,trim);
            }
        }
    }
}
