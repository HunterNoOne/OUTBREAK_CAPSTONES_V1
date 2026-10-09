using UnityEngine;

namespace OUTBREAK.Game
{
    // Local presentation only. Particle collision never decides gameplay hits.
    public sealed class InfectedVfxInstance : MonoBehaviour
    {
        private ParticleSystem[] _particles;
        private float _removeAt = float.PositiveInfinity;
        private bool _stopping;

        public static InfectedVfxInstance Spawn(GameObject prefab, Vector3 position,
            Quaternion rotation, Transform parent = null, bool oneShot = false)
        {
            if (prefab == null) return null;
            GameObject root = Instantiate(prefab, position, rotation, parent);
            InfectedVfxInstance effect = root.GetComponent<InfectedVfxInstance>();
            if (effect == null) effect = root.AddComponent<InfectedVfxInstance>();
            // Prefabs stay at world scale 1 even when the model's bone scale is 0.01.
            if (parent != null)
            {
                Vector3 scale = parent.lossyScale;
                root.transform.localScale = new Vector3(SafeScale(scale.x), SafeScale(scale.y), SafeScale(scale.z));
            }
            effect._particles = root.GetComponentsInChildren<ParticleSystem>(true);
            float lifetime = 0f;
            foreach (ParticleSystem particles in effect._particles)
            {
                var main = particles.main;
                lifetime = Mathf.Max(lifetime, main.duration + main.startLifetime.constantMax + main.startDelay.constantMax);
                particles.Play(false);
            }
            if (oneShot) effect._removeAt = Time.time + Mathf.Max(0.5f, lifetime + 0.2f);
            return effect;
        }

        private static float SafeScale(float scale) => 1f / Mathf.Max(0.00001f, Mathf.Abs(scale));

        public void SimulateAge(float age)
        {
            if (_particles == null || age <= 0f) return;
            foreach (ParticleSystem particles in _particles)
            {
                particles.Simulate(age, false, true);
                if (!particles.main.loop && age >= particles.main.duration)
                {
                    var emission = particles.emission;
                    emission.enabled = false;
                }
                particles.Play(false);
            }
        }

        public void StopAndRelease()
        {
            if (_stopping) return;
            _stopping = true;
            transform.SetParent(null, true);
            float lifetime = 0.1f;
            if (_particles != null)
                foreach (ParticleSystem particles in _particles)
                {
                    if (particles == null) continue;
                    lifetime = Mathf.Max(lifetime, particles.main.startLifetime.constantMax);
                    particles.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                }
            _removeAt = Time.time + lifetime + 0.1f;
        }

        private void Update()
        {
            if (Time.time >= _removeAt) Destroy(gameObject);
        }
    }
}
