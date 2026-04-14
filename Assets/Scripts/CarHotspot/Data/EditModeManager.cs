using UnityEngine;
using System.IO;
using System.Collections.Generic;
using CarHotspot.Hotspot;

namespace CarHotspot.Data
{
    /// <summary>
    /// 编辑模式管理器（单例） ——
    /// 通过屏幕按钮切换编辑/正常模式，退出编辑时自动保存提示点位置到本地 JSON。
    /// </summary>
    public class EditModeManager : MonoBehaviour
    {
        // ── 单例 ──
        private static EditModeManager _instance;
        public static EditModeManager Instance => _instance;

        [Header("引用")]
        [Tooltip("图层切换器，编辑模式下需要暂停轮播")]
        [SerializeField] private LayerSwitcher layerSwitcher;

        [Tooltip("待机模式管理器，编辑模式下需要停止待机")]
        [SerializeField] private StandbyManager standbyManager;

        [Header("编辑模式 UI")]
        [Tooltip("编辑模式提示 UI（编辑中显示）")]
        [SerializeField] private GameObject editModeIndicator;

        // ── 状态 ──
        private bool isEditing;
        private bool isDirty;

        /// <summary>当前是否处于编辑模式</summary>
        public bool IsEditing => isEditing;

        /// <summary>持久化文件路径</summary>
        private string SaveFilePath =>
            Path.Combine(Application.streamingAssetsPath, "hotspot_positions.json");

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            if (editModeIndicator != null)
                editModeIndicator.SetActive(false);
        }

        // ── 公共方法 ──

        /// <summary>切换编辑模式（绑定到屏幕按钮 OnClick）</summary>
        public void ToggleEditMode()
        {
            if (isEditing)
                ExitEditMode();
            else
                EnterEditMode();
        }

        /// <summary>标记数据为脏（拖拽结束时调用）</summary>
        public void MarkDirty()
        {
            isDirty = true;
        }

        /// <summary>加载保存的位置数据并还原所有提示点位置</summary>
        public void LoadPositions()
        {
            if (!File.Exists(SaveFilePath))
            {
                Debug.Log("[EditModeManager] 无本地存档，使用默认位置。");
                return;
            }

            try
            {
                string json = File.ReadAllText(SaveFilePath);
                HotspotSaveData saveData = JsonUtility.FromJson<HotspotSaveData>(json);

                if (saveData == null || saveData.positions == null) return;

                // 收集所有提示点
                var allHotspots = FindAllHotspots();
                var posDict = new Dictionary<string, HotspotPositionData>();

                foreach (var pos in saveData.positions)
                {
                    if (!posDict.ContainsKey(pos.hotspotId))
                        posDict[pos.hotspotId] = pos;
                }

                // 还原位置
                foreach (var hp in allHotspots)
                {
                    if (posDict.TryGetValue(hp.HotspotId, out HotspotPositionData posData))
                    {
                        hp.RectTrans.anchoredPosition = new Vector2(posData.anchoredX, posData.anchoredY);
                    }
                }

                Debug.Log($"[EditModeManager] 已还原 {posDict.Count} 个提示点位置。");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[EditModeManager] 加载位置数据失败: {ex.Message}");
            }
        }

        /// <summary>保存所有提示点的当前位置到 JSON</summary>
        public void SavePositions()
        {
            try
            {
                var allHotspots = FindAllHotspots();
                var saveData = new HotspotSaveData();

                foreach (var hp in allHotspots)
                {
                    saveData.positions.Add(new HotspotPositionData
                    {
                        hotspotId = hp.HotspotId,
                        anchoredX = hp.RectTrans.anchoredPosition.x,
                        anchoredY = hp.RectTrans.anchoredPosition.y
                    });
                }

                string json = JsonUtility.ToJson(saveData, true);

                // 确保目录存在
                string dir = Path.GetDirectoryName(SaveFilePath);
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.WriteAllText(SaveFilePath, json);
                Debug.Log($"[EditModeManager] 已保存 {saveData.positions.Count} 个提示点位置 → {SaveFilePath}");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[EditModeManager] 保存位置数据失败: {ex.Message}");
            }
        }

        // ── 内部方法 ──

        private void EnterEditMode()
        {
            isEditing = true;
            isDirty = false;

            if (standbyManager != null)
            {
                // 如果是多人模式，先退出
                if (standbyManager.currentMode == AppMode.Multiplayer)
                {
                    standbyManager.ExitMultiplayerMode();
                }
                // 如果正在待机，强制停止
                standbyManager.ForceStopStandby();
            }

            // 暂停图层轮播，显示所有图层
            if (layerSwitcher != null)
            {
                layerSwitcher.PauseAndShowAll();
            }

            // 显示编辑模式提示
            if (editModeIndicator != null)
                editModeIndicator.SetActive(true);

            Debug.Log("[EditModeManager] 进入编辑模式。");
        }

        private void ExitEditMode()
        {
            isEditing = false;

            // 如果数据有变动，自动保存
            if (isDirty)
            {
                SavePositions();
                isDirty = false;
            }

            // 隐藏编辑模式提示
            if (editModeIndicator != null)
                editModeIndicator.SetActive(false);

            // 恢复图层轮播
            if (layerSwitcher != null)
            {
                layerSwitcher.ResumeFromCurrent();
            }

            // 重置待机计时器，防止退出编辑后立刻进入待机
            if (standbyManager != null)
                standbyManager.ResetIdleTimer();

            Debug.Log("[EditModeManager] 退出编辑模式。");
        }

        /// <summary>查找场景中所有 HotspotPoint（包括未激活的）</summary>
        private HotspotPoint[] FindAllHotspots()
        {
            // 优先从 LayerSwitcher 的图层中收集（更高效）
            if (layerSwitcher != null)
            {
                var layers = layerSwitcher.GetLayers();
                if (layers != null)
                {
                    var list = new List<HotspotPoint>();
                    foreach (var layer in layers)
                    {
                        if (layer.Hotspots != null)
                            list.AddRange(layer.Hotspots);
                    }
                    return list.ToArray();
                }
            }

            // 兜底：全局搜索
            return FindObjectsOfType<HotspotPoint>(true);
        }
    }
}
