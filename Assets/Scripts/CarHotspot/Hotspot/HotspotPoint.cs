using UnityEngine;
using UnityEngine.EventSystems;
using CarHotspot.Core;
using CarHotspot.Data;
using CarHotspot.UI;

namespace CarHotspot.Hotspot
{
    /// <summary>
    /// 单个提示点 UI 组件。
    /// 管理自身的 DOTween 动画状态（待机 / 点击）、WebM 特效视频播放、以及图文面板弹出。
    /// InfoPanel 作为本物体的子物体，由本组件直接控制显示/隐藏。
    /// </summary>
    public class HotspotPoint : MonoBehaviour, IPointerClickHandler
    {
        [Header("标识")]
        [Tooltip("唯一 ID，用于保存和还原位置")]
        [SerializeField] private string hotspotId;

        [Header("DOTween 动画")]
        [Tooltip("待机动画（如脉冲呼吸、颜色变换等）")]
        [SerializeField] private GameObject idleAnimator;

        [Header("点击效果")]
        [Tooltip("点击后切换的 Sprite (可选)")]
        [SerializeField] private Sprite clickedSprite;

        [Tooltip("点击后的颜色")]
        [SerializeField] private Color clickedColor = Color.gray;

        private UnityEngine.UI.Image targetImage;
        private Sprite originalSprite;
        private Color originalColor;

        [Header("视频播放器")]
        [Tooltip("点击特效 WebM 视频播放器（可选）")]
        [SerializeField] private WebmVideoPlayer videoPlayer;

        [Header("图文面板")]
        [Tooltip("挂载在本物体子物体上的图文面板（直接引用）")]
        [SerializeField] private InfoPanel infoPanel;

        // ── InfoPanel 层级与缩放记录 ──
        private Transform originalInfoPanelParent;
        private int originalInfoPanelSiblingIndex;
        private Vector3 originalInfoPanelScale;
        private bool isInfoPanelMoved = false;

        // ── 状态 ──
        private enum HotspotState { Idle, Clicked }
        private HotspotState currentState = HotspotState.Idle;

        /// <summary>唯一标识</summary>
        public string HotspotId => hotspotId;

        /// <summary>RectTransform 引用（方便编辑模式使用）</summary>
        public RectTransform RectTrans { get; private set; }

        private void Awake()
        {
            RectTrans = GetComponent<RectTransform>();

            if (idleAnimator != null)
            {
                targetImage = idleAnimator.GetComponent<UnityEngine.UI.Image>();
                if (targetImage != null)
                {
                    originalSprite = targetImage.sprite;
                    originalColor = targetImage.color;
                }
            }

            if (infoPanel != null)
            {
                infoPanel.OnHideEvent += RestoreInfoPanelPosition;
            }


            originalInfoPanelParent = transform.parent;
        }

        private void OnDestroy()
        {
            if (infoPanel != null)
            {
                infoPanel.OnHideEvent -= RestoreInfoPanelPosition;
                
                // 如果当前物体被销毁且 infoPanel 还在外面，则一并销毁，避免产生游离节点
                if (isInfoPanelMoved && infoPanel.transform.parent != transform)
                {
                    Destroy(infoPanel.gameObject);
                }
            }
        }

        private void OnEnable()
        {
            EnterIdleState();
        }

        private void OnDisable()
        {
            // 当物体被隐藏/禁用时，立刻恢复到待机状态（无动画），
            // 从而将被移出去的 InfoPanel 放回原层级并隐藏。
            if (currentState != HotspotState.Idle)
            {
                ResetToIdle();
            }
        }

        /// <summary>
        /// 由 UGUI EventSystem 触发的点击事件。
        /// </summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            // 编辑模式下不响应点击（由 HotspotDragger 处理拖拽）
            if (EditModeManager.Instance != null && EditModeManager.Instance.IsEditing)
                return;

            if (currentState == HotspotState.Clicked)
                return;

            EnterClickedState();
        }

        // ── 状态切换 ──

