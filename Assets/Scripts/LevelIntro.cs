using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

public class LevelIntro : MonoBehaviour
{
    [SerializeField] private PlayableDirector _director;
    [SerializeField] private Camera _cinematicCamera;
    [SerializeField] private Camera _gameplayCamera;
    [SerializeField] private LevelUI _levelUI;

    private void Start()
    {
        _levelUI.BeginIntro();
        _gameplayCamera.gameObject.SetActive(false);
        _cinematicCamera.gameObject.SetActive(true);
        _director.stopped += RestoreGameplay;
        _director.Play();
    }

    private void Update()
    {
        if (Keyboard.current?.enterKey.wasPressedThisFrame == true)
        {
            _director.Stop();
        }
    }

    private void OnDisable()
    {
        _director.stopped -= RestoreGameplay;
    }

    private void RestoreGameplay(PlayableDirector director)
    {
        _cinematicCamera.gameObject.SetActive(false);
        _gameplayCamera.gameObject.SetActive(true);
        _levelUI.EndIntro();
        enabled = false;
    }
}
