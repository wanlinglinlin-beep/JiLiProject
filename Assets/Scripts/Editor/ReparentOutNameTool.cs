using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

public class ReparentOutNameTool
{
    [MenuItem("Tools/Reparent 'OutName' Objects")]
    public static void ReparentObjects()
    {
        int count = 0;
        
        // Find all objects in all loaded scenes
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.isLoaded)
            {
                GameObject[] roots = scene.GetRootGameObjects();
                foreach (GameObject root in roots)
                {
                    count += ProcessTransform(root.transform);
                }
            }
        }

        Debug.Log($"Reparented {count} 'OutName' objects.");
    }

    private static int ProcessTransform(Transform t)
    {
        int count = 0;
        
        // Process children first (bottom-up) to safely modify hierarchy during iteration
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            count += ProcessTransform(t.GetChild(i));
        }

        if (t.name == "OutName")
        {
            Transform parent1 = t.parent;
            if (parent1 != null && parent1.parent != null && parent1.parent.parent != null)
            {
                Transform parent3 = parent1.parent.parent;
                Undo.SetTransformParent(t, parent3, "Reparent OutName");
                count++;
            }
        }
        
        return count;
    }

    [MenuItem("Tools/Sort IdlePlayer After InfoPanel")]
    public static void SortIdlePlayerObjects()
    {
        int count = 0;
        
        // 使用 Resources.FindObjectsOfTypeAll 可以无视物体的显隐状态 (Active/Inactive)
        // 并且能找出场景里所有的 Transform
        Transform[] allTransforms = Resources.FindObjectsOfTypeAll<Transform>();

        foreach (Transform t in allTransforms)
        {
            // 过滤掉预制体资源，只处理当前场景里的对象
            if (t.gameObject.scene.isLoaded && t.name == "IdlePlayer ")
            {
                Transform parent = t.parent;
                if (parent != null)
                {
                    // 查找它同级的兄弟物体 InfoPanel
                    Transform infoPanel = parent.Find("InfoPanel ");
                    if (infoPanel != null)
                    {
                        int idleIndex = t.GetSiblingIndex();
                        int infoIndex = infoPanel.GetSiblingIndex();

                        int targetIndex = -1;

                        // 根据截图，有的 IdlePlayer 在前面（如“儿童遗留...”里的），需要挪到后面。
                        // 由于移除前面的节点会导致后面的节点索引-1，所以设置在当下的 infoIndex 就是紧贴其后
                        if (idleIndex < infoIndex)
                        {
                            targetIndex = infoIndex;
                        }
                        // 如果已经在后面但是中间隔了其它节点，就抽出来重新插入其后
                        else if (idleIndex > infoIndex + 1)
                        {
                            targetIndex = infoIndex + 1;
                        }

                        if (targetIndex != -1)
                        {
                            // 记录预制体或场景的更改
                            Undo.RegisterFullObjectHierarchyUndo(parent, "Sort IdlePlayer");
                            t.SetSiblingIndex(targetIndex);
                            EditorUtility.SetDirty(parent.gameObject);
                            count++;
                        }
                    }
                }
            }
        }

        Debug.Log($"全场景搜索完毕，共重新排序了 {count} 个 'IdlePlayer' 对象，使它们紧跟在 'InfoPanel' 之后。");
    }
}
