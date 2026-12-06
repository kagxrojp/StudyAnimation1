using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LevelUI : MonoBehaviour
{
    [SerializeField] private FirstPersonController _player;
    [SerializeField] private Collector _collector;
    [SerializeField] private Text _crystalCounter;
    [SerializeField] private Text _timer;
    [SerializeField] private GameObject _pausePanel;
    [SerializeField] private GameObject _finishPanel;
    [SerializeField] private Text _finishTime;

    private enum State { Playing, Intro, Paused, Finished }

    private State _state;
    private int _displayedCrystals = -1;
    private float _elapsed;

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame != true)
        {
            return;
        }

        if (_state == State.Playing)
        {
            _state = State.Paused;
            SetGameplayActive(false);
            _pausePanel.SetActive(true);
        }
        else if (_state == State.Paused)
        {
            Resume();
        }
    }

    private void LateUpdate()
    {
        if (_displayedCrystals != _collector.CrystalCount)
        {
            _displayedCrystals = _collector.CrystalCount;
            _crystalCounter.text = $"◆  Кристаллы: {_displayedCrystals}";
        }

        if (_state == State.Playing)
        {
            _elapsed += Time.deltaTime;
            _timer.text = $"Время: {FormatTime(_elapsed)}";
        }
    }

    public void BeginIntro()
    {
        _state = State.Intro;
        _player.enabled = false;
        GetComponent<Canvas>().enabled = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void EndIntro()
    {
        if (_state != State.Intro)
        {
            return;
        }

        _state = State.Playing;
        GetComponent<Canvas>().enabled = true;
        SetGameplayActive(true);
    }

    public void Resume()
    {
        if (_state != State.Paused)
        {
            return;
        }

        _pausePanel.SetActive(false);
        _state = State.Playing;
        SetGameplayActive(true);
    }

    public void FinishLevel()
    {
        if (_state != State.Playing)
        {
            return;
        }

        string time = FormatTime(_elapsed);
        _timer.text = $"Время: {time}";
        _finishTime.text = $"Время прохождения: {time}";
        _state = State.Finished;
        SetGameplayActive(false);
        _finishPanel.SetActive(true);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    private void SetGameplayActive(bool active)
    {
        Time.timeScale = active ? 1f : 0f;
        _player.enabled = active;
        Cursor.lockState = active ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !active;
    }

    private static string FormatTime(float seconds)
    {
        int centiseconds = Mathf.FloorToInt(seconds * 100f);
        return $"{centiseconds / 6000:00}:{centiseconds / 100 % 60:00}.{centiseconds % 100:00}";
    }
}
