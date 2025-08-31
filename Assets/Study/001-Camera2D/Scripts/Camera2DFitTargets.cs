using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 将多个2D目标点包含在相机视野内：
/// - 公有列表接收任意数量的Transform目标
/// - 自动计算中心点与所需orthographicSize
/// - 支持移动与缩放的平滑过渡
/// - 独立实现，不依赖其他脚本
/// 使用方式：把脚本挂在正交相机上，并在Inspector中填入targets列表。
/// </summary>
[DisallowMultipleComponent]
public class Camera2DFitTargets : MonoBehaviour
{
    public enum UpdatePhase
    {
        Update,
        FixedUpdate,
        LateUpdate
    }

    [Header("Targets")]
    [Tooltip("需要被相机全部包含的2D目标（仅使用其世界坐标x,y）。可为空项，运行时会自动忽略null/未激活的对象。")]
    public List<Transform> targets = new List<Transform>();

    [Header("Framing")]
    [Tooltip("边缘留白（世界单位）。")]
    public float padding = 2f;
    [Tooltip("相机最小orthographicSize（世界单位）。")]
    public float minSize = 3f;
    [Tooltip("相机最大orthographicSize（世界单位）。设置为0或负数表示不限制上限。")]
    public float maxSize = 0f;

    [Header("Smoothing")]
    [Tooltip("相机位置平滑时间（秒）。数值越大越顺滑但更慢。")]
    public float moveSmoothTime = 0.2f;
    [Tooltip("相机缩放平滑时间（秒）。数值越大越顺滑但更慢。")]
    public float zoomSmoothTime = 0.2f;

    [Header("Options")]
    [Tooltip("在没有目标时是否保持当前位置与尺寸（否则会逐步回到默认大小）。")]
    public bool holdWhenNoTargets = true;

    [Tooltip("选择在何时更新相机（Update/FixedUpdate/LateUpdate）。")]
    public UpdatePhase updatePhase = UpdatePhase.LateUpdate;

    Camera _cam;
    Vector3 _moveVelocity; // SmoothDamp用
    float _zoomVelocity;   // SmoothDamp用

    void Awake()
    {
        _cam = GetComponent<Camera>();
        if (_cam == null)
        {
            Debug.LogError("Camera2DFitTargets 需要挂在Camera对象上。");
            enabled = false;
            return;
        }

        if (!_cam.orthographic)
        {
            Debug.LogWarning("Camera2DFitTargets 适用于2D正交相机，已自动切换为Orthographic。");
            _cam.orthographic = true;
        }
    }

    void Update()
    {
        if (updatePhase == UpdatePhase.Update)
            Step();
    }

    void FixedUpdate()
    {
        if (updatePhase == UpdatePhase.FixedUpdate)
            Step();
    }

    void LateUpdate()
    {
        if (updatePhase == UpdatePhase.LateUpdate)
            Step();
    }

    void Step()
    {
        // 收集有效目标（忽略null与未激活）
        List<Transform> valid = GetValidTargets();
        if (valid.Count == 0)
        {
            if (!holdWhenNoTargets)
            {
                // 可选：缓慢回到minSize
                float targetSize = Mathf.Max(0.01f, minSize);
                _cam.orthographicSize = Mathf.SmoothDamp(
                    _cam.orthographicSize,
                    targetSize,
                    ref _zoomVelocity,
                    Mathf.Max(0.01f, zoomSmoothTime)
                );
            }
            return;
        }

        // 计算包围盒
        Bounds bounds = new Bounds(valid[0].position, Vector3.zero);
        for (int i = 1; i < valid.Count; i++)
        {
            bounds.Encapsulate(valid[i].position);
        }

        // 目标相机位置（保持当前z）
        Vector3 desiredPos = bounds.center;
        desiredPos.z = transform.position.z;

        // 计算所需正交尺寸（考虑宽高比与留白）
        float halfHeightNeeded = bounds.extents.y;
        float halfWidthNeeded = bounds.extents.x;

        // 将水平需求转换到竖直尺寸上（orthographicSize是半高）
        float sizeFromWidth = (halfWidthNeeded / Mathf.Max(0.0001f, _cam.aspect));
        float desiredSize = Mathf.Max(halfHeightNeeded, sizeFromWidth);
        desiredSize += Mathf.Max(0f, padding);
        desiredSize = Mathf.Max(desiredSize, Mathf.Max(0.01f, minSize));
        if (maxSize > 0f)
            desiredSize = Mathf.Min(desiredSize, maxSize);

        // 平滑移动
        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPos,
            ref _moveVelocity,
            Mathf.Max(0.01f, moveSmoothTime)
        );

        // 平滑缩放
        _cam.orthographicSize = Mathf.SmoothDamp(
            _cam.orthographicSize,
            desiredSize,
            ref _zoomVelocity,
            Mathf.Max(0.01f, zoomSmoothTime)
        );
    }

    List<Transform> GetValidTargets()
    {
        if (targets == null || targets.Count == 0)
            return s_Empty;

        s_Buffer.Clear();
        for (int i = 0; i < targets.Count; i++)
        {
            Transform t = targets[i];
            if (t == null) continue;
            if (!t.gameObject.activeInHierarchy) continue;
            s_Buffer.Add(t);
        }
        return s_Buffer;
    }

    // 复用临时列表，避免分配
    static readonly List<Transform> s_Empty = new List<Transform>(0);
    static readonly List<Transform> s_Buffer = new List<Transform>(16);
}
