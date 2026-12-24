using UnityEngine;

namespace SnowVillage
{
    /// <summary>밀어서 옮길 수 없는 광장의 큰 트리.</summary>
    public class BigTree : MonoBehaviour
    {
        [Tooltip("아래에서 위 순서. 마지막은 꼭대기 별")] public GameObject[] lit, unlit;
        public Light glow; public float brightness = 42f;
        public void SetLit(float t)
        {
            int n = Mathf.RoundToInt(lit.Length * Mathf.Clamp01(t));
            for (int i = 0; i < lit.Length; i++) { lit[i].SetActive(i < n); unlit[i].SetActive(i >= n); }
            glow.intensity = t * brightness; glow.enabled = t > .01f;
        }
    }
}
