using UnityEngine;

namespace SnowVillage
{
    /// <summary>스노우볼 속 장치의 공통 틀. 기차, 난로, 얼음, 보스가 모두 이걸 물려받는다.</summary>
    public abstract class StagePart : MonoBehaviour
    {
        protected StageMap map; protected Snowball ball;
        public virtual void Init(StageMap m, Snowball b) { map = m; ball = b; }
        public virtual void Tick(float dt) { }
        /// <param name="big">true면 대흔들기, false면 가볍게 톡.</param>
        public virtual void OnShake(bool big, Vector3 dir, Vector3 from) { }
        protected float FlatDistance(Vector3 p) { var d = ball.transform.position - p; d.y = 0; return d.magnitude; }
    }
}
