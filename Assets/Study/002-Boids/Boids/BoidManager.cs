using System.Collections.Generic;
using UnityEngine;

namespace Study.Boids
{
    /// <summary>
    /// 基础 3D Boids 管理器：
    /// - 生成 N 个球体作为鱼（缩放 0.3,0.3,0.8）
    /// - 基本三大规则：分离、对齐、凝聚
    /// - 简单的定界（立方体范围）与阻尼
    /// - 使用 FixedUpdate 更新（物理友好）
    /// </summary>
    public class BoidManager : MonoBehaviour
    {
        [Header("Spawn")]
        public int boidCount = 200;
        public Vector3 areaCenter = Vector3.zero;
        public Vector3 areaSize = new Vector3(30, 15, 30);
        public int seed = 0;

        [Header("Speed")]
        public float minSpeed = 1.5f;
        public float maxSpeed = 6f;
        [Tooltip("转向灵敏度，越大越快对齐目标方向")]
        public float steerForce = 3.5f;
        [Tooltip("速度阻尼，0~1，数值越大衰减越明显")]
        [Range(0, 1)] public float damping = 0.02f;

        [Header("Neighborhood")]
        public float neighborRadius = 3.0f;
        public float separationRadius = 1.0f;
        [Range(0, 1)] public float separationWeight = 0.9f;
        [Range(0, 1)] public float alignmentWeight = 0.5f;
        [Range(0, 1)] public float cohesionWeight = 0.5f;

        [Header("Bounds")]
        public bool confineToBounds = true;
        public float boundsSteerWeight = 1.2f;

        [Header("Debug")] public bool drawBounds = true; 
        public bool drawNeighborGizmos = false;

        private readonly List<Boid> _boids = new();
        private System.Random _rng;

        void Start()
        {
            _rng = seed == 0 ? new System.Random() : new System.Random(seed);
            SpawnBoids();
        }

        void SpawnBoids()
        {
            var half = areaSize * 0.5f;
            for (int i = 0; i < boidCount; i++)
            {
                // 生成简单 Sphere 作为鱼
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = $"Boid_{i:D3}";
                go.transform.SetParent(transform);

                // 随机位置
                var pos = new Vector3(
                    areaCenter.x + RandomRange(-half.x, half.x),
                    areaCenter.y + RandomRange(-half.y, half.y),
                    areaCenter.z + RandomRange(-half.z, half.z)
                );
                go.transform.position = pos;

                // 鱼形拉伸：前进方向为 +Z
                go.transform.localScale = new Vector3(0.3f, 0.3f, 0.8f);

                // 添加 Boid 组件，设初始化速度
                var b = go.AddComponent<Boid>();
                Vector3 randomDir = RandomOnUnitSphere();
                float speed = Mathf.Lerp(minSpeed, maxSpeed, (float)_rng.NextDouble());
                b.Init(randomDir * speed);

                // 去掉碰撞（可选）
                var col = go.GetComponent<Collider>();
                if (col) col.enabled = false;

                _boids.Add(b);
            }
        }

        void FixedUpdate()
        {
            if (_boids.Count == 0) return;

            float dt = Time.fixedDeltaTime;

            // 朴素 O(N^2) 邻居搜索，先从最基础版本做起
            for (int i = 0; i < _boids.Count; i++)
            {
                var boid = _boids[i];
                var pos = boid.transform.position;
                var vel = boid.Velocity;

                Vector3 separation = Vector3.zero;
                Vector3 alignment = Vector3.zero;
                Vector3 cohesion = Vector3.zero;
                int neighborCount = 0;

                for (int j = 0; j < _boids.Count; j++)
                {
                    if (i == j) continue;
                    var other = _boids[j];
                    var delta = other.transform.position - pos;
                    float dist = delta.magnitude;
                    if (dist > neighborRadius) continue;
                    neighborCount++;

                    // 分离：远离过近的邻居
                    if (dist < separationRadius && dist > 1e-4f)
                    {
                        separation -= delta / dist; // 越近推力越大
                    }

                    // 对齐：平均速度方向
                    alignment += other.Velocity;

                    // 凝聚：平均位置
                    cohesion += other.transform.position;
                }

                Vector3 accel = Vector3.zero;
                if (neighborCount > 0)
                {
                    alignment /= neighborCount;
                    cohesion = (cohesion / neighborCount) - pos;

                    // 转向至期望方向（Steer towards desired velocities）
                    accel += separation.normalized * separationWeight;
                    accel += alignment.normalized * alignmentWeight;
                    accel += cohesion.normalized * cohesionWeight;
                }

                // 边界：将个体引导回范围
                if (confineToBounds)
                {
                    Vector3 steerToCenter = Vector3.zero;
                    Vector3 min = areaCenter - areaSize * 0.5f;
                    Vector3 max = areaCenter + areaSize * 0.5f;

                    if (pos.x < min.x) steerToCenter.x = 1;
                    else if (pos.x > max.x) steerToCenter.x = -1;
                    if (pos.y < min.y) steerToCenter.y = 1;
                    else if (pos.y > max.y) steerToCenter.y = -1;
                    if (pos.z < min.z) steerToCenter.z = 1;
                    else if (pos.z > max.z) steerToCenter.z = -1;

                    accel += steerToCenter.normalized * boundsSteerWeight;
                }

                // 应用转向与阻尼
                vel += accel * steerForce * dt;
                vel *= (1f - damping);

                // 限速
                float speedNow = vel.magnitude;
                float clamped = Mathf.Clamp(speedNow, minSpeed, maxSpeed);
                if (speedNow > 1e-4f)
                {
                    vel = vel / speedNow * clamped;
                }

                // 移动与朝向
                boid.transform.position = pos + vel * dt;
                if (vel.sqrMagnitude > 1e-6f)
                {
                    boid.transform.rotation = Quaternion.Slerp(
                        boid.transform.rotation,
                        Quaternion.LookRotation(vel.normalized, Vector3.up),
                        Mathf.Clamp01(steerForce * dt)
                    );
                }

                boid.Velocity = vel;
            }
        }

        void OnDrawGizmosSelected()
        {
            if (!drawBounds) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(areaCenter, areaSize);
        }

        void OnDrawGizmos()
        {
            if (!drawNeighborGizmos || _boids == null) return;
            Gizmos.color = new Color(1, 1, 1, 0.1f);
            foreach (var b in _boids)
            {
                if (!b) continue;
                Gizmos.DrawWireSphere(b.transform.position, neighborRadius);
            }
        }

        // --- Utils ---
        Vector3 RandomOnUnitSphere()
        {
            // 简单 Marsaglia 方法
            float u = (float)_rng.NextDouble() * 2f - 1f; // z
            float t = (float)_rng.NextDouble() * Mathf.PI * 2f; // theta
            float r = Mathf.Sqrt(1 - u * u);
            return new Vector3(r * Mathf.Cos(t), r * Mathf.Sin(t), u);
        }

        float RandomRange(float min, float max)
        {
            return Mathf.Lerp(min, max, (float)_rng.NextDouble());
        }
    }
}
