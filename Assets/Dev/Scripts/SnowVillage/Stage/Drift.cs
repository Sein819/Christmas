using UnityEngine;

namespace SnowVillage
{
    /// <summary>두 자리를 천천히 오간다. 움직이는 그림자를 만드는 소품에 쓴다.</summary>
    public class Drift : MonoBehaviour
    {
        [Tooltip("처음 자리에서 여기까지 오간다")] public Vector3 move = new Vector3(0, 0, 14); public float time = 7f, rest = 1.6f; [Tooltip("가는 쪽을 바라본다")] public bool turn; public float bob;
        Vector3 home; float t; Quaternion face;
        void Start() { home = transform.localPosition; face = transform.localRotation; }
        void Update()
        {
            t += Time.deltaTime; float all = time + rest, u = Mathf.Repeat(t, all * 2f); bool back = u > all; float go = Mathf.Clamp01((back ? u - all : u) / time), k = Mathf.SmoothStep(0, 1, back ? 1f - go : go); bool moving = go < 1f;
            transform.localPosition = home + move * k + Vector3.up * (moving ? Mathf.Abs(Mathf.Sin(t * 5f)) * bob : 0f); if (turn) { bool away = back ? go >= 1f : go < 1f; transform.localRotation = Quaternion.RotateTowards(transform.localRotation, face * Quaternion.Euler(0, away ? 0 : 180, 0), 150f * Time.deltaTime); }
        }
    }
}
