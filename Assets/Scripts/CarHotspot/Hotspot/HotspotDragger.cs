using UnityEngine;
using UnityEngine.EventSystems;

namespace CarHotspot.Hotspot
{
    /// <summary>
    /// 拖拽行为组件 —— 编辑模式下允许拖拽提示点改变位置。
    /// 仅在 EditModeManager.IsEditing == true 时生效。
    /// </summary>
    [RequireComponent(typeof(HotspotPoint))]
    public class HotspotDragger : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform rectTransform;
        private Canvas parentCanvas;
        private bool isDragging;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
        }

        private void Start()
        {
            // 向上查找 Canvas
            parentCanvas = GetComponentInParent<Canvas>();

            if (parentCanvas == null)
            {
                Debug.LogWarning($"[HotspotDragger] {gameObject.name}: 未找到父级 Canvas。");
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!IsEditMode()) return;

            isDragging = true;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isDragging || !IsEditMode()) return;

            // 将屏幕坐标转换为 Canvas 内的本地坐标
            if (parentCanvas != null)
            {
                Vector2 localPoint;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    rectTransform.parent as RectTransform,
                    eventData.position,
                    parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : parentCanvas.worldCamera,
                    out localPoint
                );

                rectTransform.anchoredPosition = localPoint;
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!isDragging) return;

            isDragging = false;

            // 通知数据脏标记
            if (Data.EditModeManager.Instance != null)
            {
                Data.EditModeManager.Instance.MarkDirty();
            }
        }

        private bool IsEditMode()
        {
            return Data.EditModeManager.Instance != null && Data.EditModeManager.Instance.IsEditing;
        }
    }
}
