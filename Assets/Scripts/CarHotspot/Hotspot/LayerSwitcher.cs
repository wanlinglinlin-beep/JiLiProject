using UnityEngine;
using System.Collections;

namespace CarHotspot.Hotspot
{
    /// <summary>
    /// 图层定时切换控制器 —— 按固定间隔轮播显示不同的 HotspotLayer。
    /// 仅负责基础的图层自动轮播，不涉及选项卡交互或待机模式。
    /// </summary>
    public class LayerSwitcher : MonoBehaviour
    {
        [Header("图层引用")]
        [Tooltip("按显示顺序排列的图层数组")]
        [SerializeField] private HotspotLayer[] layers;

        [Header("切换参数")]
        [Tooltip("每个图层展示时间（秒）")]
        [SerializeField] private float switchInterval = 10f;

        // ── 运行时状态 ──
        private int currentLayerIndex = 0;
        private Coroutine switchCoroutine;
        private bool isPaused;

        /// <summary>当前显示的图层索引</summary>
        public int CurrentLayerIndex => currentLayerIndex;

        /// <summary>开始定时轮播</summary>
        public void StartSwitching()
        {
            if (layers == null || layers.Length == 0)
            {
                Debug.LogWarning("[LayerSwitcher] 没有配置任何图层。");
                return;
            }

            StopSwitching();

            // 初始化：只显示第 0 个图层
            currentLayerIndex = 0;
            for (int i = 0; i < layers.Length; i++)
            {
                if (i == 0)
                    layers[i].ShowImmediate();
                else
                    layers[i].HideImmediate();
            }

            isPaused = false;
            switchCoroutine = StartCoroutine(SwitchLoop());
        }

        /// <summary>停止轮播</summary>
        public void StopSwitching()
        {
            if (switchCoroutine != null)
            {
                StopCoroutine(switchCoroutine);
                switchCoroutine = null;
            }
        }

        /// <summary>暂停轮播并显示所有图层（编辑模式用）</summary>
        public void PauseAndShowAll()
        {
            isPaused = true;
            StopSwitching();

            if (layers == null) return;

            for (int i = 0; i < layers.Length; i++)
            {
                layers[i].ShowImmediate();
            }
        }

        /// <summary>恢复轮播（退出编辑模式用）</summary>
        public void ResumeFromCurrent()
        {
            isPaused = false;

            if (layers == null || layers.Length == 0) return;

            // 隐藏其他图层，只显示当前
            for (int i = 0; i < layers.Length; i++)
            {
                if (i == currentLayerIndex)
                    layers[i].ShowImmediate();
                else
                    layers[i].HideImmediate();
            }

            switchCoroutine = StartCoroutine(SwitchLoop());
        }

        /// <summary>获取所有图层</summary>
        public HotspotLayer[] GetLayers()
        {
            return layers;
        }

        // ── 内部协程 ──

        private IEnumerator SwitchLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(switchInterval);

                if (isPaused) yield break;

                int nextIndex = (currentLayerIndex + 1) % layers.Length;

                // 淡出当前图层
                layers[currentLayerIndex].Hide();

                // 淡入下一图层
                layers[nextIndex].Show();

                currentLayerIndex = nextIndex;
            }
        }
    }
}
