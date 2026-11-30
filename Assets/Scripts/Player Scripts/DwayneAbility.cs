using UnityEngine;

public class DwayneAbility : MonoBehaviour
{
    private float _climbSpeed = 4f; // Climbing speed
    private Collider2D _climbableWall;
    private Rigidbody2D _rigidbody;
    private float _gravityScale;
    private bool _isClimbActive;

    private float _poundSpeed = 30f;
    private bool _isPoundActive = false;
    private bool _isGrounded;
    private Player2DController playerScript;

    public bool IsClimbActive => _isClimbActive;
    public bool IsPoundActive => _isPoundActive;

    private void Start()
    {
        _rigidbody = GetComponent<Rigidbody2D>();
        _gravityScale = _rigidbody.gravityScale; // Save gravity so it can be restored when climbing ends
        playerScript = GetComponent<Player2DController>();
    }

    private void FixedUpdate()
    {
        _isGrounded = playerScript.isGrounded;

        if (_isPoundActive && _isGrounded) // Check if the player has touched the ground
        {
            ResetPound();
        }

        if (!_isClimbActive)
        {
            return;
        }

        if (!GameManager.allowMovement)
        {
            _rigidbody.linearVelocity = Vector2.zero;
            return;
        }

        // The Vertical axis maps to W/S
        float climbDirection = Input.GetAxisRaw("Vertical");
        _rigidbody.linearVelocity = new Vector2(0f, climbDirection * _climbSpeed);
    }

    #region Collision Handlers
    private void OnCollisionEnter2D(Collision2D collision)
    {
        UpdateWallContact(collision);

        //When pounding, break poundable objects
        if (_isPoundActive && collision.gameObject.CompareTag("poundable"))
        {
            Debug.Log("Pounding!");
            Destroy(collision.gameObject);
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        UpdateWallContact(collision);
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.collider == _climbableWall)
        {
            ClearClimbableWall();
        }
    }
    #endregion

    #region Climb Logic
    public void ActivateClimb()
    {
        // Pressing F again releases climb
        if (_isClimbActive)
        {
            ResetClimb();
            return;
        }

        // Only start climbing while touching a wall
        if (_climbableWall == null)
        {
            return;
        }

        _isClimbActive = true;
        _rigidbody.gravityScale = 0f;
        _rigidbody.linearVelocity = Vector2.zero;
    }

    private void UpdateWallContact(Collision2D collision)
    {
        // Pushable objects and buttons are not climbable
        if (collision.gameObject.CompareTag("pushable") || collision.gameObject.CompareTag("button"))
        {
            if (collision.collider == _climbableWall)
            {
                ClearClimbableWall();
            }

            return;
        }

        // A horizontal contact normal means the player is touching a wall
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (Mathf.Abs(collision.GetContact(i).normal.x) > 0.5f)
            {
                _climbableWall = collision.collider;
                return;
            }
        }

        if (collision.collider == _climbableWall)
        {
            ClearClimbableWall();
        }
    }

    private void ClearClimbableWall()
    {
        _climbableWall = null;
        if (_isClimbActive)
        {
            ResetClimb();
        }
    }

    private void ResetClimb()
    {
        _isClimbActive = false;
        _rigidbody.gravityScale = _gravityScale;
        _rigidbody.linearVelocity = new Vector2(_rigidbody.linearVelocity.x, 0f);
    }
    #endregion

    #region Ground Pound Logic
    public void ActivatePound()
    {
        if (_isPoundActive || _isGrounded)
        {
            return;
        }

        Vector2 dashDirection = Vector2.down;
        _rigidbody.linearVelocity = new Vector2(_rigidbody.linearVelocity.x, dashDirection.y * _poundSpeed);
        _isPoundActive = true; // Pounding commence
    }

    private void ResetPound()
    {
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        rb.linearVelocity = new Vector2(_rigidbody.linearVelocity.x, 0f);
        _isPoundActive = false; // Dash ended
    }
    #endregion
}
