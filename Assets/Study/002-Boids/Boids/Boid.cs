using UnityEngine;

namespace Study.Boids
{
    /// <summary>
    /// 单个 Boid 个体，负责保存速度、提供初始化与访问器。
    /// 逻辑由 BoidManager 统一更新。
    /// </summary>
    [DisallowMultipleComponent]
    public class Boid : MonoBehaviour
    {
        [HideInInspector]
        public Vector3 Velocity;

        /// <summary>
        /// 初始化个体速度。
        /// </summary>
        public void Init(Vector3 initialVelocity)
        {
            Velocity = initialVelocity;
            if (Velocity.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(Velocity.normalized, Vector3.up);
            }
        }
    }
}
