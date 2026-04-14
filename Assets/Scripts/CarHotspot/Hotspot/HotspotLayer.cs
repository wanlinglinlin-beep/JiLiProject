using UnityEngine;
using DG.Tweening;

namespace CarHotspot.Hotspot
{
    /// <summary>
    /// 图层容器 —— 包含一组 HotspotPoint，控制整组显隐。
    /// 通过 DOTween + CanvasGroup.alpha 实现淡入淡出效果。
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class HotspotLayer : MonoBehaviour
    {
        private CanvasGroup canvasGroup;
        private HotspotPoint[] hotspots;
        private Tweener fadeTween;

        [Header("淡入淡出")]
        [Tooltip("显隐过渡时间（秒）")]
        [SerializeField] private float fadeDuration = 0.3f;

        [Tooltip("淡入缓动类型")]
        [SerializeField] private Ease fadeInEase = Ease.OutQuad;

        [Tooltip("淡出缓动类型")]
        [SerializeField] private Ease fadeOutEase = Ease.InQuad;

        /// <summary>当前图层是否可见</summary>
        public bool IsVisible { get; private set; }

        /// <summary>该图层包含的所有提示点</summary>
        public HotspotPoint[] Hotspots => hotspots;

        private void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            hotspots = GetComponentsInChildren<HotspotPoint>(true);
        }

        private void OnDestroy()
        {
            KillTween();
        }

        /// <summary>显示此图层（带淡入）</summary>
        public void Show()
        {
            IsVisible = true;
            gameObject.SetActive(true);
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;

            KillTween();
            fadeTween = canvasGroup
                .DOFade(1f, fadeDuration)
                .SetEase(fadeInEase);
        }

        /// <summary>隐藏此图层（带淡出）</summary>
        public void Hide()
        {
            IsVisible = false;

            KillTween();
            fadeTween = canvasGroup
                .DOFade(0f, fadeDuration)
                .SetEase(fadeOutEase)
                .OnComplete(() =>
                {
                    canvasGroup.interactable = false;
                    canvasGroup.blocksRaycasts = false;
                    gameObject.SetActive(false);
                });
        }

        /// <summary>立即显示（不带动画）</summary>
        public void ShowImmediate()
        {
            KillTween();
            IsVisible = true;
            gameObject.SetActive(true);
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        /// <summary>立即隐藏（不带动画）</summary>
        public void HideImmediate()
        {
            KillTween();
            IsVisible = false;
            if(canvasGroup==null) canvasGroup =GetComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            gameObject.SetActive(false);
        }

        // ── 批量子热点操作 ──

        /// <summary>立即重置所有子热点到 Idle 状态（无动画）</summary>
        public void ResetAllToIdle()
        {
            if (hotspots == null) return;
            foreach (var hp in hotspots)
            {
                if (hp != null) hp.ResetToIdle();
            }
        }

        /// <summary>隐藏所有子热点的 GameObject</summary>
        public void HideAllHotspotPoints()
        {
            if (hotspots == null) return;
            foreach (var hp in hotspots)
            {
                if (hp != null) hp.gameObject.SetActive(false);
            }
        }

        /// <summary>显示所有子热点的 GameObject</summary>
        public void ShowAllHotspotPoints()
        {
            if (hotspots == null) return;
            foreach (var hp in hotspots)
            {
                if (hp != null) hp.gameObject.SetActive(true);
            }
        }

        private void KillTween()
        {
            if (fadeTween != null && fadeTween.IsActive())
            {
                fadeTween.Kill();
                fadeTween = null;
            }
        }
    }
}
