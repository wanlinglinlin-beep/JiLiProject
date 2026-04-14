using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using DG.Tweening;

namespace CarHotspot.Core
{
    /// <summary>
    /// DOTween 通用动画组件 —— 替代 SequenceFramePlayer，
    /// 支持缩放、淡入淡出、颜色变换等多种动画效果。
    /// 挂载到 UI 对象上，通过 Inspector 配置动画参数。
    /// </summary>
    public class DOTweenAnimator : MonoBehaviour
    {
        // ── 动画类型枚举 ──

        public enum AnimationType
        {
            Scale,      // 缩放
            Fade,       // 淡入淡出
            Color,      // 颜色变换
            ScaleAndFade, // 缩放 + 淡入淡出组合
            Pulse,      // 脉冲（循环缩放呼吸效果）
            ColorPulse  // 颜色脉冲（循环颜色变换）
        }

        [Header("动画类型")]
        [Tooltip("选择动画类型")]
        [SerializeField] private AnimationType animationType = AnimationType.Scale;

        [Header("通用参数")]
        [Tooltip("动画时长（秒）")]
        [SerializeField] private float duration = 0.5f;

        [Tooltip("是否循环播放")]
        [SerializeField] private bool loop = false;

        [Tooltip("循环类型（仅循环模式有效）")]
        [SerializeField] private LoopType loopType = LoopType.Restart;

        [Tooltip("缓动类型")]
        [SerializeField] private Ease ease = Ease.OutBack;

        [Tooltip("Awake 时自动播放")]
        [SerializeField] private bool playOnAwake = false;

        [Tooltip("动画延迟（秒）")]
        [SerializeField] private float delay = 0f;

        [Header("缩放参数")]
        [Tooltip("动画起始缩放")]
        [SerializeField] private Vector3 scaleFrom = Vector3.zero;

        [Tooltip("动画目标缩放")]
        [SerializeField] private Vector3 scaleTo = Vector3.one;

        [Header("淡入淡出参数")]
        [Tooltip("起始透明度 (0~1)")]
        [SerializeField] private float alphaFrom = 0f;

        [Tooltip("目标透明度 (0~1)")]
        [SerializeField] private float alphaTo = 1f;

        [Header("颜色参数")]
        [Tooltip("起始颜色")]
        [SerializeField] private UnityEngine.Color colorFrom = UnityEngine.Color.white;

        [Tooltip("目标颜色")]
        [SerializeField] private UnityEngine.Color colorTo = UnityEngine.Color.white;

        [Header("脉冲参数")]
        [Tooltip("脉冲强度（叠加到当前缩放）")]
        [SerializeField] private float pulseScale = 1.15f;

        [Tooltip("脉冲周期（秒）")]
        [SerializeField] private float pulseDuration = 0.8f;

        [Header("事件")]
        [Tooltip("动画播放完成时触发（循环模式下不触发）")]
        public UnityEvent OnComplete;

        // ── 运行时引用 ──
        private CanvasGroup canvasGroup;
        private Graphic targetGraphic;  // Image / RawImage / Text 等
        private RectTransform rectTrans;
        private Sequence currentSequence;
        private Tweener currentTween;

        /// <summary>当前是否正在播放</summary>
        public bool IsPlaying { get; private set; }

        private void Awake()
        {
            rectTrans = GetComponent<RectTransform>();
            canvasGroup = GetComponent<CanvasGroup>();
            targetGraphic = GetComponent<Graphic>();

            if (playOnAwake)
            {
                Play();
            }
        }

        private void OnDestroy()
        {
            Kill();
        }

        // ── 公共方法 ──

        /// <summary>开始播放动画</summary>
        public void Play()
        {
            Kill();
            IsPlaying = true;
            gameObject.SetActive(true);

            switch (animationType)
            {
                case AnimationType.Scale:
                    PlayScale();
                    break;
                case AnimationType.Fade:
                    PlayFade();
                    break;
                case AnimationType.Color:
                    PlayColor();
                    break;
                case AnimationType.ScaleAndFade:
                    PlayScaleAndFade();
                    break;
                case AnimationType.Pulse:
                    PlayPulse();
                    break;
                case AnimationType.ColorPulse:
                    PlayColorPulse();
                    break;
            }
        }

        /// <summary>反向播放动画（如缩放从大到小、淡出等）</summary>
        public void PlayReverse()
        {
            Kill();
            IsPlaying = true;

            switch (animationType)
            {
                case AnimationType.Scale:
                    PlayScaleReverse();
                    break;
                case AnimationType.Fade:
                    PlayFadeReverse();
                    break;
                case AnimationType.Color:
                    PlayColorReverse();
                    break;
                case AnimationType.ScaleAndFade:
                    PlayScaleAndFadeReverse();
                    break;
                default:
                    // Pulse / ColorPulse 没有反向概念，直接停止
                    Stop();
                    break;
            }
        }

        /// <summary>停止动画并重置状态</summary>
        public void Stop()
        {
            Kill();
            IsPlaying = false;

            // 重置到初始状态
            if (rectTrans != null)
                rectTrans.localScale = scaleFrom;

            if (canvasGroup != null)
                canvasGroup.alpha = alphaFrom;

            if (targetGraphic != null)
                targetGraphic.color = colorFrom;
        }

        /// <summary>暂停动画</summary>
        public void Pause()
        {
            currentSequence?.Pause();
            currentTween?.Pause();
            IsPlaying = false;
        }

