using UnityEngine;

namespace SnowVillage
{
    /// <summary>기억을 되찾으면 창문과 전구에 불이 켜지고 굴뚝에 연기가 오른다.</summary>
    public class House : MonoBehaviour
    {
        public GameObject lit, unlit; public Light windowLight; public ParticleSystem smoke;
        public void SetLit(bool on)
        {
            lit.SetActive(on); unlit.SetActive(!on);
            if (windowLight) windowLight.enabled = on;
            if (smoke) { if (on && !smoke.isPlaying) smoke.Play(); else if (!on && smoke.isPlaying) smoke.Stop(); }
        }
    }
}
