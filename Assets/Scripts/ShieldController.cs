using UnityEngine;
using System;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Rigidbody2D))]
public class ShieldController : MonoBehaviour
{
    // NOVO: Torna o escudo acessível de qualquer lugar sem precisar arrastar no Inspector!
    public static ShieldController Instance { get; private set; }

    [Header("Dependencies")]
    [SerializeField] private Rigidbody2D _rb;
    [SerializeField] private ShieldVisuals _visuals;

    [Header("Lane Settings")]
    [SerializeField] private float[] _lanePositionsX = { -2.5f, 0f, 2.5f };
    [SerializeField] private float _snapSpeed = 40f;

    private int _currentLaneIndex = 1;
    private float _targetX;

    public bool IsLocked = false;
    public int AllowedLane = -1;

    public static event Action<int> OnShieldMovedToLane;

    // Trilha onde o Pajé está (para onde ele está indo, se estiver deslizando)
    public float CurrentLaneX => _lanePositionsX[_currentLaneIndex];

    private void Awake()
    {
        Instance = this; // O escudo se anuncia para o jogo

        _rb.isKinematic = true;
        _targetX = _lanePositionsX[_currentLaneIndex];
        _rb.position = new Vector2(_targetX, _rb.position.y);

        // SUPER TRAVA: Se o tutorial não foi feito, ele já nasce blindado!
        if (SaveManager.Instance.dados.TutorialCompleted == 0)
        {
            IsLocked = true;
            AllowedLane = -1;
        }
    }

    private void Update()
    {
        HandleInput();
    }

    private void FixedUpdate()
    {
        float step = _snapSpeed * Time.fixedDeltaTime;
        Vector2 newPos = Vector2.MoveTowards(_rb.position, new Vector2(_targetX, _rb.position.y), step);
        _rb.MovePosition(newPos);

        float velocityX = (newPos.x - _rb.position.x) / Time.fixedDeltaTime;
        _visuals.UpdateMovementTilt(velocityX);
    }

    private void HandleInput()
    {
        if (IsLocked) return; // Se estiver trancado, o código morre aqui.

        bool tapLeft = false;
        bool tapRight = false;

        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.fingerId)) return;

            if (touch.phase == TouchPhase.Began)
            {
                if (touch.position.x < Screen.width / 2f) tapLeft = true;
                else tapRight = true;
            }
        }
        else if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            if (Input.mousePosition.x < Screen.width / 2f) tapLeft = true;
            else tapRight = true;
        }

        if (tapLeft && _currentLaneIndex > 0)
        {
            int nextLane = _currentLaneIndex - 1;
            if (AllowedLane != -1 && nextLane != AllowedLane) return;

            _currentLaneIndex = nextLane;
            _targetX = _lanePositionsX[_currentLaneIndex];
            NotifyTutorial(_currentLaneIndex);
        }
        else if (tapRight && _currentLaneIndex < _lanePositionsX.Length - 1)
        {
            int nextLane = _currentLaneIndex + 1;
            if (AllowedLane != -1 && nextLane != AllowedLane) return;

            _currentLaneIndex = nextLane;
            _targetX = _lanePositionsX[_currentLaneIndex];
            NotifyTutorial(_currentLaneIndex);
        }
    }

    private void NotifyTutorial(int targetLane)
    {
        OnShieldMovedToLane?.Invoke(targetLane);
    }

    public void PlayBlockFeedback()
    {
        if (_visuals != null) _visuals.PlayBlockFeedback();
    }
}