using UnityEngine;
using UnityEngine.UI;
using CarHotspot.Data;
using DG.Tweening;

namespace CarHotspot.UI
{
    /// <summary>
    /// 图文弹窗面板实例 —— 非单例，由 InfoPanelManager 通过对象池管理。
    /// 每个面板实例独立显示/隐藏，支持同时显示多个。
    /// 使用 DOTween 实现缩放 + 淡入淡出动画。
    /// </summary>
    public class InfoPanel : MonoBehaviour
    {
        public event System.Action OnHideEvent;

        [Header("UI 引用")]
        [SerializeField] private CanvasGroup panelCanvasGroup;
        [SerializeField] private RectTransform panelBody;
        [SerializeField] private Text titleText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Image contentImage;
    

        [Header("动画参数")]
        [SerializeField] private float animDuration = 0.25f;

        [Tooltip("显示动画的起始缩放")]
        [SerializeField] private float showFromScale = 0.85f;

        [Tooltip("显示动画缓动")]
        [SerializeField] private Ease showEase = Ease.OutBack;

        [Tooltip("隐藏动画缓动")]
        [SerializeField] private Ease hideEase = Ease.InQuad;

        private Sequence currentAnim;
        private Transform bgOverlayImage;

        private void Awake()
        {
            bgOverlayImage = transform.Find("BG_Overlay/Image");
            InitHidden();
        }

        private void OnDestroy()
        {
            KillAnim();
        }

        /// <summary>初始化隐藏状态（对象池创建时调用）</summary>
        public void InitHidden()
        {
            KillAnim();

            if (panelCanvasGroup != null)
            {
                panelCanvasGroup.alpha = 0f;
                panelCanvasGroup.interactable = false;
                panelCanvasGroup.blocksRaycasts = false;
            }
            gameObject.SetActive(false);
        }

        /// <summary>显示面板（如果传入了新数据则刷新，否则使用面板自带或已有的配置）</summary>
        public void Show(InfoPanelData data = null)
        {
            if (data != null)
            {
                // 填充内容
                if (titleText != null)
                    titleText.text = data.title ?? "";

                if (descriptionText != null)
                    descriptionText.text = data.description ?? "";

                if (contentImage != null)
                {
                    if (data.contentImage != null)
                    {
                        contentImage.sprite = data.contentImage;
                        contentImage.gameObject.SetActive(true);
                    }
                    else
                    {
                        contentImage.gameObject.SetActive(false);
                    }
                }
            }

            gameObject.SetActive(true);
            PlayShowAnim();
        }

        /// <summary>隐藏面板（带动画，完成后通知对象池回收）</summary>
        public void Hide()
        {
            OnHideEvent?.Invoke();
            PlayHideAnim();
        }

        /// <summary>立即隐藏面板（无动画，用于切换组时瞬间重置）</summary>
        public void HideImmediate()
        {
            OnHideEvent?.Invoke();
            InitHidden();
        }

        // ── 动画 ──

        private void PlayShowAnim()
        {
            KillAnim();

            // 初始状态
            if (panelBody != null)
                panelBody.localScale = Vector3.one * showFromScale;
            if (bgOverlayImage != null)
                bgOverlayImage.localScale = Vector3.one * showFromScale;

            if (panelCanvasGroup != null)
                panelCanvasGroup.alpha = 0f;

            currentAnim = DOTween.Sequence();

            if (panelBody != null)
                currentAnim.Join(panelBody.DOScale(Vector3.one, animDuration).SetEase(showEase));
            if (bgOverlayImage != null)
                currentAnim.Join(bgOverlayImage.DOScale(Vector3.one, animDuration).SetEase(showEase));

            if (panelCanvasGroup != null)
                currentAnim.Join(panelCanvasGroup.DOFade(1f, animDuration).SetEase(Ease.OutQuad));

            currentAnim.OnComplete(() =>
            {
                if (panelCanvasGroup != null)
                {
                    panelCanvasGroup.interactable = true;
                    panelCanvasGroup.blocksRaycasts = true;
                }
            });
        }

        private void PlayHideAnim()
        {
            KillAnim();

            currentAnim = DOTween.Sequence();

            // 关闭的时候不用做缩放动画
            // if (panelBody != null)
            //     currentAnim.Join(panelBody.DOScale(Vector3.one * showFromScale, animDuration).SetEase(hideEase));

            if (panelCanvasGroup != null)
                currentAnim.Join(panelCanvasGroup.DOFade(0f, animDuration).SetEase(Ease.InQuad));

            currentAnim.OnComplete(() =>
            {
                if (panelCanvasGroup != null)
                {
                    panelCanvasGroup.interactable = false;
                    panelCanvasGroup.blocksRaycasts = false;
                }

                gameObject.SetActive(false);
            });
        }

        private void KillAnim()
        {
            if (currentAnim != null && currentAnim.IsActive())
            {
                currentAnim.Kill();
                currentAnim = null;
            }
        }
    }
}
