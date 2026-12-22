using System.Collections.Generic;
using UnityEngine;

namespace HGW.ChallengeUI
{
    // A single timer for the whole view. Switching pieces, hands or turns must not restart it.
    public sealed class GuideVisibility
    {
        const float ReadTime=5f, FadeTime=.55f;
        readonly List<CanvasGroup> parts=new List<CanvasGroup>();
        float remaining, opacity;

        public void Track(Transform visual)
        {
            var group=visual.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts=false;
            group.alpha=Mathf.SmoothStep(0,1,opacity);
            parts.Add(group);
        }

        public void Show()
        {
            remaining=ReadTime;
            Apply(1);
        }

        public void Tick() => Advance(Time.unscaledDeltaTime,
            Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt));

        public void Advance(float seconds,bool held)
        {
            float fadeSeconds=Mathf.Max(0,seconds-remaining);
            remaining=Mathf.Max(0,remaining-seconds);
            if(held) Apply(Mathf.MoveTowards(opacity,1,seconds/.12f));
            else if(fadeSeconds>0) Apply(Mathf.MoveTowards(opacity,0,fadeSeconds/FadeTime));
        }

        void Apply(float value)
        {
            if(value==opacity) return;
            opacity=value;
            float alpha=Mathf.SmoothStep(0,1,value);
            foreach(var part in parts) part.alpha=alpha;
        }
    }
}