        /// <summary>恢复动画</summary>
        public void Resume()
        {
            currentSequence?.Play();
            currentTween?.Play();
            IsPlaying = true;
        }

        /// <summary>立即跳到目标状态（无动画）</summary>
        public void SetToTarget()
        {
            Kill();
            IsPlaying = false;

            if (rectTrans != null)
                rectTrans.localScale = scaleTo;

            if (canvasGroup != null)
                canvasGroup.alpha = alphaTo;

            if (targetGraphic != null)
                targetGraphic.color = colorTo;
        }

        /// <summary>立即跳到初始状态（无动画）</summary>
        public void SetToOrigin()
        {
            Kill();
            IsPlaying = false;

            if (rectTrans != null)
                rectTrans.localScale = scaleFrom;

            if (canvasGroup != null)
                canvasGroup.alpha = alphaFrom;

            if (targetGraphic != null)
                targetGraphic.color = colorFrom;
        }

        // ── 动画实现 ──

        private void PlayScale()
        {
            rectTrans.localScale = scaleFrom;
            currentTween = rectTrans
                .DOScale(scaleTo, duration)
                .SetDelay(delay)
                .SetEase(ease)
                .SetLoops(loop ? -1 : 0, loopType)
                .OnComplete(OnAnimComplete);
        }

        private void PlayScaleReverse()
        {
            rectTrans.localScale = scaleTo;
            currentTween = rectTrans
                .DOScale(scaleFrom, duration)
                .SetDelay(delay)
                .SetEase(ease)
                .OnComplete(OnAnimComplete);
        }

        private void PlayFade()
        {
            EnsureCanvasGroup();
            canvasGroup.alpha = alphaFrom;
            currentTween = canvasGroup
                .DOFade(alphaTo, duration)
                .SetDelay(delay)
                .SetEase(ease)
                .SetLoops(loop ? -1 : 0, loopType)
                .OnComplete(OnAnimComplete);
        }

        private void PlayFadeReverse()
        {
            EnsureCanvasGroup();
            canvasGroup.alpha = alphaTo;
            currentTween = canvasGroup
                .DOFade(alphaFrom, duration)
                .SetDelay(delay)
                .SetEase(ease)
                .OnComplete(OnAnimComplete);
        }

        private void PlayColor()
        {
            if (targetGraphic == null)
            {
                Debug.LogWarning($"[DOTweenAnimator] {gameObject.name}: 未找到 Graphic 组件，无法播放颜色动画。");
                return;
            }

            targetGraphic.color = colorFrom;
            currentTween = targetGraphic
                .DOColor(colorTo, duration)
                .SetDelay(delay)
                .SetEase(ease)
                .SetLoops(loop ? -1 : 0, loopType)
                .OnComplete(OnAnimComplete);
        }

        private void PlayColorReverse()
        {
            if (targetGraphic == null) return;

            targetGraphic.color = colorTo;
            currentTween = targetGraphic
                .DOColor(colorFrom, duration)
                .SetDelay(delay)
                .SetEase(ease)
                .OnComplete(OnAnimComplete);
        }

        private void PlayScaleAndFade()
        {
            EnsureCanvasGroup();
            rectTrans.localScale = scaleFrom;
            canvasGroup.alpha = alphaFrom;

            currentSequence = DOTween.Sequence()
                .SetDelay(delay)
                .Join(rectTrans.DOScale(scaleTo, duration).SetEase(ease))
                .Join(canvasGroup.DOFade(alphaTo, duration).SetEase(ease))
                .SetLoops(loop ? -1 : 0, loopType)
                .OnComplete(OnAnimComplete);
        }

        private void PlayScaleAndFadeReverse()
        {
            EnsureCanvasGroup();
            rectTrans.localScale = scaleTo;
            canvasGroup.alpha = alphaTo;

            currentSequence = DOTween.Sequence()
                .SetDelay(delay)
                .Join(rectTrans.DOScale(scaleFrom, duration).SetEase(ease))
                .Join(canvasGroup.DOFade(alphaFrom, duration).SetEase(ease))
                .OnComplete(OnAnimComplete);
        }

        private void PlayPulse()
        {
            rectTrans.localScale = Vector3.one;
            currentTween = rectTrans
                .DOScale(Vector3.one * pulseScale, pulseDuration * 0.5f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        }

        private void PlayColorPulse()
        {
            if (targetGraphic == null)
            {
                Debug.LogWarning($"[DOTweenAnimator] {gameObject.name}: 未找到 Graphic 组件，无法播放颜色脉冲。");
                return;
            }

            targetGraphic.color = colorFrom;
            currentTween = targetGraphic
                .DOColor(colorTo, pulseDuration * 0.5f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        }

        // ── 工具方法 ──

        private void EnsureCanvasGroup()
        {
            if (canvasGroup == null)
            {
                canvasGroup = gameObject.GetComponent<CanvasGroup>();
                if (canvasGroup == null)
                    canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
        }

        private void Kill()
        {
            if (currentSequence != null && currentSequence.IsActive())
            {
                currentSequence.Kill();
                currentSequence = null;
            }

            if (currentTween != null && currentTween.IsActive())
            {
                currentTween.Kill();
                currentTween = null;
            }
        }

        private void OnAnimComplete()
        {
            IsPlaying = false;
            OnComplete?.Invoke();
        }
    }
}
