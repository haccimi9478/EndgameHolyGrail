using UnityEngine;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    // Draw the guide on the UI canvas. No generated textures or per-frame mesh updates.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class GuideGraphic : MaskableGraphic
    {
        enum Shape { Ribbon, Haze, Strip, Beacon, Step, Seal }
        Shape shape;
        static readonly Color Mist=new Color32(245,245,239,255);
        static readonly Color Gold=IvoryRelief.Gold;

        public static RectTransform Group(Transform parent,string id,float x,float y,float w,float h)
        {
            var r=new GameObject(id,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=Vector2.up;
            r.anchoredPosition=new Vector2(x,-y);
            r.sizeDelta=new Vector2(w,h);
            return r;
        }

        static GuideGraphic Draw(Transform parent,Shape kind,float x,float y,float w,float h)
        {
            var g=Group(parent,kind.ToString(),x,y,w,h).gameObject.AddComponent<GuideGraphic>();
            g.shape=kind;
            g.raycastTarget=false;
            return g;
        }

        public static GuideGraphic Seal(Transform parent,float x,float y,float diameter,Color edge)
        {
            var g=Draw(parent,Shape.Seal,x,y,40,40);
            g.rectTransform.pivot=new Vector2(.5f,.5f);
            g.rectTransform.anchoredPosition=new Vector2(x,-y);
            g.rectTransform.localScale=Vector3.one*(diameter/40);
            g.color=edge;
            return g;
        }

        public static void Heading(RectTransform host,float height=34)
        {
            Draw(host,Shape.Haze,0,0,host.sizeDelta.x,host.sizeDelta.y);
            Draw(host,Shape.Ribbon,0,0,host.sizeDelta.x,height);
            var marker=Draw(host,Shape.Beacon,22,height/2-20,40,40).rectTransform;
            const float scale=.81f;
            marker.anchoredPosition=new Vector2(42-20*scale,20*scale-height/2);
            marker.localScale=Vector3.one*scale;
            Step(host,42,height+20);
        }

        public static void Step(Transform parent,float x,float y) => Draw(parent,Shape.Step,x,y,8,8);
        public static void Strip(RectTransform host) => Draw(host,Shape.Strip,0,0,host.sizeDelta.x,host.sizeDelta.y);
        public static Text Print(Transform parent,Font font,string value,float x,float y,float w,float h,
            int size=18,bool centered=false)
        {
            var t=Group(parent,"Caption",x,y,w,h).gameObject.AddComponent<Text>();
            t.font=font;
            t.text=value;
            t.fontSize=size;
            t.alignment=centered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            t.color=IvoryRelief.Letter;
            t.raycastTarget=false;
            return t;
        }

        public static void Key(Transform parent,Font font,string key,float x,float y,float width,bool onCard=false,
            GuideVisibility hints=null)
        {
            float h=onCard ? 36 : 24;
            var cap=Group(parent,"Key",x,y,width,h);
            IvoryRelief.Add(cap,IvoryRelief.Cut.Badge,0,0,width,h,IvoryRelief.Letter,IvoryRelief.Bronze,1);
            hints?.Track(cap);
            Print(cap,font,key,0,-1,width,h,onCard ? 22 : 15,true).color=Color.white;
        }

        public static void Shortcut(Transform parent,Font font,float x,float y,string key,float width,string action,
            GuideVisibility hints=null)
        {
            Key(parent,font,key,x,y,width,hints:hints);
            Print(parent,font,action,x+width+8,y-2,80,30,17);
        }

        public static Button Action(Transform parent,Font font,float x,float y,float w,string key,
            float keyWidth,string action,UnityEngine.Events.UnityAction callback,GuideVisibility hints=null)
        {
            var host=Group(parent,action,x,y,w,36);
            var hit=host.gameObject.AddComponent<Image>();
            hit.color=Color.clear;
            var b=host.gameObject.AddComponent<Button>();
            b.navigation=new Navigation {mode=Navigation.Mode.None};
            b.onClick.AddListener(callback);
            Key(host,font,key,0,5,keyWidth,hints:hints);
            var label=Print(host,font,action,keyWidth+9,0,w-keyWidth-9,36,18);
            label.color=Color.white;
            b.targetGraphic=label;
            var palette=b.colors;
            palette.normalColor=IvoryRelief.Blue;
            palette.highlightedColor=IvoryRelief.Gold;
            palette.pressedColor=Gold;
            palette.disabledColor=IvoryRelief.Quiet;
            palette.selectedColor=IvoryRelief.Blue;
            label.canvasRenderer.SetColor(IvoryRelief.Blue);
            palette.fadeDuration=.07f;
            b.colors=palette;
            return b;
        }

        static Color Alpha(Color c,float a) { c.a=a; return c; }
        static void Quad(VertexHelper vh,float x,float top,float w,float h,Color a,Color b,Color c,Color d)
        {
            int i=vh.currentVertCount;
            vh.AddVert(new Vector3(x,-top),a,Vector2.zero);
            vh.AddVert(new Vector3(x+w,-top),b,Vector2.zero);
            vh.AddVert(new Vector3(x+w,-top-h),c,Vector2.zero);
            vh.AddVert(new Vector3(x,-top-h),d,Vector2.zero);
            vh.AddTriangle(i,i+1,i+2);
            vh.AddTriangle(i,i+2,i+3);
        }


        static void Ring(VertexHelper vh,float inner,float outer,Color a,Color b,bool centered=false)
        {
            int start=vh.currentVertCount;
            for(int i=0;i<=48;i++)
            {
                float angle=i*Mathf.PI/24;
                var dir=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle));
                var center=centered ? Vector3.zero : new Vector3(20,-20);
                vh.AddVert(center+dir*inner,a,Vector2.zero);
                vh.AddVert(center+dir*outer,b,Vector2.zero);
                if(i==0) continue;
                int k=start+2*i;
                vh.AddTriangle(k-2,k,k-1);
                vh.AddTriangle(k-1,k,k+1);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float w=rectTransform.rect.width, h=rectTransform.rect.height;
            if(shape==Shape.Seal)
            {
                Color stone=new Color32(35,38,43,255);
                Ring(vh,0,9,stone,stone,true);
                Ring(vh,9,15,color,color,true);
                Ring(vh,15,18,stone,stone,true);
                Ring(vh,18,20,stone,Alpha(stone,0),true);
                return;
            }
            if(shape==Shape.Beacon)
            {
                Ring(vh,0,9,Alpha(Gold,.02f),Alpha(Gold,.22f));
                Ring(vh,9,17,Alpha(Gold,.29f),Alpha(Gold,0));
                Ring(vh,7.3f,8.3f,Alpha(Gold,0),Gold);
                Ring(vh,8.3f,10.3f,Gold,Gold);
                Ring(vh,10.3f,11.3f,Gold,Alpha(Gold,0));
                Ring(vh,0,2.1f,Gold,Gold);
                Ring(vh,2.1f,3,Gold,Alpha(Gold,0));
                return;
            }
            if(shape==Shape.Step)
            {
                Ring(vh,0,4,IvoryRelief.Bronze,IvoryRelief.Gold,true);
                return;
            }
            if(shape==Shape.Ribbon)
            {
                Quad(vh,0,0,w,h,new Color32(202,213,219,215),Alpha(Mist,0),Alpha(Mist,0),new Color32(231,235,235,230));
                Quad(vh,0,h-1,w,1,Gold,Alpha(Gold,0),Alpha(Gold,0),Gold);
                return;
            }
            // Feather both axes so the lower edge never cuts across the marble.
            bool strip=shape==Shape.Strip;
            float opacity=strip ? .91f : .88f;
            float x0=strip ? .085f*w : 0, x1=(strip ? .915f : .76f)*w;
            float y0=strip ? .17f*h : .18f*h, y1=(strip ? .83f : .78f)*h;
            void Band(float y,float height,float top,float bottom)
            {
                var a=Alpha(Mist,top);
                var b=Alpha(Mist,bottom);
                var end=Alpha(Mist,0);
                if(strip) Quad(vh,0,y,x0,height,end,a,b,end);
                Quad(vh,x0,y,x1-x0,height,a,a,b,b);
                Quad(vh,x1,y,w-x1,height,a,end,end,b);
            }
            Band(0,y0,0,opacity);
            Band(y0,y1-y0,opacity,opacity);
            Band(y1,h-y1,opacity,0);
        }
    }
}
