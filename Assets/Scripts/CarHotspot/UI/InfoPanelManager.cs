using UnityEngine;

namespace CarHotspot.UI
{
    /// <summary>
    /// 图文面板管理器已废弃，InfoPanel 现已改为作为 HotspotPoint 的子物体独立管理。
    /// 保留此类以防止预制体或场景中挂载的脚本丢失引用。
    /// </summary>
    [System.Obsolete("InfoPanelManager is no longer used. InfoPanel is now managed by HotspotPoint directly.")]
    public class InfoPanelManager : MonoBehaviour
    {
        private static InfoPanelManager instance;
        public static InfoPanelManager Instance => instance;

        private void Awake()
        {
            instance = this;
        }

        public void CloseAll() { }
    }
}
