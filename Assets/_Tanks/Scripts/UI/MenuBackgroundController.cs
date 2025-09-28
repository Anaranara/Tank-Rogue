using UnityEngine;
using System.Collections;

public class MenuBackgroundController : MonoBehaviour
{
    [Header("Camera Animation")]
    public Camera m_BackgroundCamera;               // Camera dùng cho background
    public Transform m_CenterPoint;                 // Điểm trung tâm để camera xoay quanh
    public float m_RotationSpeed = 15f;             // Tốc độ xoay (độ/giây)
    public float m_CameraDistance = 10f;            // Khoảng cách từ camera đến center point
    public float m_CameraHeight = 5f;               // Độ cao của camera so với center point

    [Header("Object Switching")]
    public GameObject[] m_DisplayPrefabs;           // Array các prefab để hiển thị (tanks)
    public GameObject[] m_SurroundingPrefabs;       // Array các surrounding level prefabs
    public float m_SwitchInterval = 2f;             // Thời gian đổi object (giây)
    public float m_SurroundingSwitchInterval = 3f;  // Thời gian đổi surrounding (khác với display objects)
    public bool m_RandomOrder = true;               // Random thứ tự hay theo sequence
    public bool m_SyncSurroundingWithDisplay = true; // Surrounding đổi cùng lúc với display object

    [Header("Transition Effects")]
    public bool m_UseTransitionEffect = true;       // Có dùng hiệu ứng chuyển đổi không
    public float m_TransitionDuration = 0.5f;       // Thời gian hiệu ứng chuyển đổi
    public AnimationCurve m_ScaleCurve = AnimationCurve.EaseInOut(0, 0, 1, 1); // Curve cho scale animation
    public bool m_InstantSwitch = false;            // Nếu true: chuyển đổi tức thì không có effect
                                                    // Note: Surrounding objects ALWAYS switch instantly (no transition)

    // Private variables
    private GameObject m_CurrentDisplayObject;      // Object hiện tại đang hiển thị (tank)
    private GameObject m_CurrentSurroundingObject;  // Surrounding object hiện tại
    private int m_CurrentPrefabIndex = -1;          // Index của prefab hiện tại
    private float m_CurrentRotationY = 0f;          // Góc xoay hiện tại của camera
    private Coroutine m_SwitchingCoroutine;         // Coroutine switching objects
    private Coroutine m_SurroundingSwitchingCoroutine;  // Coroutine riêng cho surrounding switching
    private Coroutine m_TransitionCoroutine;        // Coroutine transition effect

    private void Start()
    {
        InitializeBackground();
    }

    private void InitializeBackground()
    {
        // Validate components
        if (m_BackgroundCamera == null)
        {
            Debug.LogError("Background Camera not assigned!");
            return;
        }

        if (m_CenterPoint == null)
        {
            Debug.LogError("Center Point not assigned!");
            return;
        }

        if (m_DisplayPrefabs == null || m_DisplayPrefabs.Length == 0)
        {
            Debug.LogError("No display prefabs assigned!");
            return;
        }

        // Warning if surrounding prefabs not assigned (not required)
        if (m_SurroundingPrefabs == null || m_SurroundingPrefabs.Length == 0)
        {
            Debug.LogWarning("No surrounding prefabs assigned. Only display objects will be shown.");
        }

        // Setup initial camera position
        UpdateCameraPosition();

        // Start object switching coroutine
        if (m_DisplayPrefabs.Length > 0)
        {
            StartObjectSwitching();
        }

        Debug.Log("Menu Background Controller initialized successfully!");
    }

    private void Update()
    {
        // Rotate camera around center point
        if (m_BackgroundCamera != null && m_CenterPoint != null)
        {
            m_CurrentRotationY += m_RotationSpeed * Time.deltaTime;
            if (m_CurrentRotationY >= 360f)
                m_CurrentRotationY -= 360f;

            UpdateCameraPosition();
        }
    }

    private void UpdateCameraPosition()
    {
        // Calculate camera position based on rotation
        float radians = m_CurrentRotationY * Mathf.Deg2Rad;
        Vector3 offset = new Vector3(
            Mathf.Sin(radians) * m_CameraDistance,
            m_CameraHeight,
            Mathf.Cos(radians) * m_CameraDistance
        );

        // Set camera position and rotation
        m_BackgroundCamera.transform.position = m_CenterPoint.position + offset;
        m_BackgroundCamera.transform.LookAt(m_CenterPoint.position);
    }

    private void StartObjectSwitching()
    {
        if (m_SwitchingCoroutine != null)
        {
            StopCoroutine(m_SwitchingCoroutine);
        }

        if (m_SurroundingSwitchingCoroutine != null)
        {
            StopCoroutine(m_SurroundingSwitchingCoroutine);
        }

        m_SwitchingCoroutine = StartCoroutine(ObjectSwitchingLoop());

        // Start separate surrounding switching if not synced
        if (!m_SyncSurroundingWithDisplay && m_SurroundingPrefabs != null && m_SurroundingPrefabs.Length > 0)
        {
            m_SurroundingSwitchingCoroutine = StartCoroutine(SurroundingSwitchingLoop());
        }
    }

