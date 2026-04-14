using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CarHotspot.Data;
using CarHotspot.Hotspot;
using DG.Tweening;

namespace CarHotspot.Core
{
    /// <summary>
    /// 程序主入口 —— 负责初始化、加载持久化数据、启动图层轮播。
    /// 挂载到场景根对象上。
    /// </summary>
    public class AppBootstrap : MonoBehaviour
    {
        [Header("核心引用")]
        [Tooltip("图层切换控制器")]
        [SerializeField] private LayerSwitcher layerSwitcher;

        [Tooltip("编辑模式管理器")]
        [SerializeField] private EditModeManager editModeManager;

        [Header("编辑模式按钮")]
        [Tooltip("屏幕上的编辑模式切换按钮")]
        [SerializeField] private Button editModeButton;

        [Header("待机与多人模式管理器")]
        [Tooltip("待机与多人模式控制器")]
        [SerializeField] private StandbyManager standbyManager;

        [Header("UI 控件")]
        [Tooltip("单人模式下显示的按钮组（多人模式时隐藏）")]
        [SerializeField] private GameObject btns;

      
      
       

     

        private void Awake()
        {
            Screen.SetResolution(9600,2160,true);
            // 确保 StreamingAssets 目录存在（Editor 下可能需要手动创建）
            EnsureDirectories();
        }

        private void Start()
        {
            // 1. 加载持久化位置数据
            if (editModeManager != null)
            {
                editModeManager.LoadPositions();
            }

            // 2. 绑定编辑模式按钮
            if (editModeButton != null && editModeManager != null)
            {
                editModeButton.onClick.AddListener(editModeManager.ToggleEditMode);
            }

            // 3. 启动图层轮播
            if (layerSwitcher != null)
            {
                layerSwitcher.StartSwitching();
            }

            Debug.Log("[AppBootstrap] 程序初始化完成。");
        }

        private void EnsureDirectories()
        {
            // 确保 StreamingAssets 目录存在
            string streamingPath = Application.streamingAssetsPath;
            if (!System.IO.Directory.Exists(streamingPath))
            {
                System.IO.Directory.CreateDirectory(streamingPath);
            }

            // 确保 Videos 子目录存在
            string videosPath = System.IO.Path.Combine(streamingPath, "Videos");
            if (!System.IO.Directory.Exists(videosPath))
            {
                System.IO.Directory.CreateDirectory(videosPath);
            }
        }

        // ── 暴露给外部按钮的接口 ──

        /// <summary>切换多人模式（外部按钮绑定）</summary>
        public void ToggleMultiplayerMode()
        {
            if (standbyManager == null) return;

            standbyManager.ToggleMultiplayerMode();
            bool isMultiplayer = standbyManager.currentMode == AppMode.Multiplayer;

            // 进入多人模式时隐藏 btns，切回单人模式时显示 btns
            if (btns != null)
                btns.SetActive(!isMultiplayer);
        }

        /// <summary>进入多人模式（外部调用）</summary>
        public void EnterMultiplayerMode()
        {
            if (standbyManager != null)
                standbyManager.EnterMultiplayerMode();

            // 进入多人模式，隐藏 btns
            if (btns != null)
                btns.SetActive(false);
        }

        /// <summary>退出多人模式（外部调用）</summary>
        public void ExitMultiplayerMode()
        {
            if (standbyManager != null)
                standbyManager.ExitMultiplayerMode();

            // 退出多人模式（回到单人模式），显示 btns
            if (btns != null)
                btns.SetActive(true);
        }

        private void OnGUI()
        {
            if (GUI.Button(new Rect(0f, 0f, 100f, 100f), "ToggleMultiplayerMode"))
            {
                ToggleMultiplayerMode();
            }
        }
    }
}
