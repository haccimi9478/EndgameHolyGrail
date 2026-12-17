using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace HGW.ChallengeUI
{
    // The outer hit rectangle never moves. Only the artwork is animated.
    public sealed class CardSurface : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        public static readonly Color Ink = new Color32(23,29,37,255);
        public static readonly Color Paper = new Color32(240,241,236,255);
        public static readonly Color Mint = new Color32(45,227,184,255);
        public static readonly Color Amber = new Color32(255,176,67,255);
        public static readonly Color Rose = new Color32(255,85,112,255);
        public static readonly Color Grey = new Color32(186,197,203,255);

        RectTransform hit, face;
        Button button;
        CanvasGroup group;
        Image lip, shadow;
        CardSheen sheen;
        Camera cam;
        bool over, down, idle;
        float lift, sweep;
        Vector2 tilt;
        Color accent;

        public static RectTransform Layer(Transform parent,string name,float x,float y,float w,float h)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.anchorMin=r.anchorMax=r.pivot=Vector2.up;
            r.anchoredPosition=new Vector2(x,-y);
            r.sizeDelta=new Vector2(w,h);
            return r;
        }

        public static Image Fill(Transform parent,float x,float y,float w,float h,Color color)
        {
            var image=Layer(parent,"Trim",x,y,w,h).gameObject.AddComponent<Image>();
            image.color=color;
            image.raycastTarget=false;
            return image;
        }

        public static void Depth(RectTransform panel,Color accent,float depth=5)
        {
            var w=panel.sizeDelta.x;
            var h=panel.sizeDelta.y;
            var cast=panel.gameObject.AddComponent<Shadow>();
            cast.effectColor=new Color(0,0,0,.4f);
            cast.effectDistance=new Vector2(depth*.6f,-depth);
            Fill(panel,0,0,w,2,new Color(1,1,1,.22f));
            Fill(panel,0,h-3,w,3,new Color(0,0,0,.26f));
            Fill(panel,0,0,Mathf.Min(w*.25f,84),4,accent);
            Fill(panel,w-20,h-4,20,4,accent);
        }

        public static RawImage Icon(Transform parent,int id,float x,float y,float size)
        {
            var image=Layer(parent,"Print",x,y,size,size).gameObject.AddComponent<RawImage>();
            image.texture=Resources.Load<Texture2D>("AtlasUI/FieldKit");
            image.raycastTarget=false;
            image.uvRect=new Rect((id%3+.009f)/3,(2-id/3+.009f)/3,.982f/3,.982f/3);
            return image;
        }

        public static RectTransform Bind(RectTransform host,Color baseColor,Color edge)
        {
            var motion=host.gameObject.AddComponent<CardSurface>();
            motion.hit=host;
            motion.button=host.GetComponent<Button>();
            motion.accent=edge;
            var target=host.GetComponent<Image>() ?? host.gameObject.AddComponent<Image>();
            target.color=Color.clear;
            target.raycastTarget=true;
            if(motion.button)
            {
                motion.button.transition=Selectable.Transition.None;
                motion.button.targetGraphic=target;
            }
            float w=host.sizeDelta.x,h=host.sizeDelta.y;
            motion.shadow=Fill(host,2,5,w,h,new Color(0,0,0,.33f));
            Fill(host,0,3,w,h,new Color32(9,14,21,255));
            var top=Fill(host,0,0,w,h,baseColor).rectTransform;
            motion.face=top;
            motion.group=top.gameObject.AddComponent<CanvasGroup>();
            top.anchorMin=top.anchorMax=top.pivot=Vector2.one*.5f;
            top.anchoredPosition=Vector2.zero;
            Fill(top,0,0,w,2,new Color(1,1,1,.27f));
            Fill(top,0,h-2,w,2,new Color(0,0,0,.21f));
            motion.lip=Fill(top,0,0,Mathf.Min(32,w*.25f),3,edge);
            motion.sheen=CardSheen.Add(top);
            return top;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if(button && !button.IsInteractable()) return;
            sheen.transform.SetAsLastSibling();
            over=true;
            idle=false;
            cam=e.enterEventCamera;
            sweep=0;
        }
        public void OnPointerExit(PointerEventData e) { over=false; down=false; }
        public void OnPointerDown(PointerEventData e) { down=button && button.IsInteractable() && e.button==PointerEventData.InputButton.Left; }
        public void OnPointerUp(PointerEventData e) { down=false; }

        void OnDisable()
        {
            over=down=idle=false;
            tilt=Vector2.zero;
            lift=sweep=0;
            if(face) Draw();
        }

        void Update()
        {
            bool available=!button || button.IsInteractable();
            float opacity=available?1:.46f;
            if(group.alpha!=opacity)group.alpha=opacity;
            if(idle && !over) return;
            if(!available) {over=down=false;}
            float dt=Time.unscaledDeltaTime;
            float blend=1-Mathf.Exp(-23*dt);
            Vector2 goal=Vector2.zero;
            if(over && RectTransformUtility.ScreenPointToLocalPointInRectangle(hit,Input.mousePosition,cam,out var p))
            {
                p-=hit.rect.center;
                goal=Vector2.ClampMagnitude(new Vector2(p.x/hit.rect.width,p.y/hit.rect.height)*2,1);
            }
            lift=Mathf.Lerp(lift,down?-.55f:over?1:0,blend);
            tilt=Vector2.Lerp(tilt,goal,blend);
            if(over) sweep=Mathf.Min(1,sweep+dt*2.15f);
            if(!over && Mathf.Abs(lift)<.002f && tilt.sqrMagnitude<.0001f)
            {
                lift=0; tilt=Vector2.zero; idle=true;
            }
            Draw();
        }

        void Draw()
        {
            face.anchoredPosition=Vector2.up*(lift*4);
            face.localRotation=Quaternion.Euler(-tilt.y*5,tilt.x*5,-tilt.x*1.25f);
            face.localScale=Vector3.one*(1+.024f*lift);
            shadow.rectTransform.anchoredPosition=new Vector2(2+lift*2,-5-lift*3);
            lip.rectTransform.sizeDelta=new Vector2(Mathf.Lerp(Mathf.Min(32,hit.sizeDelta.x*.25f),hit.sizeDelta.x,lift),3);
            lip.color=Color.Lerp(accent,Color.white,.32f*lift);
            sheen.Show(sweep,tilt.x,.74f*Mathf.Clamp01(lift));
        }
    }
}