using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace HGW.ChallengeUI
{
    // Keep the 3D preview independent of map movement and zoom.
    public sealed class BackpackPreview : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        RenderTexture texture;
        GameObject model;
        Camera cam;
        Light fill;
        bool highlighted;

        public void Setup(RawImage image)
        {
            var prefab = Resources.Load<GameObject>("IslandPieces/Backpack");
            if (!prefab) { image.enabled = false; return; }

            texture = new RenderTexture(320,320,24,RenderTextureFormat.ARGB32)
                { antiAliasing = 4, name = "Backpack Portrait" };
            image.texture = texture;
            BuildStudio(prefab);
            Draw(false);
        }

        void BuildStudio(GameObject prefab)
        {
            var studio = new GameObject("Backpack Studio");
            studio.transform.position = new Vector3(150,0,0);
            model = Instantiate(prefab,studio.transform.position,Quaternion.identity);
            model.transform.localRotation = Quaternion.Euler(0,158,0);
            var parts = model.GetComponentsInChildren<Renderer>();
            var bounds = parts[0].bounds;
            foreach (var part in parts) bounds.Encapsulate(part.bounds);
            cam = studio.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Max(bounds.size.x,bounds.size.y)*.54f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.clear;
            cam.allowHDR = false;
            cam.farClipPlane = 10;
            cam.transform.rotation = Quaternion.Euler(14,0,0);
            cam.transform.position = bounds.center - cam.transform.forward*5;
            cam.targetTexture = texture;
            fill = studio.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 7;
            fill.intensity = 3.8f;
            fill.enabled = false;
            model.SetActive(false);
        }

        // Render only when the pose changes, or after a lost GPU surface.
        void Draw(bool hover)
        {
            if (!model) return;
            highlighted = hover;
            model.transform.localRotation = Quaternion.Euler(0,hover ? 176 : 158,0);
            model.SetActive(true);
            fill.enabled = true;
            cam.Render();
            fill.enabled = false;
            model.SetActive(false);
        }

        void Update()
        {
            if (texture && !texture.IsCreated()) Draw(highlighted);
        }

        void OnEnable()
        {
            if (highlighted) Draw(false);
        }

        public void OnPointerEnter(PointerEventData data) => Draw(true);
        public void OnPointerExit(PointerEventData data) => Draw(false);

        void OnDestroy()
        {
            if (!texture) return;
            if (model) Destroy(model);
            if (cam) Destroy(cam.gameObject);
            texture.Release();
            Destroy(texture);
        }
    }
}
