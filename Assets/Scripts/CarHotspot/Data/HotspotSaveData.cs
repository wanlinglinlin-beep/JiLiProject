using System.Collections.Generic;

namespace CarHotspot.Data
{
    /// <summary>
    /// 单个提示点的位置数据（用于 JSON 序列化）。
    /// </summary>
    [System.Serializable]
    public class HotspotPositionData
    {
        public string hotspotId;
        public float anchoredX;
        public float anchoredY;
    }

    /// <summary>
    /// 所有提示点的持久化数据容器。
    /// </summary>
    [System.Serializable]
    public class HotspotSaveData
    {
        public List<HotspotPositionData> positions = new List<HotspotPositionData>();
    }

    /// <summary>
    /// 图文面板内容数据（在 HotspotPoint Inspector 中配置）。
    /// </summary>
    [System.Serializable]
    public class InfoPanelData
    {
        [UnityEngine.Tooltip("面板标题")]
        public string title;

        [UnityEngine.Tooltip("面板描述文本")]
        [UnityEngine.TextArea(3, 8)]
        public string description;

        [UnityEngine.Tooltip("展示图片")]
        public UnityEngine.Sprite contentImage;
    }
}
