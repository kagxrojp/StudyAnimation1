using UnityEngine;

public class FinishTrigger : MonoBehaviour
{
    [SerializeField] private LevelUI _levelUI;

    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent<FirstPersonController>(out _))
        {
            _levelUI.FinishLevel();
        }
    }
}
