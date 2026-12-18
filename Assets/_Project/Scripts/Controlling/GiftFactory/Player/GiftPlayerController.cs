using TMPro;
using UnityEngine;

public class GiftPlayerController : PlayerObject
{
    [SerializeField] private Rigidbody _rigidbody;
    [SerializeField] private Transform _model;
    [SerializeField] private float _moveSpeed = 5f;

    [SerializeField] private Transform _handsPivot;
    [SerializeField] private Transform _giftPoint;
    [SerializeField] private LayerMask _giftMask;
    [SerializeField] private float _pickupRadius;
    [SerializeField] private float _handsMoveRadius = 0.35f;
    [SerializeField] private float _handsSpreadDistance = 0.35f;
    [SerializeField] private float _handsCollapseDistance = 0.05f;
    [SerializeField] private float _handsSpreadSpeed = 12f;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _scoreText;
    private Quaternion _camRot;
    private bool _hasHandsTouch;
    private PlayerArms _playerArms;
    private float _spreadProgress;

    public Gift Gift { get; set; }

    public IPlayerInput PlayerInput => _playerInput;

    public float Score
    {
        set
        {
            _scoreText.text = Mathf.Round(value).ToString();
        }
    }

    protected override void Start()
    {
        _camRot = Quaternion.Euler(0, Camera.main.transform.eulerAngles.y, 0);
        _playerArms = _playerView.GetComponentInChildren<PlayerArms>(true);
    }

    public void Initialize(IPlayerInput playerInput)
    {
        _playerInput = playerInput;
        _playerIndex = _playerInput.Index;

        _playerView.SetIndex(_playerIndex);
        _playerView.SetName(playerInput.Name);
        _nameText.text = playerInput.Name;
    }

    protected override void HandleUpdate()
    {
        HandleHands();
    }

    private void FixedUpdate()
    {
        if (!_playerInput.IsReady)
        {
            return;
        }

        Vector3 direction = Vector3.ClampMagnitude(new Vector3(_playerInput.Move.x, 0f, _playerInput.Move.y), 1);

        _rigidbody.linearVelocity = _camRot * direction * _moveSpeed * Time.fixedDeltaTime;
        if (direction != Vector3.zero)
        {
            _model.forward = Vector3.Slerp(_model.forward, _rigidbody.linearVelocity, 100 * Time.fixedDeltaTime);
        }

        _playerView.Animator.SetBool("IsRunning", direction != Vector3.zero);
    }

    private void HandleHands()
    {
        Vector3 vector = Vector3.ClampMagnitude(_playerInput.Hands, 1f);
        bool isHandsPressed = vector.sqrMagnitude > 0.05f;

        if (isHandsPressed && _handsPivot != null)
        {
            if (Gift != null)
            {
                Gift.Detach();
                Gift = null;
            }

            _hasHandsTouch = true;
        }
        else
        {
            if (_hasHandsTouch)
            {
                if (Gift == null)
                {
                    TryBringGift();
                }
            }

            _hasHandsTouch = false;
        }

        Vector3 handsDirection = Vector3.ClampMagnitude(new Vector3(vector.x, 0f, vector.y), 1f);
        Vector3 handsOffset = isHandsPressed ? _camRot * handsDirection * _handsMoveRadius : Vector3.down;

        float targetSpread = isHandsPressed ? 1f : 0f;
        _spreadProgress = Mathf.Lerp(_spreadProgress, targetSpread, 1f - Mathf.Exp(-_handsSpreadSpeed * Time.deltaTime));
        float spreadDistance = Mathf.Lerp(_handsCollapseDistance, _handsSpreadDistance, _spreadProgress);

        if (_playerArms != null)
        {
            Vector3 spreadAxis = _handsPivot != null ? _handsPivot.right : _model.right;
            _playerArms.SetHandsPose(handsOffset, spreadAxis, spreadDistance);
        }
    }

    private void TryBringGift()
    {
        Collider[] colliders = Physics.OverlapSphere(_giftPoint.position, _pickupRadius, _giftMask);
        Gift closestGift = null;
        float closestDistance = float.MaxValue;

        foreach (Collider collider in colliders)
        {
            float distance = (collider.gameObject.transform.position - _giftPoint.position).sqrMagnitude;
            if (distance < closestDistance)
            {
                closestDistance = distance;
                Gift g = collider.GetComponentInParent<Gift>();

                if (g != null && g.ColorIndex == _playerIndex)
                {
                    closestGift = collider.GetComponentInParent<Gift>();
                }
            }
        }

        if (closestGift != null)
        {
            //if (closestGift.ColorIndex != _playerIndex)
            //{
            //    closestGift.DestroyGift();
            //    return;
            //}

            Gift = closestGift;
            Gift.Bring(_giftPoint);
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.DrawWireSphere(_giftPoint.position, _pickupRadius);
    }
}
