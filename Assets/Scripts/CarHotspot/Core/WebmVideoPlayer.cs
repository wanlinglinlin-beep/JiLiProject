using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.Video;

namespace CarHotspot.Core
{
    /// <summary>
    /// WebM 视频播放器 —— 用于点击提示点后播放透明特效视频。
    /// 通过 VideoPlayer → RenderTexture → RawImage 实现 UI 上的视频播放。
    /// WebM VP8/VP9 with alpha 可支持透明通道。
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class WebmVideoPlayer : MonoBehaviour
    {
        [Header("视频设置")]
        [Tooltip("视频文件名（相对 StreamingAssets/Videos/ 目录）")]
        [SerializeField] private string videoFileName;

        [Tooltip("是否循环播放")]
        [SerializeField] private bool loop = false;

        [Header("RenderTexture 参数")]
        [Tooltip("RenderTexture 宽度，0 = 自动匹配 RawImage")]
        [SerializeField] private int rtWidth = 0;

        [Tooltip("RenderTexture 高度，0 = 自动匹配 RawImage")]
        [SerializeField] private int rtHeight = 0;

        [Header("事件")]
        [Tooltip("视频播放完毕时触发（循环模式下不触发）")]
        public UnityEvent OnVideoFinished;

        // ── 运行时引用 ──
        private RawImage targetRawImage;
        private VideoPlayer videoPlayer;
        private RenderTexture renderTexture;

        /// <summary>当前是否正在播放</summary>
        public bool IsPlaying => videoPlayer != null && videoPlayer.isPlaying;

        private void Awake()
        {
            targetRawImage = GetComponent<RawImage>();
            SetupVideoPlayer();
        }

        private void OnDestroy()
        {
            ReleaseRenderTexture();

            if (videoPlayer != null)
            {
                videoPlayer.loopPointReached -= OnLoopPointReached;
            }
        }

        /// <summary>
        /// 播放视频。
        /// </summary>
        /// <param name="overrideFileName">可选，覆盖默认视频文件名</param>
        public void Play(string overrideFileName = null)
        {
            string fileName = !string.IsNullOrEmpty(overrideFileName) ? overrideFileName : videoFileName;

            if (string.IsNullOrEmpty(fileName))
            {
                Debug.LogWarning($"[WebmVideoPlayer] {gameObject.name}: 视频文件名为空，无法播放。");
                return;
            }

            string fullPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Videos", fileName);

            if (!System.IO.File.Exists(fullPath))
            {
                Debug.LogWarning($"[WebmVideoPlayer] {gameObject.name}: 视频文件不存在 → {fullPath}");
                return;
            }

            // 确保 RenderTexture 已创建
            EnsureRenderTexture();

            videoPlayer.url = fullPath;
            videoPlayer.isLooping = loop;
            videoPlayer.targetTexture = renderTexture;
            targetRawImage.texture = renderTexture;

            gameObject.SetActive(true);
            targetRawImage.enabled = true;
            videoPlayer.Play();
        }

        /// <summary>停止播放并隐藏</summary>
        public void Stop()
        {
            if (videoPlayer != null)
            {
                videoPlayer.Stop();
            }

            if (targetRawImage == null) targetRawImage = this.GetComponent<RawImage>();
            targetRawImage.enabled = false;
            ReleaseRenderTexture();
        }

        // ── 内部方法 ──

        private void SetupVideoPlayer()
        {
            videoPlayer = gameObject.GetComponent<VideoPlayer>();
            if (videoPlayer == null)
            {
                videoPlayer = gameObject.AddComponent<VideoPlayer>();
            }

            videoPlayer.playOnAwake = false;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            videoPlayer.source = VideoSource.Url;
            videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;

            videoPlayer.loopPointReached += OnLoopPointReached;
        }

        private void EnsureRenderTexture()
        {
            if (renderTexture != null) return;

            // 计算 RT 尺寸
            RectTransform rt = targetRawImage.rectTransform;
            int width = rtWidth > 0 ? rtWidth : Mathf.Max(1, Mathf.RoundToInt(rt.rect.width));
            int height = rtHeight > 0 ? rtHeight : Mathf.Max(1, Mathf.RoundToInt(rt.rect.height));

            // 防止极端值
            width = Mathf.Clamp(width, 64, 4096);
            height = Mathf.Clamp(height, 64, 4096);

            renderTexture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            renderTexture.Create();
        }

        private void ReleaseRenderTexture()
        {
            if (renderTexture != null)
            {
                if (videoPlayer != null)
                {
                    videoPlayer.targetTexture = null;
                }

                targetRawImage.texture = null;
                renderTexture.Release();
                Destroy(renderTexture);
                renderTexture = null;
            }
        }

        private void OnLoopPointReached(VideoPlayer vp)
        {
            if (!loop)
            {
                Stop();
                OnVideoFinished?.Invoke();
            }
        }
    }
}
