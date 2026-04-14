using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

public class AutoFitTextTool
{
    [MenuItem("Tools/Auto Fit Text ('Name' under 'BG_Overlay')")]
    public static void AutoFitText()
    {
        int count = 0;
        
        // 查找所有对象
        Transform[] allTransforms = Resources.FindObjectsOfTypeAll<Transform>();

        foreach (Transform t in allTransforms)
        {
            // 过滤条件：在当前激活的场景内，名字叫 Name，父物体叫 BG_Overlay
            if (t.gameObject.scene.isLoaded && (t.name == "Name" || t.name == "Name "))
            {
                Transform parent = t.parent;
                // 为了兼容可能存在的空格，用了 Contains 或者精确保底
                if (parent != null && (parent.name == "BG_Overlay" || parent.name == "BG_Overlay "))
                {
                    if (ProcessTextFit(t))
                    {
                        count++;
                    }
                }
            }
        }

        Debug.Log($"自动适配了 {count} 个 'Name' 文本的宽度。");
    }

    private static bool ProcessTextFit(Transform t)
    {
        RectTransform rt = t.GetComponent<RectTransform>();
        if (rt == null) return false;

        float preferredWidth = -1f;

        // 优先检查新版 TextMeshPro
        TMP_Text tmpText = t.GetComponent<TMP_Text>();
        if (tmpText != null)
        {
            // 强制重新计算以确保拿到最新的尺寸
            tmpText.ForceMeshUpdate();
            preferredWidth = tmpText.preferredWidth;
        }
        else
        {
            // 如果是原生的 Text 组件
            Text uiText = t.GetComponent<Text>();
            if (uiText != null)
            {
                // 可以先强制刷新原生的布局信息
                Canvas.ForceUpdateCanvases(); 
                preferredWidth = uiText.preferredWidth;
            }
        }

        // 如果找到了文本组件并且获取到了宽度
        if (preferredWidth >= 0f)
        {
            // 记录 Undo 操作，方便撤销
            Undo.RecordObject(rt, "Auto Fit Text Width");
            
            // 直接瞬间修改它的当前宽度为最优适配宽度（它的效果和添加 ContentSizeFitter 完全一模一样）
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, preferredWidth);
            
            // 如果你想让它顺便在父物体中 X 轴居中，可以取消下面这行的注释（前提是 Pivot 中心点设置对）
             rt.anchoredPosition = new Vector2(0, rt.anchoredPosition.y);

            EditorUtility.SetDirty(rt.gameObject);
            return true;
        }
        
        return false;
    }
}
