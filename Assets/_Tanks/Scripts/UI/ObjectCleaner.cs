using System.Collections.Generic;
using UnityEngine;

public class ObjectCleaner : MonoBehaviour
{
        [Header("Search Settings")]
        [SerializeField] private string[] m_SearchPatterns = { "Level - ", "Tank - " };
        [SerializeField] private bool m_IncludeInactiveObjects = true;        // Có tìm cả objects bị inactive không
        [SerializeField] private bool m_ShowDebugInfo = true;                 // Hiển thị thông tin debug

        [Header("Safety Settings")]
        [SerializeField] private bool m_ConfirmBeforeDelete = false;          // Yêu cầu confirm trước khi xóa
        [SerializeField] private bool m_OnlyDestroyInPlayMode = true;         // Chỉ cho phép xóa khi đang Play

        [Header("Runtime Info (Read Only)")]
        [SerializeField] private int m_LastFoundCount = 0;                    // Số objects tìm thấy lần cuối
        [SerializeField] private int m_LastDeletedCount = 0;                  // Số objects đã xóa lần cuối

        // Public method để gọi từ Button
        public void CleanupObjects()
        {
            // Safety check - chỉ cho phép xóa trong Play Mode nếu enabled
            if (m_OnlyDestroyInPlayMode && !Application.isPlaying)
            {
                Debug.LogWarning("Object deletion is only allowed in Play Mode!");
                return;
            }

            if (m_ShowDebugInfo)
            {
                Debug.Log("=== Starting Object Cleanup ===");
            }

            // Tìm tất cả objects matching patterns
            List<GameObject> objectsToDelete = FindObjectsWithPatterns();

            // Update runtime info
            m_LastFoundCount = objectsToDelete.Count;

            if (objectsToDelete.Count == 0)
            {
                if (m_ShowDebugInfo)
                {
                    Debug.Log("No objects found matching the search patterns.");
                }
                m_LastDeletedCount = 0;
                return;
            }

            // Confirm trước khi xóa nếu enabled
            if (m_ConfirmBeforeDelete)
            {
                bool confirmed = ShowConfirmDialog(objectsToDelete.Count);
                if (!confirmed)
                {
                    Debug.Log("Object cleanup cancelled by user.");
                    m_LastDeletedCount = 0;
                    return;
                }
            }

            // Xóa các objects
            DeleteObjects(objectsToDelete);

            if (m_ShowDebugInfo)
            {
                Debug.Log($"=== Cleanup Complete: {m_LastDeletedCount}/{m_LastFoundCount} objects deleted ===");
            }
        }

        private List<GameObject> FindObjectsWithPatterns()
        {
            List<GameObject> foundObjects = new List<GameObject>();

            // Tìm tất cả GameObjects trong scene
            GameObject[] allObjects;

            if (m_IncludeInactiveObjects)
            {
                // Tìm cả objects inactive
                allObjects = Resources.FindObjectsOfTypeAll<GameObject>();

                // Filter out prefab assets và objects không thuộc scene hiện tại
                List<GameObject> sceneObjects = new List<GameObject>();
                foreach (GameObject obj in allObjects)
                {
                    // Chỉ lấy objects trong scene (không phải prefab assets)
                    if (obj.scene.IsValid() && obj.hideFlags == HideFlags.None)
                    {
                        sceneObjects.Add(obj);
                    }
                }
                allObjects = sceneObjects.ToArray();
            }
            else
            {
                // Chỉ tìm active objects
                allObjects = FindObjectsOfType<GameObject>();
            }

            // Kiểm tra từng object với search patterns
            foreach (GameObject obj in allObjects)
            {
                if (obj == null) continue;

                string objectName = obj.name;

                // Kiểm tra xem tên object có chứa bất kỳ pattern nào không
                foreach (string pattern in m_SearchPatterns)
                {
                    if (string.IsNullOrEmpty(pattern)) continue;

                    if (objectName.Contains(pattern))
                    {
                        foundObjects.Add(obj);

                        if (m_ShowDebugInfo)
                        {
                            Debug.Log($"Found object: '{objectName}' (matches pattern: '{pattern}')");
                        }

                        break; // Đã match pattern, không cần kiểm tra patterns khác
                    }
                }
            }

            if (m_ShowDebugInfo)
            {
                Debug.Log($"Total objects found: {foundObjects.Count}");
            }

            return foundObjects;
        }