        private void RestoreInfoPanelPosition()
        {
            if (infoPanel != null && isInfoPanelMoved)
            {
                // 如果当前物体正处于被禁用状态，跳过本次 SetParent，避免触发 Unity 报错。
                // 这会在下次 OnEnable 时安全还原。
                if (!gameObject.activeInHierarchy)
                    return;

                infoPanel.transform.SetParent(originalInfoPanelParent, true);
                infoPanel.transform.SetSiblingIndex(originalInfoPanelSiblingIndex);
                infoPanel.transform.localScale = originalInfoPanelScale;
                isInfoPanelMoved = false;
            }
        }

        private void EnterIdleState()
        {
            currentState = HotspotState.Idle;
            RestoreInfoPanelPosition();

            // 保证继续播放待机动画并还原样式
            if (idleAnimator != null)
            {
                if (targetImage != null)
                {
                    if (originalSprite != null) targetImage.sprite = originalSprite;
                    targetImage.color = originalColor;
                }
                
                idleAnimator.SetActive(true);
            }

            // 隐藏图文面板
            if (infoPanel != null)
                infoPanel.Hide();

            // 隐藏视频
            if (videoPlayer != null)
            {
                videoPlayer.Stop();
                videoPlayer.gameObject.SetActive(false);
            }
        }

        private void EnterClickedState()
        {
            currentState = HotspotState.Clicked;

            // 将自身移到父节点的最后，使其在 UGUI 中渲染在最前面
            transform.SetAsLastSibling();

            // 仅设置点击效果，保持原待机动画（如呼吸缩放）继续播放
            if (idleAnimator != null)
            {
                if (targetImage != null)
                {
                    if (clickedSprite != null) targetImage.sprite = clickedSprite;
                    targetImage.color = clickedColor;
                }
            }

            // 播放 WebM 特效视频
            if (videoPlayer != null)
            {
                videoPlayer.gameObject.SetActive(true);
                videoPlayer.Play();
            }

            // 显示图文面板
            if (infoPanel != null)
            {
                if (!isInfoPanelMoved)
                {
                   
                    originalInfoPanelSiblingIndex = infoPanel.transform.GetSiblingIndex();
                    originalInfoPanelScale = infoPanel.transform.localScale;
                }

                Transform targetParent = transform.parent != null && transform.parent.parent != null 
                    ? transform.parent.parent 
                    : (transform.parent != null ? transform.parent : transform);
                infoPanel.transform.SetParent(targetParent, true);
                infoPanel.transform.SetAsLastSibling();
                isInfoPanelMoved = true;

                infoPanel.Show();
            }
        }

        /// <summary>
        /// 提供给外部系统（如待机模式）调用的模拟点击接口
        /// </summary>
        public void SimulateClick()
        {
            if (currentState == HotspotState.Clicked) return;
            EnterClickedState();
        }

        /// <summary>
        /// 提供给外部系统调用的恢复接口
        /// </summary>
        public void RestoreIdleState()
        {
            if (currentState == HotspotState.Idle) return;
            EnterIdleState();
        }

        /// <summary>
        /// 立即重置为待机状态（无动画），用于切换组时瞬间清除残留状态
        /// </summary>
        public void ResetToIdle()
        {
            currentState = HotspotState.Idle;
            RestoreInfoPanelPosition();

            if (idleAnimator != null)
            {
                if (targetImage != null)
                {
                    if (originalSprite != null) targetImage.sprite = originalSprite;
                    targetImage.color = originalColor;
                }
                idleAnimator.SetActive(true);
            }

            // 立即隐藏图文面板（无动画）
            if (infoPanel != null)
                infoPanel.HideImmediate();

            // 隐藏视频
            if (videoPlayer != null)
            {
                videoPlayer.Stop();
                videoPlayer.gameObject.SetActive(false);
            }
        }

#if UNITY_EDITOR
        /// <summary>编辑器中自动生成 ID</summary>
        private void OnValidate()
        {
            if (string.IsNullOrEmpty(hotspotId))
            {
                hotspotId = System.Guid.NewGuid().ToString("N").Substring(0, 8);
            }
        }
#endif
    }
}
