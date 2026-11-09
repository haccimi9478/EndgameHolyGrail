using HGW.Cards;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HGW.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class CardDragView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private GameBoardDemo presenter;
        private RectTransform homeParent;
        private RectTransform rectTransform;
        private Canvas rootCanvas;
        private CanvasGroup canvasGroup;
        private bool interactable = true;
        private Vector2 homeSize;
        private Vector2 homeAnchoredPosition;
        private Vector2 homeAnchorMin;
        private Vector2 homeAnchorMax;


        public RuntimeCard RuntimeCard { get; private set; }
        public bool IsInSlot { get; private set; }

        public void Initialize(GameBoardDemo owner, RectTransform home, RuntimeCard runtimeCard)
        {
            presenter = owner;
            homeParent = home;
            RuntimeCard = runtimeCard;
            rectTransform = transform as RectTransform;
            homeSize = rectTransform.sizeDelta;
            homeAnchoredPosition = rectTransform.anchoredPosition;
            homeAnchorMin = rectTransform.anchorMin;
            homeAnchorMax = rectTransform.anchorMax;

            rootCanvas = GetComponentInParent<Canvas>();
            canvasGroup = GetComponent<CanvasGroup>();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!interactable || presenter.InteractionLocked) return;
            presenter.BeginCardDrag(this);
            transform.SetParent(rootCanvas.transform, true);
            transform.SetAsLastSibling();
            canvasGroup.blocksRaycasts = false;
            canvasGroup.alpha = 0.88f;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!interactable || canvasGroup.blocksRaycasts) return;
            rectTransform.anchoredPosition += eventData.delta / rootCanvas.scaleFactor;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!interactable) return;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.alpha = 1f;
            if (!IsInSlot) ReturnHome();
        }

public void PlaceInto(RectTransform slot)
        {
            IsInSlot = true;
            transform.SetParent(slot, false);
            rectTransform.anchorMin = rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = new Vector2(0, -18);
            rectTransform.sizeDelta = new Vector2(420, 96);
        }

        public void MarkRemovedFromSlot() => IsInSlot = false;

public void ReturnHome()
        {
            IsInSlot = false;
            transform.SetParent(homeParent, false);
            rectTransform.anchorMin = homeAnchorMin;
            rectTransform.anchorMax = homeAnchorMax;
            rectTransform.anchoredPosition = homeAnchoredPosition;
            rectTransform.sizeDelta = homeSize;
            UnityEngine.UI.LayoutRebuilder.MarkLayoutForRebuild(homeParent);
        }

        public void SetInteractable(bool value)
        {
            interactable = value;
            canvasGroup.blocksRaycasts = value;
            canvasGroup.alpha = value ? 1f : 0.72f;
        }
    }
}
