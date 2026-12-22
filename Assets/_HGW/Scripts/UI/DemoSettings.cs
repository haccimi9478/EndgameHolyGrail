using System;
using UnityEngine;

namespace HGW.ChallengeUI
{
    [Serializable]
    internal sealed class DemoSettings
    {
        const string Key = "HGW.Demo.Settings.1";
        internal static DemoSettings Current { get; private set; } = new();
        internal static readonly int[] Widths = { 0, 1280, 1600, 1920, 2560, 3840 };
        internal static readonly int[] Caps = { 30, 60, 120, 0 };
        public int window, resolution, quality=2, frameRate=1, music=4, sound=6, sensitivity=2, speed;
        internal float CameraScale => .5f + sensitivity * .25f;
        internal float ActionScale => 1f + speed * .5f;
        internal DemoSettings Copy() => (DemoSettings)MemberwiseClone();

        internal static void Load()
        {
            if (PlayerPrefs.HasKey(Key))
            {
                try { Current = JsonUtility.FromJson<DemoSettings>(PlayerPrefs.GetString(Key)) ?? new(); }
                catch(ArgumentException) { Current = new(); }
            }
            else Current = new();
            Current.Clamp();
            Current.Apply(false);
        }

        internal void Clamp()
        {
            window=Mathf.Clamp(window,0,1);
            resolution=Mathf.Clamp(resolution,0,Widths.Length-1);
            quality=Mathf.Clamp(quality,0,2);
            frameRate=Mathf.Clamp(frameRate,0,Caps.Length-1);
            music=Mathf.Clamp(music,0,10);
            sound=Mathf.Clamp(sound,0,10);
            sensitivity=Mathf.Clamp(sensitivity,0,4);
            speed=Mathf.Clamp(speed,0,2);
        }

        internal void Save()
        {
            Clamp();
            bool resize = window!=Current.window || resolution!=Current.resolution ||
                (Screen.fullScreen != (window==0));
            Current=Copy();
            PlayerPrefs.SetString(Key,JsonUtility.ToJson(this));
            PlayerPrefs.Save();
            Apply(resize);
        }

        void Apply(bool resize)
        {
            QualitySettings.SetQualityLevel(new[]{3,4,5}[quality],true);
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=Caps[frameRate]==0 ? -1 : Caps[frameRate];
#if !UNITY_EDITOR
            // Unity persists its own window placement. Avoid resetting a window on scene changes.
            if (resize)
            {
                int w=Display.main.systemWidth, h=Display.main.systemHeight;
                float scale=resolution==0 ? 1f : Mathf.Min(1, Widths[resolution]/(float)w,
                    Widths[resolution]*9f/(16*h));
                if(window==1) scale=Mathf.Min(scale,.9f);
                Screen.SetResolution(Mathf.RoundToInt(w*scale),Mathf.RoundToInt(h*scale),
                    window==1 ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
            }
#endif
        }
    }
}