    private IEnumerator ObjectSwitchingLoop()
    {
        while (true)
        {
            // Switch to next object
            SwitchToNextObject();

            // Wait for switch interval
            yield return new WaitForSeconds(m_SwitchInterval);
        }
    }

    private IEnumerator SurroundingSwitchingLoop()
    {
        while (true)
        {
            // Switch surrounding independently
            SwitchSurroundingIndependent();

            // Wait for surrounding switch interval
            yield return new WaitForSeconds(m_SurroundingSwitchInterval);
        }
    }

    private void SwitchToNextObject()
    {
        if (m_DisplayPrefabs.Length == 0) return;

        // Determine next prefab index
        int nextIndex;
        if (m_RandomOrder)
        {
            // Random selection (avoid same object)
            if (m_DisplayPrefabs.Length > 1)
            {
                do
                {
                    nextIndex = Random.Range(0, m_DisplayPrefabs.Length);
                } while (nextIndex == m_CurrentPrefabIndex);
            }
            else
            {
                nextIndex = 0;
            }
        }
        else
        {
            // Sequential order
            nextIndex = (m_CurrentPrefabIndex + 1) % m_DisplayPrefabs.Length;
        }

        // Switch surrounding object first (instant, no transition) if synced
        if (m_SyncSurroundingWithDisplay)
        {
            SwitchSurroundingObject(nextIndex);
        }

        // Create new display object (tank)
        GameObject newDisplayObject = Instantiate(m_DisplayPrefabs[nextIndex], m_CenterPoint.position, m_CenterPoint.rotation);

        // Destroy old display object first
        if (m_CurrentDisplayObject != null)
        {
            DestroyImmediate(m_CurrentDisplayObject);
        }

        // Apply transition effect based on settings (only for display object)
        if (m_UseTransitionEffect && !m_InstantSwitch)
        {
            StartTransitionEffect(newDisplayObject);
        }
        // If instant switch is enabled, no transition effect

        // Update references
        m_CurrentDisplayObject = newDisplayObject;
        m_CurrentPrefabIndex = nextIndex;

        Debug.Log($"Switched to: Display={m_DisplayPrefabs[nextIndex].name}, Surrounding={GetCurrentSurroundingName()}");
    }

    private void SwitchSurroundingIndependent()
    {
        if (m_SurroundingPrefabs == null || m_SurroundingPrefabs.Length == 0) return;

        // Get current surrounding index
        int currentSurroundingIndex = -1;
        if (m_CurrentSurroundingObject != null)
        {
            for (int i = 0; i < m_SurroundingPrefabs.Length; i++)
            {
                if (m_CurrentSurroundingObject.name.Contains(m_SurroundingPrefabs[i].name))
                {
                    currentSurroundingIndex = i;
                    break;
                }
            }
        }

        // Determine next surrounding index
        int nextSurroundingIndex;
        if (m_RandomOrder)
        {
            if (m_SurroundingPrefabs.Length > 1)
            {
                do
                {
                    nextSurroundingIndex = Random.Range(0, m_SurroundingPrefabs.Length);
                } while (nextSurroundingIndex == currentSurroundingIndex);
            }
            else
            {
                nextSurroundingIndex = 0;
            }
        }
        else
        {
            nextSurroundingIndex = (currentSurroundingIndex + 1) % m_SurroundingPrefabs.Length;
        }

        SwitchSurroundingObject(nextSurroundingIndex);
    }

    private void SwitchSurroundingObject(int index)
    {
        // Check if we have surrounding prefabs
        if (m_SurroundingPrefabs == null || m_SurroundingPrefabs.Length == 0)
            return;

        // Destroy current surrounding object
        if (m_CurrentSurroundingObject != null)
        {
            DestroyImmediate(m_CurrentSurroundingObject);
        }

        // Get surrounding index (handle case where surrounding array is different size)
        int surroundingIndex = index % m_SurroundingPrefabs.Length;

        // Create new surrounding object (instant, no transition)
        m_CurrentSurroundingObject = Instantiate(m_SurroundingPrefabs[surroundingIndex], m_CenterPoint.position, m_CenterPoint.rotation);

        // Optional: Set surrounding object as background (lower in hierarchy or different layer)
        m_CurrentSurroundingObject.transform.SetAsFirstSibling(); // Render behind display object
    }

    private string GetCurrentSurroundingName()
    {
        if (m_CurrentSurroundingObject != null && m_SurroundingPrefabs != null && m_CurrentPrefabIndex >= 0)
        {
            int surroundingIndex = m_CurrentPrefabIndex % m_SurroundingPrefabs.Length;
            if (surroundingIndex < m_SurroundingPrefabs.Length)
            {
                return m_SurroundingPrefabs[surroundingIndex].name;
            }
        }
        return "None";
    }