        private void DeleteObjects(List<GameObject> objectsToDelete)
        {
            int successfullyDeleted = 0;

            foreach (GameObject obj in objectsToDelete)
            {
                if (obj == null) continue;

                try
                {
                    string objectName = obj.name;

                    if (Application.isPlaying)
                    {
                        // Trong Play Mode, sử dụng Destroy
                        Destroy(obj);
                    }
                    else
                    {
                        // Trong Edit Mode, sử dụng DestroyImmediate
                        DestroyImmediate(obj);
                    }

                    successfullyDeleted++;

                    if (m_ShowDebugInfo)
                    {
                        Debug.Log($"Deleted: '{objectName}'");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"Failed to delete object '{obj.name}': {e.Message}");
                }
            }

            m_LastDeletedCount = successfullyDeleted;
        }

        private bool ShowConfirmDialog(int objectCount)
        {
#if UNITY_EDITOR
            return UnityEditor.EditorUtility.DisplayDialog(
                "Confirm Object Deletion",
                $"Are you sure you want to delete {objectCount} objects?\n\nThis action cannot be undone.",
                "Delete",
                "Cancel"
            );
#else
        // Trong build, tự động confirm
        Debug.Log($"Would delete {objectCount} objects (auto-confirmed in build)");
        return true;
#endif
        }

        // Method để chỉ tìm và đếm objects mà không xóa (useful cho preview)
        public int CountObjectsToDelete()
        {
            List<GameObject> objects = FindObjectsWithPatterns();
            return objects.Count;
        }

        // Method để thêm search pattern mới
        public void AddSearchPattern(string pattern)
        {
            if (string.IsNullOrEmpty(pattern)) return;

            // Kiểm tra xem pattern đã tồn tại chưa
            for (int i = 0; i < m_SearchPatterns.Length; i++)
            {
                if (m_SearchPatterns[i] == pattern)
                {
                    Debug.LogWarning($"Search pattern '{pattern}' already exists!");
                    return;
                }
            }

            // Thêm pattern mới
            System.Array.Resize(ref m_SearchPatterns, m_SearchPatterns.Length + 1);
            m_SearchPatterns[m_SearchPatterns.Length - 1] = pattern;

            Debug.Log($"Added new search pattern: '{pattern}'");
        }

        // Method để xóa search pattern
        public void RemoveSearchPattern(string pattern)
        {
            List<string> patternList = new List<string>(m_SearchPatterns);
            if (patternList.Remove(pattern))
            {
                m_SearchPatterns = patternList.ToArray();
                Debug.Log($"Removed search pattern: '{pattern}'");
            }
            else
            {
                Debug.LogWarning($"Search pattern '{pattern}' not found!");
            }
        }

        // Context menu để test trong editor
        [ContextMenu("Preview Objects to Delete")]
        private void PreviewObjectsToDelete()
        {
            Debug.Log("=== PREVIEW MODE ===");
            List<GameObject> objects = FindObjectsWithPatterns();
            Debug.Log($"Would delete {objects.Count} objects:");

            foreach (GameObject obj in objects)
            {
                if (obj != null)
                {
                    Debug.Log($"- {obj.name} (Active: {obj.activeInHierarchy})");
                }
            }
        }

        [ContextMenu("Cleanup Objects (Context Menu)")]
        private void CleanupObjectsContextMenu()
        {
            CleanupObjects();
        }

        // Validation khi thay đổi settings trong Inspector
        private void OnValidate()
        {
            // Đảm bảo có ít nhất 1 search pattern
            if (m_SearchPatterns == null || m_SearchPatterns.Length == 0)
            {
                m_SearchPatterns = new string[] { "Level - ", "Tank - " };
            }
        }
}
