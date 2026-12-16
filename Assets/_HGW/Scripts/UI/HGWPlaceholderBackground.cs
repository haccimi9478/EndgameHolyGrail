using UnityEngine;
using UnityEngine.UI;

namespace HGW.UI
{
    /// <summary>可替换的界面背景层。后续 Blender 场景导入后只需替换 Sprite/Material，不改界面逻辑。</summary>
    [ExecuteAlways]
    public sealed class HGWPlaceholderBackground : MonoBehaviour
    {
        [SerializeField] private Color placeholderColor = new Color(0.035f, 0.025f, 0.08f, 1f);
        [SerializeField] private Sprite sceneBackground;
        [SerializeField] private Image image;

        public Sprite SceneBackground { get => sceneBackground; set { sceneBackground = value; Apply(); } }

        private void Awake() => Apply();
        private void OnValidate() => Apply();

        private void Apply()
        {
            if (image == null) image = GetComponent<Image>();
            if (image == null) return;
            image.color = placeholderColor;
            image.sprite = sceneBackground;
            image.type = sceneBackground == null ? Image.Type.Simple : Image.Type.Simple;
            image.preserveAspect = false;
            image.raycastTarget = false;
        }
    }
}