    private void StartTransitionEffect(GameObject targetObject)
    {
        if (m_TransitionCoroutine != null)
        {
            StopCoroutine(m_TransitionCoroutine);
        }

        m_TransitionCoroutine = StartCoroutine(ScaleInTransition(targetObject));
    }

    private IEnumerator ScaleInTransition(GameObject targetObject)
    {
        Vector3 originalScale = targetObject.transform.localScale;
        targetObject.transform.localScale = Vector3.zero;

        float elapsedTime = 0f;
        while (elapsedTime < m_TransitionDuration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / m_TransitionDuration;
            float curveValue = m_ScaleCurve.Evaluate(progress);

            targetObject.transform.localScale = originalScale * curveValue;

            yield return null;
        }

        targetObject.transform.localScale = originalScale;
    }

    // Public methods for external control
    public void StartBackground()
    {
        enabled = true;
        StartObjectSwitching();
    }

    public void StopBackground()
    {
        enabled = false;
        if (m_SwitchingCoroutine != null)
        {
            StopCoroutine(m_SwitchingCoroutine);
            m_SwitchingCoroutine = null;
        }

        if (m_SurroundingSwitchingCoroutine != null)
        {
            StopCoroutine(m_SurroundingSwitchingCoroutine);
            m_SurroundingSwitchingCoroutine = null;
        }

        if (m_TransitionCoroutine != null)
        {
            StopCoroutine(m_TransitionCoroutine);
            m_TransitionCoroutine = null;
        }
    }

    public void SetRotationSpeed(float speed)
    {
        m_RotationSpeed = speed;
    }

    public void SetSwitchInterval(float interval)
    {
        m_SwitchInterval = interval;
    }

    public void SetSurroundingSwitchInterval(float interval)
    {
        m_SurroundingSwitchInterval = interval;
    }

    // Enable/disable instant switching mode
    public void SetInstantSwitchMode(bool instant)
    {
        m_InstantSwitch = instant;
    }

    // Toggle between transition effect and instant switch
    public void ToggleSwitchMode()
    {
        m_InstantSwitch = !m_InstantSwitch;
        Debug.Log($"Switch mode: {(m_InstantSwitch ? "Instant" : "Transition Effect")}");
    }

    // Force switch to next object (useful for testing)
    [ContextMenu("Switch to Next Object")]
    public void ForceSwitchToNext()
    {
        if (Application.isPlaying)
        {
            SwitchToNextObject();
        }
    }

    // Set specific object by index
    public void SetDisplayObject(int index)
    {
        if (index >= 0 && index < m_DisplayPrefabs.Length)
        {
            m_CurrentPrefabIndex = index - 1; // Set to previous so next switch will be correct
            SwitchToNextObject();
        }
    }

    // Method để enable/disable background khi cần
    public void SetBackgroundActive(bool active)
    {
        if (active)
        {
            StartBackground();
        }
        else
        {
            StopBackground();

            // Hide current display object
            if (m_CurrentDisplayObject != null)
            {
                m_CurrentDisplayObject.SetActive(false);
            }

            // Hide current surrounding object
            if (m_CurrentSurroundingObject != null)
            {
                m_CurrentSurroundingObject.SetActive(false);
            }
        }
    }

    // Force switch surrounding only (useful for testing)
    [ContextMenu("Switch Surrounding Only")]
    public void ForceSwitchSurrounding()
    {
        if (Application.isPlaying && m_CurrentPrefabIndex >= 0)
        {
            SwitchSurroundingObject(m_CurrentPrefabIndex);
        }
    }

    // Get current objects info
    public string GetCurrentObjectsInfo()
    {
        string displayName = m_CurrentDisplayObject != null ? m_DisplayPrefabs[m_CurrentPrefabIndex].name : "None";
        string surroundingName = GetCurrentSurroundingName();
        return $"Display: {displayName}, Surrounding: {surroundingName}";
    }

    private void OnDrawGizmosSelected()
    {
        if (m_CenterPoint != null)
        {
            // Draw center point
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(m_CenterPoint.position, 0.5f);

            // Draw camera orbit path
            Gizmos.color = Color.cyan;
            Vector3 center = m_CenterPoint.position;

            int segments = 36;
            for (int i = 0; i < segments; i++)
            {
                float angle1 = (i * 360f / segments) * Mathf.Deg2Rad;
                float angle2 = ((i + 1) * 360f / segments) * Mathf.Deg2Rad;

                Vector3 point1 = center + new Vector3(Mathf.Sin(angle1) * m_CameraDistance, m_CameraHeight, Mathf.Cos(angle1) * m_CameraDistance);
                Vector3 point2 = center + new Vector3(Mathf.Sin(angle2) * m_CameraDistance, m_CameraHeight, Mathf.Cos(angle2) * m_CameraDistance);

                Gizmos.DrawLine(point1, point2);
            }
        }
    }
}