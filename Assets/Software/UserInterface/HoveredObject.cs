using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class HoveredObject : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public bool IsHovered { get; set; }

    public Action OnStartHover { get; set; }
    public Action OnEndHover { get; set; }

    public void OnPointerEnter(PointerEventData eventData)
    {
        IsHovered = true;
        OnStartHover?.Invoke();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        IsHovered = false;
        OnEndHover?.Invoke();
    }
}