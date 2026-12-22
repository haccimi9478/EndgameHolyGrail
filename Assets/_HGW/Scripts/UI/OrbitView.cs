using UnityEngine;
using UnityEngine.EventSystems;

namespace HGW.ChallengeUI
{
    // Both scenes use the same drag direction and shortcuts. LMB is reserved for play.
    internal sealed class OrbitView
    {
        readonly float homePitch, minPitch;
        Vector3 previous;
        bool dragging;
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public bool Dragging => dragging;
        public Quaternion Rotation => Quaternion.Euler(Input.GetKey(KeyCode.LeftShift) ? 87 : Pitch,Yaw,0);

        public OrbitView(float home,float min)
        {
            Pitch = homePitch = home;
            minPitch = min;
        }

        public void Reset()
        {
            Pitch = homePitch;
            Yaw = 0;
            dragging = false;
        }

        public void Read(bool wheel)
        {
            bool over = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (Input.GetMouseButtonDown(1))
            {
                dragging = !over;
                previous = Input.mousePosition;
            }
            dragging &= Input.GetMouseButton(1) && Application.isFocused;
            if (dragging)
            {
                Vector3 delta = (Input.mousePosition-previous)*DemoSettings.Current.CameraScale/Mathf.Max(1,Screen.height);
                previous = Input.mousePosition;
                Yaw += delta.x*200;
                Pitch -= delta.y*95;
            }
            if (wheel && !over) Pitch += Input.mouseScrollDelta.y*4;
            float turn = (Input.GetKey(KeyCode.E)?1:0) - (Input.GetKey(KeyCode.Q)?1:0);
            if (wheel) Yaw += turn*85*Time.unscaledDeltaTime;
            Pitch = Mathf.Clamp(Pitch,minPitch,85);
            Yaw = Mathf.Repeat(Yaw,360);
            if (Input.GetKeyDown(KeyCode.R)) Reset();
        }
    }
}
