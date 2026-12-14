using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Utilities;

public class SaveResetCheat : MonoBehaviour
{
    static readonly Key[] Sequence =
    {
        Key.P, Key.H, Key.O, Key.B, Key.I, Key.A
    };

    // w i n, same timeout as the wipe
    static readonly Key[] WinSequence =
    {
        Key.W, Key.I, Key.N
    };

    [SerializeField] SaveSystem save;
    [SerializeField] ClickerHud hud;
    [SerializeField] float keyTimeout = 1.5f;
    [SerializeField] int touchFingers = 3;
    [SerializeField] float touchHoldSeconds = 2f;

    int _index;
    float _lastKeyTime;
    int _winIndex;
    float _lastWinKeyTime;
    float _touchStart = -1f;
    float _cooldownUntil;
    ClickerGame _game;

    void Awake()
    {
        if (save == null)
            save = GetComponent<SaveSystem>();
        if (hud == null)
            hud = GetComponentInChildren<ClickerHud>(true);
        if (_game == null)
            _game = GetComponent<ClickerGame>();
    }

    void Update()
    {
        PollKeyboard();
        PollTouchHold();
    }

    void PollKeyboard()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null)
            return;

        PollSequence(kb, Sequence, ref _index, ref _lastKeyTime, Wipe);
        PollSequence(kb, WinSequence, ref _winIndex, ref _lastWinKeyTime, GrantWin);
    }

    void PollSequence(Keyboard kb, Key[] sequence, ref int index, ref float lastKeyTime, System.Action onDone)
    {
        if (sequence == null || sequence.Length == 0)
            return;

        if (index > 0 && Time.unscaledTime - lastKeyTime > keyTimeout)
            index = 0;

        KeyControl want = Control(kb, sequence[index]);
        if (want != null && want.wasPressedThisFrame)
        {
            index++;
            lastKeyTime = Time.unscaledTime;
            if (index >= sequence.Length)
            {
                index = 0;
                onDone();
            }

            return;
        }

        for (int i = 0; i < sequence.Length; i++)
        {
            KeyControl control = Control(kb, sequence[i]);
            if (control != null && control.wasPressedThisFrame)
            {
                index = 0;
                return;
            }
        }
    }

    static KeyControl Control(Keyboard kb, Key key)
    {
        int index = (int)key - 1;
        if (index < 0 || index >= kb.allKeys.Count)
            return null;
        return kb[key];
    }

    void PollTouchHold()
    {
        if (touchFingers <= 0 || touchHoldSeconds <= 0f)
            return;

        Touchscreen ts = Touchscreen.current;
        if (ts == null)
            return;

        int held = 0;
        ReadOnlyArray<TouchControl> touches = ts.touches;
        for (int i = 0; i < touches.Count; i++)
        {
            if (touches[i].press.isPressed)
                held++;
        }

        if (held < touchFingers)
        {
            _touchStart = -1f;
            return;
        }

        if (_touchStart < 0f)
            _touchStart = Time.unscaledTime;
        else if (Time.unscaledTime - _touchStart >= touchHoldSeconds)
        {
            _touchStart = -1f;
            Wipe();
        }
    }

    void Wipe()
    {
        if (Time.unscaledTime < _cooldownUntil)
            return;

        _cooldownUntil = Time.unscaledTime + 2f;
        if (save != null)
            save.ResetProgress();
        if (hud != null)
            hud.ShowToast("Save cleared", new Color(0.86f, 0.74f, 0.42f), 2.2f);
    }

    void GrantWin()
    {
        if (_game == null)
            _game = GetComponent<ClickerGame>();
        if (_game == null || _game.GrantNonSecretPhobias() <= 0)
            return;

        if (hud != null)
            hud.ShowToast("1 of each phobia", new Color(0.86f, 0.74f, 0.42f), 2.2f);
    }
}
