using HGW.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HGW.UI
{
    public sealed class EventSlotDropView : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        private GameBoardDemo presenter;
        private Image image;
        private Color normalColor;
        private Color validColor;
        private bool occupied;

        public void Initialize(GameBoardDemo owner, Image targetImage, EventSlotDefinition slotDefinition, Color idleColor, Color acceptedColor)
        {
            presenter = owner;
            image = targetImage;
            normalColor = idleColor;
            validColor = acceptedColor;
        }

        public void OnDrop(PointerEventData eventData)
        {
            var card = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<CardDragView>() : null;
            if (card != null) presenter.TryPlaceCard(card);
            image.color = occupied ? validColor : normalColor;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            var card = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<CardDragView>() : null;
            if (card != null)
                image.color = presenter.CanAccept(card) ? validColor : new Color(0.55f, 0.18f, 0.18f, 1f);
        }

        public void OnPointerExit(PointerEventData eventData) => image.color = occupied ? validColor : normalColor;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (occupied) presenter.ReturnCardToHand();
        }

        public void SetOccupied(bool value)
        {
            occupied = value;
            image.color = value ? validColor : normalColor;
        }

        public void SetResolved() => image.color = new Color(0.20f, 0.46f, 0.29f, 1f);

        public void ResetVisual()
        {
            occupied = false;
            image.color = normalColor;
        }
    }
}
