using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.IO;

namespace CarHotspot.Hotspot
{
    public enum AppMode
    {
        Normal,     // 一般模式 (默认，用户手动点击)
        Standby,    // 待机模式 (系统自动轮播, 无人操作时触发)
        Multiplayer // 多人模式 (为后续预留)
    }

    /// <summary>
    /// 待机模式管理器 —— 检测用户空闲，超时后自动进入待机轮播。
    /// 通过 TabGroupManager 切换组，逐个展示每个 HotspotPoint。
    /// 任何用户输入立即打断待机，恢复为 Normal 模式。
    /// </summary>
    public class StandbyManager : MonoBehaviour
    {
        [Header("引用")]
        [Tooltip("选项卡切换管理器")]
        [SerializeField] private TabGroupManager tabGroupManager;

        [Tooltip("基础图层轮播（进入待机时暂停）")]
        [SerializeField] private LayerSwitcher layerSwitcher;

        [Header("待机模式设置")]
        [Tooltip("无操作多久后进入待机模式（秒）。若 StreamingAssets 配置加载成功则被覆盖。")]
        [SerializeField] private float timeToEnterStandby = 60f;

        [Tooltip("待机模式下，每个热点的停留时间（秒）。若 StreamingAssets 配置加载成功则被覆盖。")]
        [SerializeField] private float standbyStayDuration = 5f;

        // JSON 配置文件相对于 StreamingAssets 的路径
        private const string ConfigRelativePath = "Config/standby_config.json";

        // ── 运行时状态 ──
        private float idleTimer = 0f;
        private Coroutine standbyCoroutine = null;
        private AppMode modeBeforeStandby = AppMode.Normal;

        /// <summary>当前应用模式</summary>
        public AppMode currentMode = AppMode.Normal;

        // ── 生命周期 ──

        private void Awake()
        {
            StartCoroutine(LoadConfigFromStreamingAssets());
        }

        /// <summary>
        /// 从 StreamingAssets/Config/standby_config.json 异步读取配置，
        /// 成功后覆盖 timeToEnterStandby 与 standbyStayDuration；
        /// 失败时保留 Inspector 中已设置的默认值。
        /// </summary>
        private IEnumerator LoadConfigFromStreamingAssets()
        {
            string filePath = Path.Combine(Application.streamingAssetsPath, ConfigRelativePath);

#if UNITY_ANDROID && !UNITY_EDITOR
            // Android 平台下 StreamingAssets 位于 APK 压缩包内，必须用 UnityWebRequest
            string url = filePath;
#else
            string url = "file://" + filePath;
#endif

            using (UnityWebRequest req = UnityWebRequest.Get(url))
            {
                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[StandbyManager] 读取配置失败，使用 Inspector 默认值。路径: {filePath}\n原因: {req.error}");
                    yield break;
                }

                string json = req.downloadHandler.text;
                try
                {
                    StandbyConfig cfg = JsonUtility.FromJson<StandbyConfig>(json);
                    if (cfg == null) throw new System.Exception("反序列化结果为 null");

                    timeToEnterStandby  = cfg.timeToEnterStandby;
                    standbyStayDuration = cfg.standbyStayDuration;

                    Debug.Log($"[StandbyManager] 配置加载成功 → timeToEnterStandby={timeToEnterStandby}s, standbyStayDuration={standbyStayDuration}s");
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[StandbyManager] JSON 解析失败，使用 Inspector 默认值。原因: {e.Message}");
                }
            }
        }

        private void Update()
        {
            // 编辑模式下不计入待机时间
            if (CarHotspot.Data.EditModeManager.Instance != null && CarHotspot.Data.EditModeManager.Instance.IsEditing)
                return;

            // 检测用户交互
            bool hasInput = false;
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Pointer.current != null && UnityEngine.InputSystem.Pointer.current.press.wasPressedThisFrame)
            {
                hasInput = true;
            }
#else
            if (Input.GetMouseButtonDown(0) || Input.touchCount > 0)
            {
                hasInput = true;
            }
#endif

