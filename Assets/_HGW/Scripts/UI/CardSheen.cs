using UnityEngine;
using UnityEngine.UI;

namespace HGW.ChallengeUI
{
    // A single clipped mesh for both the travelling reflection and the pointer light.
    public sealed class CardSheen : MaskableGraphic
    {
        float progress, horizontal, strength;
        public static CardSheen Add(Transform parent)
        {
            var band=CardSurface.Layer(parent,"Reflection",0,0,0,0);
            band.anchorMin=Vector2.zero;
            band.anchorMax=Vector2.one;
            band.offsetMin=band.offsetMax=Vector2.zero;
            var s=band.gameObject.AddComponent<CardSheen>();
            s.raycastTarget=false;
            return s;
        }

        public void Show(float t,float x,float alpha)
        {
            if(Mathf.Abs(progress-t)+Mathf.Abs(horizontal-x)+Mathf.Abs(strength-alpha)<.001f) return;
            progress=t; horizontal=x; strength=alpha;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if(strength<.001f) return;
            var r=rectTransform.rect;
            const int divisions=30;
            for(int i=0;i<=divisions;i++)
            {
                float x=(float)i/divisions;
                for(int j=0;j<2;j++)
                {
                    float band=Mathf.Max(0,1-6*Mathf.Abs(x-.22f*j-(progress*1.64f-.44f)));
                    float glow=Mathf.Max(0,1-1.8f*Mathf.Abs(x-.5f-.5f*horizontal));
                    var tint=new Color(1,1,1,strength*(band*.24f+glow*.11f));
                    vh.AddVert(new Vector3(r.x+x*r.width,r.y+j*r.height),tint,Vector2.zero);
                }
                if(i==0)continue;
                int k=i*2;
                vh.AddTriangle(k-2,k-1,k);
                vh.AddTriangle(k,k-1,k+1);
            }
        }
    }
}