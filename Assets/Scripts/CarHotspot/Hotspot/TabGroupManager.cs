using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using DG.Tweening;

namespace CarHotspot.Hotspot
{
    /// <summary>
    /// 选项卡切换管理器 —— 管理按钮组的互斥选中与对应 HotspotLayer 的显隐切换。
    /// 通过 HotspotLayer 的 Show()/Hide() 统一管理淡入淡出，不直接操作 CanvasGroup。
    /// </summary>
    public class TabGroupManager : MonoBehaviour
    {
        [Header("按钮组")]
        [Tooltip("需要互斥选中的按钮组")]
        [SerializeField] private List<Button> groupButtons;

        [Tooltip("与按钮组对应的 HotspotLayer 数组（替代原来的 CanvasGroup）")]
        [SerializeField] private List<HotspotLayer> groupLayers;

        [Header("按钮动画参数")]
        [Tooltip("过渡动画时长")]
        [SerializeField] private float transitionDuration = 0.25f;

        [Tooltip("选中时的缩放比例")]
        [SerializeField] private float selectedScale = 1.25f;

        [Tooltip("选中时的文字颜色")]
        [SerializeField] private Color selectedTextColor = Color.white;

        [Tooltip("未选中时的文字颜色")]
        [SerializeField] private Color normalTextColor = new Color(0.7f, 0.7f, 0.7f, 1f);

        // ── 运行时状态 ──
        private int currentSelectedIndex = -1;

        /// <summary>当前选中的组索引</summary>
        public int CurrentIndex => currentSelectedIndex;

        /// <summary>按钮组数量</summary>
        public int GroupCount => groupButtons != null ? groupButtons.Count : 0;

        /// <summary>过渡动画时长（供 StandbyManager 等外部读取）</summary>
        public float TransitionDuration => transitionDuration;

        private void Start()
        {
            InitButtonGroup();
        }

        /// <summary>
        /// 切换到指定索引的组。
        /// </summary>
        /// <param name="index">目标组索引</param>
        /// <param name="preHideHotspots">
        /// true = 待机模式用：先隐藏所有子热点再显示图层（防闪现，由 StandbyManager 后续逐个激活）。
        /// false = 一般模式用：重置所有子热点到 Idle 并全部可见。
        /// </param>
        public void SelectGroup(int index, bool preHideHotspots = false)
        {
            if (groupButtons == null || groupLayers == null) return;
            if (index < 0 || index >= groupButtons.Count) return;
            if (index == currentSelectedIndex) return;

            // 恢复上一个按钮的视觉状态
            if (currentSelectedIndex >= 0 && currentSelectedIndex < groupButtons.Count)
            {
                SetButtonState(groupButtons[currentSelectedIndex], false, transitionDuration);
            }

            // 设置新按钮的视觉状态
            currentSelectedIndex = index;
            SetButtonState(groupButtons[currentSelectedIndex], true, transitionDuration);

            // 切换图层显隐
            UpdateLayers(index, preHideHotspots);
        }

        /// <summary>获取当前激活的 HotspotLayer</summary>
        public HotspotLayer GetCurrentLayer()
        {
            if (groupLayers == null || currentSelectedIndex < 0 || currentSelectedIndex >= groupLayers.Count)
                return null;
            return groupLayers[currentSelectedIndex];
        }

        /// <summary>多人模式：显示所有组及热点并高亮所有按钮</summary>
        public void ShowAllGroups()
        {
            if (groupLayers == null || groupButtons == null) return;
            
            currentSelectedIndex = -1; // 设为全选状态

            for (int i = 0; i < groupLayers.Count; i++)
            {
                if (i < groupButtons.Count && groupButtons[i] != null)
                {
                    SetButtonState(groupButtons[i], true, transitionDuration);
                }

                HotspotLayer layer = groupLayers[i];
                if (layer != null)
                {
                    layer.ResetAllToIdle();
                    layer.ShowAllHotspotPoints();
                    layer.Show();
                }
            }
        }

        /// <summary>退出多人模式：恢复单一选中状态</summary>
        public void RestoreSingleMode()
        {
            if (groupButtons != null)
            {
                // 先将所有按钮动画复原
                foreach (var btn in groupButtons)
                {
                    SetButtonState(btn, false, transitionDuration);
                }
            }

            currentSelectedIndex = -1; // 强制重置以触发刷新
            SelectGroup(0);
        }

        // ── 内部方法 ──

        private void InitButtonGroup()
        {
            if (groupButtons == null || groupButtons.Count == 0) return;

            // 初始化所有按钮状态
            foreach (var btn in groupButtons)
            {
                if (btn == null) continue;
                SetButtonState(btn, false, 0f);

                // 绑定点击事件（闭包捕获按钮引用）
                Button capturedBtn = btn;
                btn.onClick.AddListener(() =>
                {
                    int idx = groupButtons.IndexOf(capturedBtn);
                    if (idx >= 0) SelectGroup(idx);
                });
            }

            // 初始状态：隐藏所有图层
            if (groupLayers != null)
            {
                foreach (var layer in groupLayers)
                {
                    if (layer != null)
                        layer.HideImmediate();
                }
            }

            // 默认选中第一个
            if (groupButtons.Count > 0 && groupButtons[0] != null)
            {
                SelectGroup(0);
            }
        }

        private void UpdateLayers(int selectedIndex, bool preHideHotspots)
        {
            if (groupLayers == null) return;

            for (int i = 0; i < groupLayers.Count; i++)
            {
                HotspotLayer layer = groupLayers[i];
                if (layer == null) continue;

                if (i == selectedIndex)
                {
                    // 重置所有子热点状态
                    layer.ResetAllToIdle();

                    if (preHideHotspots)
                    {
                        // 待机模式：先隐藏所有子热点，防止闪现
                        layer.HideAllHotspotPoints();
                    }
                    else
                    {
                        // 一般模式：确保所有子热点可见
                        layer.ShowAllHotspotPoints();
                    }

                    // 显示图层（带淡入动画）
                    layer.Show();
                }
                else
                {
                    // 非选中组：重置并隐藏
                    layer.ResetAllToIdle();
                    layer.Hide();
                }
            }
        }

        private void SetButtonState(Button btn, bool isSelected, float duration)
        {
            if (btn == null) return;

            // 缩放动画
            float targetScale = isSelected ? selectedScale : 1.0f;
            btn.transform.DOScale(targetScale, duration).SetEase(Ease.OutBack);

            // 文字颜色动画
            Text txt = btn.GetComponentInChildren<Text>();
            if (txt != null)
            {
                Color targetColor = isSelected ? selectedTextColor : normalTextColor;
                txt.DOColor(targetColor, duration);
            }
        }
    }
}
