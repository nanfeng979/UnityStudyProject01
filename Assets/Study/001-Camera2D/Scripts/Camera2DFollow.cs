using UnityEngine;

public class Camera2DFollow : MonoBehaviour
{
    public enum FollowMode
    {
        None,
        Simple,
        Lerp,
        Smoothing,
        DeadZone
    }

    public enum UpdateMode
    {
        Update,
        FixedUpdate,
        LateUpdate
    }

    [Header("目标设置")]
    public Transform target; // 玩家对象

    [Header("跟随模式")]
    public FollowMode followMode = FollowMode.Lerp;

    [Header("更新模式")]
    public UpdateMode updateMode = UpdateMode.LateUpdate;

    [Header("Lerp模式设置")]
    [Range(0.1f, 10f)]
    public float lerpSpeed = 2f;

    [Header("Smoothing模式设置")]
    [Range(0.1f, 10f)]
    public float smoothingSpeed = 5f;
    public Vector2 smoothingOffset = Vector2.zero;

    [Header("死区模式设置")]
    public Vector2 deadZoneSize = new Vector2(2f, 1f);
    public Vector2 deadZoneOffset = Vector2.zero;

    [Header("通用设置")]
    public Vector2 cameraOffset = Vector2.zero;
    public bool followX = true;
    public bool followY = true;

    private Vector3 velocity = Vector3.zero;
    private Camera mainCamera;

    private void Start()
    {
        mainCamera = GetComponent<Camera>();
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (target == null)
            Debug.LogWarning("Camera2DFollow: 没有设置目标对象，请在Inspector中分配玩家对象");
    }

    private void Update()
    {
        if (updateMode == UpdateMode.Update)
            FollowTarget();
    }

    private void FixedUpdate()
    {
        if (updateMode == UpdateMode.FixedUpdate)
            FollowTarget();
    }

    private void LateUpdate()
    {
        if (updateMode == UpdateMode.LateUpdate)
            FollowTarget();
    }

    private void FollowTarget()
    {
        if (target == null) return;

        // None 模式不做任何处理，保持相机位置稳定
        if (followMode == FollowMode.None)
            return;

        Vector3 targetPosition = GetTargetPosition();
        Vector3 newPosition = transform.position;

        switch (followMode)
        {
            case FollowMode.Simple:
                newPosition = SimpleFollow(targetPosition);
                break;

            case FollowMode.Lerp:
                newPosition = LerpFollow(targetPosition);
                break;

            case FollowMode.Smoothing:
                newPosition = SmoothingFollow(targetPosition);
                break;

            case FollowMode.DeadZone:
                newPosition = DeadZoneFollow(targetPosition);
                break;
        }

        // 应用位置限制
        if (!followX) newPosition.x = transform.position.x;
        if (!followY) newPosition.y = transform.position.y;
        newPosition.z = transform.position.z; // 保持Z轴不变

        transform.position = newPosition;
    }

    private Vector3 GetTargetPosition()
    {
        Vector3 targetPos = target.position;
        targetPos.x += cameraOffset.x;
        targetPos.y += cameraOffset.y;
        targetPos.z = transform.position.z; // 保持Z轴为相机原始位置
        return targetPos;
    }

    private Vector3 LerpFollow(Vector3 targetPosition)
    {
        return Vector3.Lerp(transform.position, targetPosition, lerpSpeed * Time.deltaTime);
    }

    private Vector3 SmoothingFollow(Vector3 targetPosition)
    {
        Vector3 smoothedPosition = Vector3.SmoothDamp(
            transform.position,
            targetPosition,
            ref velocity,
            smoothingSpeed * Time.deltaTime
        );

        smoothedPosition.x += smoothingOffset.x;
        smoothedPosition.y += smoothingOffset.y;

        return smoothedPosition;
    }

    private Vector3 DeadZoneFollow(Vector3 targetPosition)
    {
        Vector3 currentPosition = transform.position;
        Vector3 delta = targetPosition - currentPosition;

        // 计算死区边界
        float deadZoneWidth = deadZoneSize.x;
        float deadZoneHeight = deadZoneSize.y;

        // 检查是否超出死区
        if (Mathf.Abs(delta.x) > deadZoneWidth / 2f)
        {
            currentPosition.x = targetPosition.x - Mathf.Sign(delta.x) * (deadZoneWidth / 2f) + deadZoneOffset.x;
        }

        if (Mathf.Abs(delta.y) > deadZoneHeight / 2f)
        {
            currentPosition.y = targetPosition.y - Mathf.Sign(delta.y) * (deadZoneHeight / 2f) + deadZoneOffset.y;
        }

        return currentPosition;
    }

    private Vector3 SimpleFollow(Vector3 targetPosition)
    {
        return targetPosition;
    }

    // 在Scene视图中绘制调试信息
    private void OnDrawGizmosSelected()
    {
        if (followMode == FollowMode.DeadZone && target != null)
        {
            Gizmos.color = Color.yellow;
            Vector3 center = transform.position;
            center.x += deadZoneOffset.x;
            center.y += deadZoneOffset.y;
            Gizmos.DrawWireCube(center, new Vector3(deadZoneSize.x, deadZoneSize.y, 0.1f));
        }
    }

    // 公共方法用于切换
    public void SetFollowMode(FollowMode mode) => followMode = mode;
    public void SetTarget(Transform newTarget) => target = newTarget;
    public void SetCameraOffset(Vector2 offset) => cameraOffset = offset;
    public void SetUpdateMode(UpdateMode mode) => updateMode = mode;
}
