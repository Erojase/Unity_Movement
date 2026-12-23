using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMov : MonoBehaviour
{
    private GameObject m_player;
    private Camera m_camera;

    public Vector3 SpawnPoint = new Vector3(0, 5, 0);

    private CharacterController controller;
    public Vector3 moveDirection = Vector3.zero;

    public int sensitivity = 5;

    public float m_speed = 500.0F;
    public float jumpSpeed = 1.5F;
    public float gravity = 10.0F;

    [Space]
    [Space]
    [Space]

    public int jumpCount = 0;
    public bool jumping = false;
    private bool forceWalk = false;

    private bool crouched = false;
    private float m_baseSpeed;
    private float m_cameraX = 0f;

    // coyote time + jump buffer
    private float coyoteTimer = 0f;
    private float jumpBufferTimer = 0f;
    private bool wasGrounded = false;
    private const float COYOTE_TIME = 0.1f;
    private const float JUMP_BUFFER_TIME = 0.1f;

    // slide
    private bool sliding = false;
    private float slideTimer = 0f;
    private Vector3 slideDir;
    private const float SLIDE_DURATION = 0.6f;

    // Start is called before the first frame update
    void Start()
    {
        m_player = this.gameObject;
        m_camera = Camera.main;
        controller = GetComponent<CharacterController>();
        m_baseSpeed = m_speed;
    }

    // Update is called once per frame
    void Update()
    {
        DoubleJump();
        Moves();
        Rotation(); 

        Fall();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.tag == "floor")
        {
            jumpCount = 0;
            jumping = false;
        }
        else if (collision.gameObject.tag == "wall_x")
        {
            jumpCount = 0;
            jumping = true;
            moveDirection.x *= 0.25F;
        }
        else if (collision.gameObject.tag == "wall_z")
        {
            jumpCount = 0;
            jumping = true;
            moveDirection.z *= 0.25F;
        }
        else if (collision.gameObject.tag == "inverse_floor")
        {
            forceWalk = true;
        }

    }

    private void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.tag == "wall_x")
        {
            WallRunX();

        } else if (collision.gameObject.tag == "wall_z")
        {
            WallRunZ();

        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.tag.Contains("wall"))
        {
            moveDirection.y -= gravity * Time.deltaTime;
            // restore wall run camera tilt
            var cam = Camera.main.transform;
            cam.localEulerAngles = new Vector3(cam.localEulerAngles.x, cam.localEulerAngles.y, 0f);
        }
        else if (collision.gameObject.tag == "inverse_floor")
        {
            forceWalk = false;
        }
    }

    public void Rotation()
    {
        var c = Camera.main.transform;
        var p = m_player.transform;
        p.Rotate(0, Input.GetAxis("Mouse X") / 2 * sensitivity, 0);
        m_cameraX -= Input.GetAxis("Mouse Y") / 2 * sensitivity;
        m_cameraX = Mathf.Clamp(m_cameraX, -90f, 90f);
        // preserve Y (facing direction) and Z (wall run tilt)
        c.localEulerAngles = new Vector3(m_cameraX, c.localEulerAngles.y, c.localEulerAngles.z);
        if (Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
        }
    }

    public void WallRunX()
    {
        // tilt camera for X wall
        var cam = Camera.main.transform;
        cam.localEulerAngles = new Vector3(cam.localEulerAngles.x, cam.localEulerAngles.y, -10f);

        if (Input.GetKey(KeyCode.W))
        {
            moveDirection.y = moveDirection.y/1.5F;
        }
        if (Input.GetKey(KeyCode.Space))
        {
            moveDirection.y = 10;
            moveDirection.x = -moveDirection.x * 1.5F;
        }
    }

    public void WallRunZ()
    {
        // tilt camera for Z wall
        var cam = Camera.main.transform;
        cam.localEulerAngles = new Vector3(cam.localEulerAngles.x, cam.localEulerAngles.y, 10f);

        if (Input.GetKey(KeyCode.W))
        {
            moveDirection.y = moveDirection.y / 1.5F;
        }
        if (Input.GetKey(KeyCode.Space))
        {
            moveDirection.y = 10;
            moveDirection.z = -moveDirection.z * 1.5F;

        }
    }

    public void DoubleJump()
    {
        if (Input.GetKeyDown(KeyCode.Space) && jumping && (jumpCount < 2))
        {
            moveDirection = new Vector3(Input.GetAxis("Horizontal"), 0, Input.GetAxis("Vertical"));
            moveDirection = transform.TransformDirection(moveDirection) * (m_speed * 5);
            moveDirection.y = jumpSpeed;
            jumpCount++;
        }
    }

    public void Moves()
    {
        // coyote time: start window the frame we leave ground without jumping
        if (!controller.isGrounded && wasGrounded && !jumping)
        {
            coyoteTimer = COYOTE_TIME;
        }
        coyoteTimer -= Time.deltaTime;

        // jump buffer: queue a jump press up to JUMP_BUFFER_TIME before landing
        if (Input.GetKeyDown(KeyCode.Space))
        {
            jumpBufferTimer = JUMP_BUFFER_TIME;
        }
        jumpBufferTimer -= Time.deltaTime;

        bool canJump = controller.isGrounded || coyoteTimer > 0f || forceWalk;

        if (canJump)
        {
            if (sliding)
            {
                slideTimer -= Time.deltaTime;
                float slideSpeed = m_baseSpeed * 3f * Mathf.Max(0f, slideTimer / SLIDE_DURATION);
                moveDirection = slideDir * slideSpeed * 5f;
                if (slideTimer <= 0f) sliding = false;
            }
            else
            {
                moveDirection = new Vector3(Input.GetAxis("Horizontal"), 0, Input.GetAxis("Vertical"));
                moveDirection = transform.TransformDirection(moveDirection) * (m_speed * 5);
            }

            // regular or buffered jump
            if (Input.GetKeyDown(KeyCode.Space) || jumpBufferTimer > 0f)
            {
                moveDirection.y = jumpSpeed;
                jumping = true;
                jumpCount++;
                jumpBufferTimer = 0f;
                coyoteTimer = 0f;
                sliding = false;
            }
        }
        else
        {
            // variable jump height: cut rise when Space released early
            if (!Input.GetKey(KeyCode.Space) && moveDirection.y > 0 && jumping)
            {
                moveDirection.y *= 0.85f;
            }
        }

        //Run
        if (Input.GetKeyDown(KeyCode.LeftShift) && !crouched)
        {
            m_speed = m_baseSpeed * 2;
        }
        if (Input.GetKeyUp(KeyCode.LeftShift) && !crouched)
        {
            m_speed = m_baseSpeed;
        }

        //Crouch / Slide
        if (Input.GetKeyDown(KeyCode.LeftControl))
        {
            if (m_speed == m_baseSpeed * 2 && controller.isGrounded && !sliding)
            {
                // initiate slide
                sliding = true;
                slideTimer = SLIDE_DURATION;
                slideDir = new Vector3(Input.GetAxis("Horizontal"), 0, Input.GetAxis("Vertical"));
                if (slideDir == Vector3.zero) slideDir = Vector3.forward;
                slideDir = transform.TransformDirection(slideDir).normalized;
            }
            crouched = true;
            m_player.transform.localScale = transform.localScale / 2;
        }
        if (Input.GetKeyUp(KeyCode.LeftControl))
        {
            crouched = false;
            sliding = false;
            m_player.transform.localScale = transform.localScale * 2;
        }

        if (jumpCount >= 2)
        {
            jumpCount = 0;
            jumping = false;
        }

        moveDirection.y -= gravity * Time.deltaTime;
        controller.Move(moveDirection * Time.deltaTime);

        wasGrounded = controller.isGrounded; // save for next frame's coyote check
    }

    public void Fall()
    {
        if (transform.position.y < -5)
        {
            transform.position = SpawnPoint;
        }
    }
}