            if (hasInput)
            {
                if (currentMode == AppMode.Standby)
                {
                    StopStandbyMode();
                }
                idleTimer = 0f;
            }
            else
            {
                if (currentMode == AppMode.Normal || currentMode == AppMode.Multiplayer)
                {
                    idleTimer += Time.deltaTime;
                    if (idleTimer >= timeToEnterStandby)
                    {
                        StartStandbyMode();
                    }
                }
            }
        }

        // ── 多人模式 ──

        public void EnterMultiplayerMode()
        {
            if (currentMode == AppMode.Multiplayer) return;

            if (currentMode == AppMode.Standby)
            {
                StopStandbyMode();
            }

            currentMode = AppMode.Multiplayer;
            if (tabGroupManager != null)
            {
                tabGroupManager.ShowAllGroups();
            }
        }

        public void ExitMultiplayerMode()
        {
            if (currentMode != AppMode.Multiplayer) return;
            
            currentMode = AppMode.Normal;
            if (tabGroupManager != null)
            {
                tabGroupManager.RestoreSingleMode();
            }
        }

        public void ToggleMultiplayerMode()
        {
            if (currentMode == AppMode.Multiplayer)
            {
                ExitMultiplayerMode();
            }
            else
            {
                EnterMultiplayerMode();
            }
        }

        // ── 公共方法 ──

        /// <summary>强制停止待机模式（供 EditModeManager 等外部系统调用）</summary>
        public void ForceStopStandby()
        {
            if (currentMode == AppMode.Standby)
            {
                StopStandbyMode();
            }
        }

        /// <summary>重置空闲计时器（退出编辑模式时调用，避免立刻再进入待机）</summary>
        public void ResetIdleTimer()
        {
            idleTimer = 0f;
        }

        // ── 内部方法 ──

        private void StartStandbyMode()
        {
            if (currentMode == AppMode.Standby) return;

            // 记录进入待机前的模式
            modeBeforeStandby = currentMode;
            
            if (currentMode == AppMode.Multiplayer)
            {
                ExitMultiplayerMode();
            }

            currentMode = AppMode.Standby;

            // 暂停基础图层轮播
            if (layerSwitcher != null)
                layerSwitcher.StopSwitching();

            if (standbyCoroutine != null) StopCoroutine(standbyCoroutine);
            standbyCoroutine = StartCoroutine(StandbyLoop());
        }

        private void StopStandbyMode()
        {
            if (currentMode != AppMode.Standby) return;

            AppMode targetMode = modeBeforeStandby;
            
            // 基础状态清理
            currentMode = AppMode.Normal; 
            idleTimer = 0f;

            if (standbyCoroutine != null)
            {
                StopCoroutine(standbyCoroutine);
                standbyCoroutine = null;
            }

            // 根据进入待机前的模式恢复
            if (targetMode == AppMode.Multiplayer)
            {
                EnterMultiplayerMode();
            }
            else
            {
                // 恢复当前组的所有热点可见 (单人模式下)
                if (tabGroupManager != null)
                {
                    HotspotLayer currentLayer = tabGroupManager.GetCurrentLayer();
                    if (currentLayer != null)
                    {
                        currentLayer.ShowAllHotspotPoints();
                    }
                }
            }
        }

        private IEnumerator StandbyLoop()
        {
            if (tabGroupManager == null || tabGroupManager.GroupCount == 0) yield break;

            int currentIndex = 0;

            while (true)
            {
                // 1. 切换到当前组（待机模式，预隐藏所有子热点）
                tabGroupManager.SelectGroup(currentIndex, preHideHotspots: true);

                // 等待切换动画完成
                yield return new WaitForSeconds(tabGroupManager.TransitionDuration + 0.1f);

                // 2. 获取当前图层，逐个展示热点
                HotspotLayer layer = tabGroupManager.GetCurrentLayer();
                if (layer != null && layer.Hotspots != null && layer.Hotspots.Length > 0)
                {
                    HotspotPoint[] points = layer.Hotspots;

                    for (int i = 0; i < points.Length; i++)
                    {
                        HotspotPoint currentPoint = points[i];
                        if (currentPoint == null) continue;

                        // 激活当前热点
                        currentPoint.gameObject.SetActive(true);

                        // 第一个点模拟点击
                        if (i == 0)
                        {
                            currentPoint.SimulateClick();
                        }

                        // 停留观看
                        yield return new WaitForSeconds(standbyStayDuration);

                        // 隐藏当前热点，准备显示下一个
                        currentPoint.gameObject.SetActive(false);
                    }
                }
                else
                {
                    // 该组没有热点，简单停留后切换
                    yield return new WaitForSeconds(standbyStayDuration);
                }

                // 3. 移到下一个组
                currentIndex = (currentIndex + 1) % tabGroupManager.GroupCount;
            }
        }
    }

    // ── 配置数据结构（需与 standby_config.json 字段一一对应）──

    [System.Serializable]
    internal class StandbyConfig
    {
        public float timeToEnterStandby  = 60f;
        public float standbyStayDuration = 5f;
    }
}
