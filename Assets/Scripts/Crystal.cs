using UnityEngine;

public class Crystal : MonoBehaviour
{
    [SerializeField] private ParticleSystem _pickupEffect;

    private bool _collected;

    private void OnTriggerEnter(Collider other)
    {
        if (_collected || !other.TryGetComponent<Collector>(out var collector))
        {
            return;
        }

        _collected = true;
        collector.AddCrystal();
        if (_pickupEffect != null)
        {
            Instantiate(_pickupEffect, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}
