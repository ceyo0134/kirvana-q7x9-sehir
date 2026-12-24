using UnityEngine;

namespace Kirvana
{
    /// <summary>Arac carpinca devrilen nesne (lamba, koni). Baslangicta tetikleyici collider.</summary>
    public class Breakable : MonoBehaviour
    {
        public float mass = 40f;
        public bool broken;
        float brokenAt;

        void Awake() { enabled = false; }   // yuzlerce saglam esya bos yere her kare Update calistirmasin (carpma yine algilanir)

        void OnTriggerEnter(Collider other)
        {
            if (broken) return;
            Rigidbody orb = other.attachedRigidbody;
            if (orb == null || orb.isKinematic) return;
            Vehicle v = orb.GetComponent<Vehicle>();
            if (v == null) return;
            float sp = orb.velocity.magnitude;
            if (sp < 2.5f) return;
            Break(orb.velocity, v);
        }

        public void Break(Vector3 vel, Vehicle by)
        {
            broken = true;
            enabled = true;
            brokenAt = Time.time;
            if (Gece.I != null) Gece.I.LambaSondur(transform);
            Collider c = GetComponent<Collider>();
            if (c != null) c.isTrigger = false;
            Rigidbody rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.velocity = vel * 0.8f + Vector3.up * 2.5f;
            rb.angularVelocity = new Vector3(Random.Range(-3f, 3f), Random.Range(-1f, 1f), Random.Range(-3f, 3f));
            if (by != null)
            {
                Rigidbody brb = by.rb;
                brb.velocity *= 0.93f;
                Sfx.Play(Sfx.crash, transform.position, 0.5f);
            }
        }

        void Update()
        {
            if (broken && Time.time - brokenAt > 40f)
            {
                Vector3 p = Game.I != null ? Game.I.PlayerPos : Vector3.zero;
                if (Util.FlatDist(p, transform.position) > 90f) Destroy(gameObject);
            }
        }
    }
}
