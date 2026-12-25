using UnityEngine;

namespace SnowVillage
{
    /// <summary>대왕 물고기가 꼬리로 바닥을 치면 퍼져 나가는 얼음 파도. 톡 뛰어넘거나 낮은 틈으로 피한다.</summary>
    public class IceWave : MonoBehaviour
    {
        public Transform[] spikes; public float speed = 10.5f, reach = 27f;
        float r = 2.5f, gap, gapHalf; bool hit; Snowball ball;
        public void Launch(Snowball b, float start, float gapWidth, Vector3 toBall)
        {   // 틈은 눈덩이 바로 앞이 아니라 조금 옆에 생긴다
            ball = b; r = start; gapHalf = gapWidth * .5f; gap = Mathf.Atan2(toBall.x, toBall.z) * Mathf.Rad2Deg + Random.Range(38f, 70f) * (Random.value < .5f ? -1 : 1); Move();
        }
        void Move()
        {
            float grow = Mathf.Clamp01((r - 2f) / 3f) * Mathf.Clamp01((reach - r) / 4f);
            for (int i = 0; i < spikes.Length; i++)
            {
                float a = i * 360f / spikes.Length; bool low = Mathf.Abs(Mathf.DeltaAngle(a, gap)) < gapHalf; var q = Quaternion.Euler(0, a, 0);
                spikes[i].localPosition = q * Vector3.forward * r; spikes[i].localRotation = q * Quaternion.Euler(24f, 0, 0); spikes[i].localScale = new Vector3(1f + r * .05f, low ? .12f : 1f + .15f * Mathf.Sin(Time.time * 20f + i), 1f) * grow;
            }
        }
        void Update()
        {
            var gm = Game.I; if (!gm || gm.Phase != Phase.Boss) { Destroy(gameObject); return; }
            if (!gm.WorldLive) return;
            r += speed * Time.deltaTime; Move(); if (r > reach) { Destroy(gameObject); return; }
            var d = ball.Flat - transform.position; d.y = 0;
            if (hit || Mathf.Abs(d.magnitude - r) > .55f + ball.Radius * .35f || ball.Pos.y > ball.Radius + .55f) return;
            if (Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, gap)) < gapHalf) return;
            if (ball.Hit(.8f, d.normalized * 9f + Vector3.up * 8f, 4, "얼음 파도!")) hit = true;
        }
    }
}
